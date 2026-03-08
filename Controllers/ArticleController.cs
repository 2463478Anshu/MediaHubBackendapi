// Controllers/ArticleController.cs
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
    public class ArticleController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<ArticleController> _logger;

        public ArticleController(AppDbContext context, IWebHostEnvironment env, ILogger<ArticleController> logger)
        {
            _context = context;
            _env = env;
            _logger = logger;
        }

        // GET: api/v1/article
        [HttpGet]
        public IActionResult GetAll()
        {
            var articles = _context.Articles
                .AsNoTracking()
                .OrderByDescending(a => a.CreatedAt)
                .ToList();

            return Ok(articles);
        }

        // GET: api/v1/article/{id}
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        {
            var article = await _context.Articles
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id, ct);

            if (article == null)
                return NotFound(new ProblemDetails
                {
                    Title = "Article not found",
                    Detail = $"Article {id} not found.",
                    Status = StatusCodes.Status404NotFound,
                    Type = "https://httpstatuses.com/404"
                });

            return Ok(article);
        }

        // POST: api/v1/article
        // Accepts either:
        //  - PDF file (Form field name: "File"), or
        //  - Text content (Form field name: "Content")
        // Both can be provided; at least one is required (validated by FluentValidation).
        [HttpPost]
        [Authorize(Roles = "admin")]
        [Consumes("multipart/form-data")]
        [RequestFormLimits(MultipartBodyLengthLimit = 210_000_000)] // ~210 MB to allow PDF (≤200 MB) + fields
        public async Task<IActionResult> Upload([FromForm] ArticleDto dto, CancellationToken ct)
        {
            // FluentValidation has already verified:
            // - Title rules, Category whitelist
            // - Either File or Content
            // - File: .pdf ≤ 200 MB when present
            // - Content: trimmed, 2–20000 when present

            // === Resolve uploader id (claims first, then header fallback) ===
            var userIdClaim =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("sub")?.Value; // JWT 'sub'

            var headerUserId = Request.Headers["X-User-Id"].FirstOrDefault();
            var uploaderIdRaw = userIdClaim ?? headerUserId;

            if (string.IsNullOrWhiteSpace(uploaderIdRaw) || !Guid.TryParse(uploaderIdRaw, out var uploaderId))
                return BadRequest(new ProblemDetails
                {
                    Title = "Missing uploader id",
                    Detail = "Missing or invalid uploader user id (claim or X-User-Id header).",
                    Status = StatusCodes.Status400BadRequest,
                    Type = "https://httpstatuses.com/400"
                });

            // === Resolve display name (claims -> DB -> fallback GUID) ===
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

            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var articlesDir = Path.Combine(webRoot, "uploads", "articles");

            try
            {
                Directory.CreateDirectory(articlesDir);

                var hasFile = dto.File is not null && dto.File.Length > 0;
                var hasText = !string.IsNullOrWhiteSpace(dto.Content);

                string? storedFileName = null;
                string? originalName = null;

                if (hasFile)
                {
                    var ext = Path.GetExtension(dto.File!.FileName).ToLowerInvariant();
                    var stored = $"{Guid.NewGuid()}{ext}";
                    var savePath = Path.Combine(articlesDir, stored);

                    _logger.LogInformation("Saving uploaded article PDF to {FilePath}", savePath);
                    await using (var fs = new FileStream(savePath, FileMode.Create))
                    {
                        await dto.File.CopyToAsync(fs, ct);
                    }

                    storedFileName = stored;
                    originalName = dto.File.FileName;
                }

                var article = new Article
                {
                    Id = Guid.NewGuid(),
                    Title = dto.Title.Trim(),
                    Category = dto.Category.Trim(),
                    Premium = dto.Premium,
                    FileName = storedFileName,          // null when text-only
                    OriginalFileName = originalName,    // null when text-only
                    Content = hasText ? dto.Content!.Trim() : null,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = createdByDisplay,
                    CreatedByUserId = uploaderId
                };

                _context.Articles.Add(article);
                await _context.SaveChangesAsync(ct);

                _logger.LogInformation("Article created. ArticleId={ArticleId}, Uploader={UploaderId}", article.Id, uploaderId);
                return CreatedAtAction(nameof(GetById), new { id = article.Id }, article);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Article upload canceled by client. Uploader={UploaderId}", uploaderId);
                return Problem(
                    detail: "Upload was canceled.",
                    statusCode: StatusCodes.Status499ClientClosedRequest,
                    title: "Client closed request",
                    type: "https://httpstatuses.com/499");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Article upload failed. Uploader={UploaderId}", uploaderId);
                return Problem(
                    detail: _env.IsDevelopment() ? ex.ToString() : null,
                    statusCode: StatusCodes.Status500InternalServerError,
                    title: "Failed to upload article",
                    type: "https://httpstatuses.com/500");
            }
        }

        // DELETE: api/v1/article/{id}
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            var article = await _context.Articles.FindAsync(new object?[] { id }, ct);
            if (article == null)
                return NotFound(new ProblemDetails
                {
                    Title = "Article not found",
                    Detail = $"Article {id} not found.",
                    Status = StatusCodes.Status404NotFound,
                    Type = "https://httpstatuses.com/404"
                });

            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            try
            {
                // Delete PDF if present
                if (!string.IsNullOrWhiteSpace(article.FileName))
                {
                    var filePath = Path.Combine(webRoot, "uploads", "articles", article.FileName);
                    if (System.IO.File.Exists(filePath))
                    {
                        System.IO.File.Delete(filePath);
                    }
                }

                _context.Articles.Remove(article);
                await _context.SaveChangesAsync(ct);

                _logger.LogInformation("Article deleted. ArticleId={ArticleId}", id);
                return NoContent();
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Article delete canceled by client. ArticleId={ArticleId}", id);
                return Problem(
                    detail: "Delete was canceled.",
                    statusCode: StatusCodes.Status499ClientClosedRequest,
                    title: "Client closed request",
                    type: "https://httpstatuses.com/499");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete article. ArticleId={ArticleId}", id);
                return Problem(
                    detail: _env.IsDevelopment() ? ex.ToString() : null,
                    statusCode: StatusCodes.Status500InternalServerError,
                    title: "Failed to delete article",
                    type: "https://httpstatuses.com/500");
            }
        }
    }
}