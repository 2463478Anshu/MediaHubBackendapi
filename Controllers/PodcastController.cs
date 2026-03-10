// Controllers/PodcastController.cs
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using DigContMngtAndSubsPtfrmApi.DTOs;
using DigContMngtAndSubsPtfrmApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NAudio.Wave;

namespace DigContMngtAndSubsPtfrmApi.Controllers
{
    [Route("api/v1/[controller]")]
    [ApiController]
    public class PodcastController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<PodcastController> _logger;

        public PodcastController(AppDbContext context, IWebHostEnvironment env, ILogger<PodcastController> logger)
        {
            _context = context;
            _env = env;
            _logger = logger;
        }

        /// <summary>
        /// Upload a podcast (multipart/form-data).
        /// Validated by FluentValidation:
        ///  - Title/Description trimmed & sized
        ///  - Category whitelist
        ///  - File (mp3/m4a/wav, ≤ 200 MB)
        ///  - CoverImage (png/jpg/jpeg/webp, ≤ 10 MB) — REQUIRED
        /// </summary>
        [HttpPost]
        [Authorize(Roles ="Admin")]
        [Consumes("multipart/form-data")]
        // Allow up to ~250 MB total body (audio ≤200MB + cover ≤10MB + fields)
        [RequestFormLimits(MultipartBodyLengthLimit = 250_000_000)]
        public async Task<IActionResult> UploadPodcast([FromForm] PodcastDto dto, CancellationToken ct)
        {
            // 1) Resolve uploader id (claims, then header fallback)
            var userIdClaim =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
                User.FindFirst("sub")?.Value; // JWT 'sub'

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

            // 2) Resolve a display name (claims → DB → GUID fallback)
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

            // 3) Ensure folders
            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var podcastDir = Path.Combine(webRoot, "uploads", "podcasts");
            var coverDir = Path.Combine(webRoot, "uploads", "covers");

            try
            {
                Directory.CreateDirectory(podcastDir);
                Directory.CreateDirectory(coverDir);

                // 4) Save audio
                var audioExt = Path.GetExtension(dto.File.FileName);
                var audioName = $"{Guid.NewGuid()}{audioExt}";
                var audioFullPath = Path.Combine(podcastDir, audioName);

                _logger.LogInformation("Saving uploaded podcast to {FilePath}", audioFullPath);
                await using (var stream = new FileStream(audioFullPath, FileMode.Create))
                {
                    await dto.File.CopyToAsync(stream, ct);
                }

                var relativeAudioPath = "/uploads/podcasts/" + audioName;

                // 5) Save cover (now guaranteed to be present by validation)
                string? relativeCoverPath = null;
                {
                    var coverExt = Path.GetExtension(dto.CoverImage.FileName);
                    var coverName = $"{Guid.NewGuid()}{coverExt}";
                    var coverFullPath = Path.Combine(coverDir, coverName);

                    _logger.LogInformation("Saving cover image to {FilePath}", coverFullPath);
                    await using (var stream = new FileStream(coverFullPath, FileMode.Create))
                    {
                        await dto.CoverImage.CopyToAsync(stream, ct);
                    }

                    relativeCoverPath = "/uploads/covers/" + coverName;
                }

                // 6) Best-effort audio duration
                int durationSeconds = 0;
                try
                {
                    using var afr = new AudioFileReader(audioFullPath);
                    durationSeconds = (int)afr.TotalTime.TotalSeconds;
                }
                catch
                {
                    try
                    {
                        using var mfr = new MediaFoundationReader(audioFullPath);
                        durationSeconds = (int)mfr.TotalTime.TotalSeconds;
                    }
                    catch
                    {
                        // leave at 0 on failure
                    }
                }

                // 7) Persist entity
                var podcast = new Podcast
                {
                    Id = Guid.NewGuid(),
                    Title = dto.Title.Trim(),
                    Description = dto.Description.Trim(),
                    Category = dto.Category.Trim(),
                    Premium = dto.Premium,
                    Duration = durationSeconds,
                    FileName = audioName,
                    FilePath = relativeAudioPath,
                    CoverImagePath = relativeCoverPath ?? "",
                    CreatedAt = DateTime.UtcNow,

                    CreatedByUserId = uploaderId,
                    CreatedBy = createdByDisplay!
                };

                _context.Podcasts.Add(podcast);
                await _context.SaveChangesAsync(ct);

                _logger.LogInformation("Podcast uploaded successfully. PodcastId={PodcastId}, Uploader={UploaderId}", podcast.Id, uploaderId);
                return CreatedAtAction(nameof(GetPodcastById), new { id = podcast.Id }, podcast);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Podcast upload canceled by client. Uploader={UploaderId}", uploaderId);
                return Problem(
                    detail: "Upload was canceled.",
                    statusCode: StatusCodes.Status499ClientClosedRequest,
                    title: "Client closed request",
                    type: "https://httpstatuses.com/499");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Podcast upload failed. Uploader={UploaderId}", uploaderId);
                return Problem(
                    detail: _env.IsDevelopment() ? ex.ToString() : null,
                    statusCode: StatusCodes.Status500InternalServerError,
                    title: "Failed to upload podcast",
                    type: "https://httpstatuses.com/500");
            }
        }

