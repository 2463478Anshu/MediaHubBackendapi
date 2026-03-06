using DigContMngtAndSubsPtfrmApi.DTOs;
using DigContMngtAndSubsPtfrmApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IO;
using System.Security.Claims;

namespace DigContMngtAndSubsPtfrmApi.Controllers
{
    [ApiController]
    [Route("api/v1/[controller]")]
    public class VideoController : ControllerBase
    {
        private readonly IWebHostEnvironment _env;
        private readonly AppDbContext _context;

        public VideoController(IWebHostEnvironment env, AppDbContext context)
        {
            _env = env;
            _context = context;
        }

        // GET: api/v1/video
        [HttpGet]
        public IActionResult GetAll()
        {
            var videos = _context.Videos
                .AsNoTracking()
                .OrderByDescending(v => v.CreatedAt)
                .ToList();
            return Ok(videos);
        }

        // GET: api/v1/video/{id}
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var video = await _context.Videos.FindAsync(id);
            if (video == null)
                return NotFound(new { message = $"Video {id} not found." });

            return Ok(video);
        }

        // POST: api/v1/video
        [HttpPost]
        [Authorize(Roles = "admin")] // restrict to admins if required
        [RequestSizeLimit(1_500_000_000)] // ~1.5 GB (adjust as needed)
        public async Task<IActionResult> Upload([FromForm] VideoDto dto)
        {
            if (dto.File == null || dto.File.Length == 0)
                return BadRequest(new { message = "No video file uploaded." });

            // Basic validation
            var allowed = new[] { ".mp4", ".webm", ".mov", ".mkv", ".avi" };
            var ext = Path.GetExtension(dto.File.FileName).ToLowerInvariant();
            if (!allowed.Contains(ext))
                return BadRequest(new { message = $"Unsupported video format '{ext}'." });

            // === Resolve uploader id (match Podcast flow): claims first, then header fallback ===
            var userIdClaim =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("sub")?.Value; // JWT 'sub'

            var headerUserId = Request.Headers["X-User-Id"].FirstOrDefault();
            var uploaderIdRaw = userIdClaim ?? headerUserId;

            if (string.IsNullOrWhiteSpace(uploaderIdRaw) || !Guid.TryParse(uploaderIdRaw, out var uploaderId))
                return BadRequest(new { message = "Missing or invalid uploader user id (claim or X-User-Id header)." });

            // === Resolve display name (match Podcast flow) ===
            // 1) Try friendly name from claims
            var claimName =
                User.FindFirst(ClaimTypes.Name)?.Value                        // "name" (e.g., John Doe)
                ?? User.FindFirst("name")?.Value                              // OIDC standard "name"
                ?? $"{User.FindFirst(ClaimTypes.GivenName)?.Value} {User.FindFirst(ClaimTypes.Surname)?.Value}".Trim()
                ?? User.FindFirst("given_name")?.Value                        // OIDC given_name
                ?? User.FindFirst("family_name")?.Value                       // OIDC family_name
                ?? null;

            string? createdByDisplay = null;

            if (!string.IsNullOrWhiteSpace(claimName))
            {
                createdByDisplay = claimName;
            }
            else
            {
                // 2) Fallback to DB lookup (Users table)
                var uploader = await _context.Users
                    .AsNoTracking()
                    .Where(u => u.UserId == uploaderId)
                    .Select(u => new { u.FullName, u.UserName, u.Email })
                    .FirstOrDefaultAsync();

                if (uploader != null)
                {
                    createdByDisplay = !string.IsNullOrWhiteSpace(uploader.FullName)
                        ? uploader.FullName
                        : (!string.IsNullOrWhiteSpace(uploader.UserName)
                            ? uploader.UserName
                            : uploader.Email);
                }
            }

            // 3) Final fallback to GUID text if nothing else available
            createdByDisplay ??= uploaderId.ToString();

            // Where to save
            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadsRoot = Path.Combine(webRoot, "uploads", "videos");
            Directory.CreateDirectory(uploadsRoot);

            var storedName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploadsRoot, storedName);

            // Persist physical file
            await using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await dto.File.CopyToAsync(stream);
            }

            // Compute relative URL path (for <video src>)
            var relPath = $"/uploads/videos/{storedName}";

            var video = new Video
            {
                Id = Guid.NewGuid(),
                Title = dto.Title?.Trim() ?? string.Empty,
                Category = dto.Category?.Trim() ?? "Other",
                Premium = dto.Premium,
                FilePath = relPath,
                FileName = dto.File.FileName,
                CreatedAt = DateTime.UtcNow,

                // ✅ Same behavior as Podcast
                CreatedByUserId = uploaderId,
                CreatedBy = createdByDisplay
            };

            _context.Videos.Add(video);
            await _context.SaveChangesAsync();

            return Ok(video);
        }

        // DELETE: api/v1/video/{id}
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var video = await _context.Videos.FindAsync(id);
            if (video == null)
                return NotFound(new { message = $"Video {id} not found." });

            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var fullPath = Path.Combine(webRoot, video.FilePath.TrimStart('/', '\\'));
            if (System.IO.File.Exists(fullPath))
            {
                try { System.IO.File.Delete(fullPath); }
                catch { /* swallow file delete error, still remove db row */ }
            }

            _context.Videos.Remove(video);
            await _context.SaveChangesAsync();

            return Ok(new { message = $"Video {id} deleted successfully." });
        }
    }
}
