using DigContMngtAndSubsPtfrmApi.DTOs;
using DigContMngtAndSubsPtfrmApi.Models;
using DigContMngtAndSubsPtfrmApi.Repositories;
using DigContMngtAndSubsPtfrmApi.Repositories.Interfaces;
using DigContMngtAndSubsPtfrmApi.Services;
using DigContMngtAndSubsPtfrmApi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Security.Claims;

namespace DigContMngtAndSubsPtfrmApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // ✅ Default: require auth for all unless overridden
    public class AuthController : ControllerBase
    {
        private readonly IAuthRepository _authRepository;
        private readonly IJwtService _jwtService;

        // ✅ New: orchestration service + logging
        private readonly IAuthService _authService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            IAuthRepository authRepository,
            IJwtService jwtService,
            IAuthService authService,                 // ✅ injected
            ILogger<AuthController> logger)           // ✅ injected
        {
            _authRepository = authRepository;
            _jwtService = jwtService;
            _authService = authService;
            _logger = logger;
        }

        // ---------------- Auth (Register/Login) ----------------

[AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto registerDto, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        // Normalize role to Title Case so persistence & downstream logic are consistent
        // Accepts "admin", "ADMIN", etc. and converts to "Admin".
        registerDto.Role = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(
            registerDto.Role.Trim().ToLowerInvariant()
        );

        var result = await _authService.RegisterAsync(registerDto, ct);

        switch (result.Status)
        {
            case RegisterStatus.Success:
                var createdUser = await _authRepository.GetByIdAsync(result.UserId!.Value);
                var userDto = new UserDto
                {
                    UserId = createdUser!.UserId,
                    Email = createdUser.Email,
                    Role = createdUser.Role,        // should now be "User" or "Admin"
                    FullName = createdUser.FullName,
                    Location = createdUser.Location
                };
                var token = _jwtService.GenerateToken(createdUser);
                _logger.LogInformation("Register success for {Email}", createdUser.Email);
                return Ok(new AuthResponseDto { Token = token, User = userDto });

            case RegisterStatus.EmailAlreadyExists:
                return Conflict(new ProblemDetails
                {
                    Title = "Email already registered",
                    Detail = "An account with this email already exists.",
                    Status = StatusCodes.Status409Conflict,
                    Type = "https://httpstatuses.com/409"
                });

            case RegisterStatus.InvalidRole:
                return UnprocessableEntity(new ProblemDetails
                {
                    Title = "Invalid role",
                    Detail = "Role must be 'User' or 'Admin'.",
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Type = "https://httpstatuses.com/422"
                });

            default:
                return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }

    [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto loginDto, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var result = await _authService.LoginAsync(loginDto, ct);

            switch (result.Status)
            {
                case AuthStatus.Success:
                    // Fetch the user to build the same UserDto shape (or extend AuthResult to include Email/Role to avoid extra DB call)
                    var user = await _authRepository.GetByIdAsync(result.UserId!.Value);
                    var userDto = new UserDto
                    {
                        UserId = user!.UserId,
                        Email = user.Email,
                        Role = user.Role,
                        FullName = user.FullName,
                        Location = user.Location
                    };
                    _logger.LogInformation("Login: returning token for {Email}", user.Email);
                    return Ok(new AuthResponseDto { Token = result.Token!, User = userDto });

                case AuthStatus.UserNotFound:
                    // ⚠️ Differentiating this from invalid password enables user enumeration.
                    // If you want to avoid that, return Unauthorized with a generic message instead.
                    return NotFound(new ProblemDetails
                    {
                        Title = "Not registered",
                        Detail = "No account found for this email.",
                        Status = StatusCodes.Status404NotFound,
                        Type = "https://httpstatuses.com/404"
                    });

                case AuthStatus.InvalidPassword:
                    return Unauthorized(new ProblemDetails
                    {
                        Title = "Not authorized",
                        Detail = "Invalid credentials.",
                        Status = StatusCodes.Status401Unauthorized,
                        Type = "https://httpstatuses.com/401"
                    });

                default:
                    return StatusCode(StatusCodes.Status500InternalServerError);
            }
        }

        // ---------------- NEW: Logout ----------------
        // Uses token to identify the caller; toggles IsActive=false (per your comment).
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var userId = GetCurrentUserId();
            if (userId is null)
                return Unauthorized("Invalid token (no user id).");

            var user = await _authRepository.GetByIdAsync(userId.Value);
            if (user is null)
                return NotFound();

            // If you only want to mark "online/offline", consider a different field.
            user.IsActive = false; // ⚠️ See note in the chat about side-effects
            user.UpdatedAt = DateTime.UtcNow;
            await _authRepository.UpdateAsync(user);

            // No response body necessary
            return NoContent();
        }

        // ---------------- Admin-ish / basic endpoints ----------------

        // You may want to restrict these to admins:
        // [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var users = await _authRepository.GetAllAsync();
            var userDtos = users.Select(u => new UserDto
            {
                UserId = u.UserId,
                Email = u.Email,
                Role = u.Role
            });
            return Ok(userDtos);
        }

        // [Authorize(Roles = "Admin")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var user = await _authRepository.GetByIdAsync(id);
            if (user == null)
                return NotFound();

            var userDto = new UserDto
            {
                UserId = user.UserId,
                Email = user.Email,
                Role = user.Role
            };
            return Ok(userDto);
        }

        // [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UserDto userDto)
        {
            var user = await _authRepository.GetByIdAsync(id);
            if (user == null)
                return NotFound();

            user.Email = userDto.Email?.Trim().ToLowerInvariant(); // ✅ keep emails normalized
            user.Role = userDto.Role;

            await _authRepository.UpdateAsync(user);
            return NoContent();
        }

        // ---------------- Utilities for forgot password ----------------

        [AllowAnonymous]
        [HttpGet("check-email")]
        public async Task<IActionResult> CheckEmail([FromQuery] string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return BadRequest("Email is required");

            // ✅ Normalize for consistent lookup
            var normalizedEmail = email.Trim().ToLowerInvariant();

            var user = await _authRepository.GetByEmailAsync(normalizedEmail);
            if (user == null)
                return NotFound(new { message = "Email not found" });

            return Ok(new { message = "Email exists" });
        }

        [AllowAnonymous]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(
            [FromBody] ResetPasswordWithSecurityDto dto,
            CancellationToken ct = default)
        {
            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            // ✅ Server-side guardrails mirroring the frontend
            var newPwd = dto.NewPassword ?? string.Empty;
            var isValidPwd = newPwd.Length >= 6 && newPwd.Any(char.IsDigit);
            if (!isValidPwd)
                return BadRequest(new { message = "Password must be at least 6 characters and include a number." });

            // ✅ Normalize inputs for comparison
            var normalizedEmail = dto.Email?.Trim().ToLowerInvariant();
            var normalizedCity = dto.City?.Trim().ToLowerInvariant();

            // 🚫 Do not rely on IsActive here (bypass repository filter)
            var user = await _authRepository.GetByEmailAsync(normalizedEmail!);
            if (user is null)
                return BadRequest(new { message = "Reset failed. Invalid email or security answer." });

            // Compare stored city (normalized)
            var storedCityNorm = (user.City ?? string.Empty).Trim().ToLowerInvariant();
            if (!string.Equals(storedCityNorm, normalizedCity, StringComparison.Ordinal))
                return BadRequest(new { message = "Reset failed. Invalid email or security answer." });

            // Update password
            user.PasswordHash = _jwtService.HashPassword(newPwd);
            user.UpdatedAt = DateTime.UtcNow;

            await _authRepository.UpdateAsync(user);

            return Ok(new { message = "Password updated successfully." });
        }

        // ---------------- PROFILE ("me") endpoints ----------------

        private Guid? GetCurrentUserId()
        {
            var id =
                User.FindFirstValue(ClaimTypes.NameIdentifier) ??
                User.FindFirstValue("sub") ??
                User.FindFirstValue("userId");

            return Guid.TryParse(id, out var guid) ? guid : null;
        }

        /// <summary>Get current user's profile.</summary>
        // ⛔ Requires a token.
        [HttpGet("me")]
        public async Task<IActionResult> GetMe()
        {
            var userId = GetCurrentUserId();
            if (userId is null) return Unauthorized("Invalid token (no user id).");

            var user = await _authRepository.GetByIdAsync(userId.Value);
            if (user is null) return NotFound();

            return Ok(new
            {
                user.UserId,
                user.FullName,
                user.UserName,
                user.Email,
                user.Role,

                // PROFILE FIELD
                Location = user.Location,

                // SECURITY ANSWER (read-only for UI; not to be edited here)
                City = user.City
            });
        }

        /// <summary>Update current user's profile: FullName, UserName, Location (NOT City).</summary>
        // ⛔ Requires a token.
        [HttpPut("me")]
        public async Task<IActionResult> UpdateMe([FromBody] EditProfileDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            var userId = GetCurrentUserId();
            if (userId is null) return Unauthorized("Invalid token (no user id).");

            var user = await _authRepository.GetByIdAsync(userId.Value);
            if (user is null) return NotFound();

            user.FullName = dto.FullName?.Trim() ?? user.FullName;
            user.UserName = dto.UserName?.Trim() ?? user.UserName;
            user.Location = dto.Location?.Trim() ?? user.Location;

            // 🔹 Use UTC consistently
            user.UpdatedAt = DateTime.UtcNow;

            // DO NOT modify user.City here

            await _authRepository.UpdateAsync(user);

            return Ok(new
            {
                user.UserId,
                user.FullName,
                user.UserName,
                user.Email,
                user.Role,
                Location = user.Location
            });
        }
    }
}