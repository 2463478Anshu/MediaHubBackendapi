using System.Security.Claims;
using System.Text.RegularExpressions; // ✅ for password validation
using DigContMngtAndSubsPtfrmApi.DTOs;
using DigContMngtAndSubsPtfrmApi.Models;
using DigContMngtAndSubsPtfrmApi.Repositories.Interfaces;
using DigContMngtAndSubsPtfrmApi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigContMngtAndSubsPtfrmApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // ✅ Default: require auth for all unless overridden
    public class AuthController : ControllerBase
    {
        private readonly IAuthRepository _authRepository;
        private readonly IJwtService _jwtService;

        public AuthController(IAuthRepository authRepository, IJwtService jwtService)
        {
            _authRepository = authRepository;
            _jwtService = jwtService;
        }

        // ---------------- Auth (Register/Login) ----------------

        [AllowAnonymous] // ✅ public
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto registerDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // ✅ Normalize email to avoid duplicates with case differences
            var normalizedEmail = registerDto.Email?.Trim().ToLowerInvariant();

            var existingUser = await _authRepository.GetByEmailAsync(normalizedEmail);
            if (existingUser != null)
                return BadRequest("User already exists");

            var user = new User
            {
                Email = normalizedEmail,
                PasswordHash = _jwtService.HashPassword(registerDto.Password),
                Role = registerDto.Role,
                UserName = registerDto.UserName,
                FullName = registerDto.FullName,

                // ✅ Normalize security answer for consistent matching
                City = registerDto.City?.Trim().ToLowerInvariant(),

                // No Location during signup (keep null/empty)
                Location = null,

                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _authRepository.AddAsync(user);

            var userDto = new UserDto { UserId = user.UserId, Email = user.Email, Role = user.Role };
            var token = _jwtService.GenerateToken(user);
            return Ok(new AuthResponseDto { Token = token, User = userDto });
        }

        [AllowAnonymous] // ✅ public
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var normalizedEmail = loginDto.Email?.Trim().ToLowerInvariant();

            var user = await _authRepository.GetByEmailAsync(normalizedEmail);
            if (user == null || !_jwtService.VerifyPassword(loginDto.Password, user.PasswordHash))
                return Unauthorized("Invalid credentials");

            var userDto = new UserDto { UserId = user.UserId, Email = user.Email, Role = user.Role };
            var token = _jwtService.GenerateToken(user);

            return Ok(new AuthResponseDto { Token = token, User = userDto });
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
            var userDtos = users.Select(u => new UserDto { UserId = u.UserId, Email = u.Email, Role = u.Role });
            return Ok(userDtos);
        }

        // [Authorize(Roles = "Admin")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var user = await _authRepository.GetByIdAsync(id);
            if (user == null)
                return NotFound();

            var userDto = new UserDto { UserId = user.UserId, Email = user.Email, Role = user.Role };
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
                return BadRequest(ModelState);

            // ✅ Server-side guardrails mirroring the frontend
            var newPwd = dto.NewPassword ?? string.Empty;
            var isValidPwd = newPwd.Length >= 6 && newPwd.Any(char.IsDigit);
            if (!isValidPwd)
                return BadRequest(new { message = "Password must be at least 6 characters and include a number." });

            // ✅ Normalize inputs for comparison
            var normalizedEmail = dto.Email?.Trim().ToLowerInvariant();
            var normalizedCity = dto.City?.Trim().ToLowerInvariant();

            // 🚫 Do not rely on IsActive here (bypass repository filter)
            var user = await _authRepository.GetByEmailAsync(normalizedEmail);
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
        // ⛔ Removed [AllowAnonymous] — this requires a token.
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
        // ⛔ Removed [AllowAnonymous] — this requires a token.
        [HttpPut("me")]
        public async Task<IActionResult> UpdateMe([FromBody] EditProfileDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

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