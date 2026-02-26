using Azure.Core;
using DigContMngtAndSubsPtfrmApi.DTOs;
using DigContMngtAndSubsPtfrmApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NAudio.Wave;
using System.Security.Claims;

namespace DigContMngtAndSubsPtfrmApi.Controllers
{
    [Route("api/v1/[controller]")]
    [ApiController]
    public class PodcastController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public PodcastController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

      // POST /api/v1/podcast – Upload podcast
 


[HttpPost]
    public async Task<IActionResult> UploadPodcast([FromForm] PodcastDto dto)
    {
        if (dto.File == null || dto.File.Length == 0)
            return BadRequest("Audio file is required.");

        // 1) Resolve uploader id from claims, then header fallback
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                          ?? User.FindFirst("sub")?.Value; // JWT 'sub'
        var headerUserId = Request.Headers["X-User-Id"].FirstOrDefault();

        var uploaderIdRaw = userIdClaim ?? headerUserId;
        if (string.IsNullOrWhiteSpace(uploaderIdRaw) || !Guid.TryParse(uploaderIdRaw, out var uploaderId))
            return BadRequest("Missing or invalid uploader user id (claim or X-User-Id header).");

        // === NEW: Resolve a display name ===
        // 1. Try friendly name from claims
        var claimName =
            User.FindFirst(ClaimTypes.Name)?.Value                       // "name"
            ?? User.FindFirst("name")?.Value                             // OIDC short
            ?? $"{User.FindFirst(ClaimTypes.GivenName)?.Value} {User.FindFirst(ClaimTypes.Surname)?.Value}".Trim()
            ?? User.FindFirst("given_name")?.Value                       // OIDC given_name
            ?? User.FindFirst("family_name")?.Value                      // OIDC family_name
            ?? null;

        string createdByDisplay = null;

        if (!string.IsNullOrWhiteSpace(claimName))
        {
            createdByDisplay = claimName;
        }
        else
        {
            // 2. Fallback to DB lookup (User table)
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

        // Final fallback to GUID text if nothing else available
        createdByDisplay ??= uploaderId.ToString();

        // 2) Ensure web root exists
        var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        Directory.CreateDirectory(webRoot);

        // 3) Ensure folders
        var podcastDir = Path.Combine(webRoot, "uploads", "podcasts");
        var coverDir = Path.Combine(webRoot, "uploads", "covers");
        Directory.CreateDirectory(podcastDir);
        Directory.CreateDirectory(coverDir);

        // 4) Save audio
        var fileName = Guid.NewGuid() + Path.GetExtension(dto.File.FileName);
        var filePath = Path.Combine(podcastDir, fileName);
        using (var stream = new FileStream(filePath, FileMode.Create))
            await dto.File.CopyToAsync(stream);

        var relativeFilePath = "/uploads/podcasts/" + fileName;

        // 5) Optional cover
        string? relativeCoverPath = null;
        if (dto.CoverImage is { Length: > 0 })
        {
            var coverName = Guid.NewGuid() + Path.GetExtension(dto.CoverImage.FileName);
            var coverPath = Path.Combine(coverDir, coverName);
            using (var stream = new FileStream(coverPath, FileMode.Create))
                await dto.CoverImage.CopyToAsync(stream);

            relativeCoverPath = "/uploads/covers/" + coverName;
        }

        // 6) Duration (best-effort)
        int durationSeconds = 0;
        try
        {
            using var afr = new NAudio.Wave.AudioFileReader(filePath);
            durationSeconds = (int)afr.TotalTime.TotalSeconds;
        }
        catch
        {
            try
            {
                using var mfr = new NAudio.Wave.MediaFoundationReader(filePath);
                durationSeconds = (int)mfr.TotalTime.TotalSeconds;
            }
            catch { /* leave 0 */ }
        }

        // 7) Create entity
        var podcast = new Podcast
        {
            Title = dto.Title,
            Description = dto.Description,
            Category = dto.Category,
            Premium = dto.Premium,
            Duration = durationSeconds,
            FileName = fileName,
            FilePath = relativeFilePath,
            CoverImagePath = relativeCoverPath ?? "",
            CreatedAt = DateTime.UtcNow,

            // ✅ Authoritative GUID + Friendly name
            CreatedByUserId = uploaderId,
            CreatedBy = createdByDisplay
        };

        _context.Podcasts.Add(podcast);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetPodcastById), new { id = podcast.Id }, podcast);
    }

    // GET /api/v1/podcast – Fetch all podcasts
    [HttpGet]
        public IActionResult GetAllPodcasts()
        {
            var podcasts = _context.Podcasts.ToList();
            return Ok(podcasts);
        }

        // GET /api/v1/podcast/{id} – Retrieve podcast details by ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetPodcastById(Guid id)
        {
            var podcast = await _context.Podcasts.FindAsync(id);
            if (podcast == null) return NotFound();
            return Ok(podcast);
        }

        // DELETE /api/v1/podcast/{id} – Delete podcast
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeletePodcast(Guid id)
        {
            var podcast = await _context.Podcasts.FindAsync(id);
            if (podcast == null) return NotFound();

            // Delete files from disk if they exist
            if (System.IO.File.Exists(Path.Combine(_env.WebRootPath, podcast.FilePath.TrimStart('/'))))
                System.IO.File.Delete(Path.Combine(_env.WebRootPath, podcast.FilePath.TrimStart('/')));

            if (!string.IsNullOrEmpty(podcast.CoverImagePath))
            {
                var coverFullPath = Path.Combine(_env.WebRootPath, podcast.CoverImagePath.TrimStart('/'));
                if (System.IO.File.Exists(coverFullPath))
                    System.IO.File.Delete(coverFullPath);
            }

            _context.Podcasts.Remove(podcast);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
