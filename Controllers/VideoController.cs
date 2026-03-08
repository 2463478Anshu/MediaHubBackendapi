// Controllers/VideoController.cs
using DigContMngtAndSubsPtfrmApi.DTOs;
using DigContMngtAndSubsPtfrmApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace DigContMngtAndSubsPtfrmApi.Controllers
{
    [ApiController]
    [Route("api/v1/[controller]")]
    public class VideoController : ControllerBase
    {
        private readonly IWebHostEnvironment _env;
        private readonly AppDbContext _context;
        private readonly ILogger<VideoController> _logger;

        public VideoController(IWebHostEnvironment env, AppDbContext context, ILogger<VideoController> logger)
        {
            _env = env;
            _context = context;
            _logger = logger;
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
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        {
            var video = await _context.Videos.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id, ct);
            if (video == null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Video not found",
                    Detail = $"Video {id} not found.",
                    Status = StatusCodes.Status404NotFound,
                    Type = "https://httpstatuses.com/404"
                });
            }

            return Ok(video);
        }

        // POST: api/v1/video
        [HttpPost]
        [Authorize(Roles = "admin")] // restrict to admins if required
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(1_500_000_000)] // ~1.5 GB (aligns with validator)
        public async Task<IActionResult> Upload([FromForm] VideoDto dto, CancellationToken ct)
        {
            // FluentValidation & [ApiController] will auto-return 400 on invalid dto.
            // Here we focus on app logic and business errors.

            // Resolve uploader id (claims first, then header)
            var userIdClaim =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("sub")?.Value;

            var headerUserId = Request.Headers["X-User-Id"].FirstOrDefault();
            var uploaderIdRaw = userIdClaim ?? headerUserId;

            if (string.IsNullOrWhiteSpace(uploaderIdRaw) || !Guid.TryParse(uploaderIdRaw, out var uploaderId))
            {
                return BadRequest(new ProblemDetails
                {
                    Title = "Missing uploader id",
                    Detail = "Missing or invalid uploader user id (claim or X-User-Id header).",
                    Status = StatusCodes.Status400BadRequest,
                    Type = "https://httpstatuses.com/400"
                });
            }

            // Resolve display name (best-effort)
            var claimName =
                User.FindFirst(ClaimTypes.Name)?.Value
                ?? User.FindFirst("name")?.Value
                ?? $"{User.FindFirst(ClaimTypes.GivenName)?.Value} {User.FindFirst(ClaimTypes.Surname)?.Value}".Trim();

            string? createdByDisplay = !string.IsNullOrWhiteSpace(claimName) ? claimName : null;

            if (createdByDisplay is null)
            {
                var uploader = await _context.Users
                    .AsNoTracking()
                    .Where(u => u.UserId == uploaderId)
                    .Select(u => new { u.FullName, u.UserName, u.Email })
                    .FirstOrDefaultAsync(ct);

                if (uploader != null)
                {
                    createdByDisplay =
                        !string.IsNullOrWhiteSpace(uploader.FullName) ? uploader.FullName :
                        !string.IsNullOrWhiteSpace(uploader.UserName) ? uploader.UserName :
                        uploader.Email;
                }
            }

            createdByDisplay ??= uploaderId.ToString();

            // Prepare storage paths
            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploadsRoot = Path.Combine(webRoot, "uploads", "videos");

            try
            {
                Directory.CreateDirectory(uploadsRoot);

                var ext = Path.GetExtension(dto.File.FileName).ToLowerInvariant();
                var storedName = $"{Guid.NewGuid()}{ext}";
                var filePath = Path.Combine(uploadsRoot, storedName);

                // Persist physical file
                _logger.LogInformation("Saving uploaded video to {FilePath}", filePath);
                await using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await dto.File.CopyToAsync(stream, ct);
                }

                // Compute relative URL path (for <video src>)
                var relPath = $"/uploads/videos/{storedName}";

                var video = new Video
                {
                    Id = Guid.NewGuid(),
                    Title = dto.Title.Trim(),
                    Category = dto.Category.Trim(),
                    Premium = dto.Premium,
                    FilePath = relPath,
                    FileName = dto.File.FileName,
                    CreatedAt = DateTime.UtcNow,
                    CreatedByUserId = uploaderId,
                    CreatedBy = createdByDisplay
                };

                _context.Videos.Add(video);
                await _context.SaveChangesAsync(ct);

                _logger.LogInformation("Video uploaded successfully. VideoId={VideoId}, Uploader={UploaderId}", video.Id, uploaderId);
                return Ok(video);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Video upload canceled by client. Uploader={UploaderId}", uploaderId);
                return Problem(
                    detail: "Upload was canceled.",
                    statusCode: StatusCodes.Status499ClientClosedRequest,
                    title: "Client closed request",
                    type: "https://httpstatuses.com/499");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Video upload failed. Uploader={UploaderId}", uploaderId);
                return Problem(
                    detail: HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment() ? ex.ToString() : null,
                    statusCode: StatusCodes.Status500InternalServerError,
                    title: "Failed to upload video",
                    type: "https://httpstatuses.com/500");
            }
        }

        // DELETE: api/v1/video/{id}
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            var video = await _context.Videos.FindAsync(new object?[] { id }, ct);
            if (video == null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Video not found",
                    Detail = $"Video {id} not found.",
                    Status = StatusCodes.Status404NotFound,
                    Type = "https://httpstatuses.com/404"
                });
            }

            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var fullPath = Path.Combine(webRoot, video.FilePath.TrimStart('/', '\\'));

            try
            {
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }

                _context.Videos.Remove(video);
                await _context.SaveChangesAsync(ct);

                _logger.LogInformation("Video deleted. VideoId={VideoId}", id);
                return Ok(new { message = $"Video {id} deleted successfully." });
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Delete canceled by client. VideoId={VideoId}", id);
                return Problem(
                    detail: "Delete was canceled.",
                    statusCode: StatusCodes.Status499ClientClosedRequest,
                    title: "Client closed request",
                    type: "https://httpstatuses.com/499");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete video. VideoId={VideoId}", id);
                return Problem(
                    detail: HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment() ? ex.ToString() : null,
                    statusCode: StatusCodes.Status500InternalServerError,
                    title: "Failed to delete video",
                    type: "https://httpstatuses.com/500");
            }
        }
    }
}