        // GET /api/v1/podcast – Fetch all podcasts
        [HttpGet]
        public IActionResult GetAllPodcasts()
        {
            var podcasts = _context.Podcasts
                .AsNoTracking()
                .OrderByDescending(p => p.CreatedAt)
                .ToList();

            return Ok(podcasts);
        }

        // GET /api/v1/podcast/{id} – Retrieve podcast details by ID
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetPodcastById(Guid id, CancellationToken ct)
        {
            var podcast = await _context.Podcasts
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id, ct);

            if (podcast == null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Podcast not found",
                    Detail = $"Podcast {id} not found.",
                    Status = StatusCodes.Status404NotFound,
                    Type = "https://httpstatuses.com/404"
                });
            }

            return Ok(podcast);
        }

        // DELETE /api/v1/podcast/{id} – Delete podcast
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeletePodcast(Guid id, CancellationToken ct)
        {
            var podcast = await _context.Podcasts.FindAsync(new object?[] { id }, ct);
            if (podcast == null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Podcast not found",
                    Detail = $"Podcast {id} not found.",
                    Status = StatusCodes.Status404NotFound,
                    Type = "https://httpstatuses.com/404"
                });
            }

            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var audioFullPath = Path.Combine(webRoot, podcast.FilePath.TrimStart('/', '\\'));
            var coverFullPath = !string.IsNullOrWhiteSpace(podcast.CoverImagePath)
                ? Path.Combine(webRoot, podcast.CoverImagePath.TrimStart('/', '\\'))
                : null;

            try
            {
                if (System.IO.File.Exists(audioFullPath))
                    System.IO.File.Delete(audioFullPath);

                if (!string.IsNullOrEmpty(coverFullPath) && System.IO.File.Exists(coverFullPath))
                    System.IO.File.Delete(coverFullPath);

                _context.Podcasts.Remove(podcast);
                await _context.SaveChangesAsync(ct);

                _logger.LogInformation("Podcast deleted. PodcastId={PodcastId}", id);
                return NoContent();
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Podcast delete canceled by client. PodcastId={PodcastId}", id);
                return Problem(
                    detail: "Delete was canceled.",
                    statusCode: StatusCodes.Status499ClientClosedRequest,
                    title: "Client closed request",
                    type: "https://httpstatuses.com/499");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete podcast. PodcastId={PodcastId}", id);
                return Problem(
                    detail: _env.IsDevelopment() ? ex.ToString() : null,
                    statusCode: StatusCodes.Status500InternalServerError,
                    title: "Failed to delete podcast",
                    type: "https://httpstatuses.com/500");
            }
        }
    }
}
