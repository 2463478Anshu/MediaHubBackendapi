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

        public ArticleController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: api/v1/article
        [HttpGet]
        public IActionResult GetAll()
        {
            var articles = _context.Articles
                .OrderByDescending(a => a.CreatedAt)
                .ToList();

            return Ok(articles);
        }

        // GET: api/v1/article/{id}
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(Guid id)
        {
            var article = await _context.Articles.FindAsync(id);
            if (article == null)
                return NotFound(new { message = $"Article {id} not found." });

            return Ok(article);
        }

        // POST: api/v1/article
        // Accepts either:
        //  - PDF file (Form field name: "File"), or
        //  - Text content (Form field name: "Content")
        // Both can be provided; at least one is required.
        [HttpPost]
        [Authorize(Roles = "admin")]
        [RequestSizeLimit(200_000_000)] // ~200 MB for PDFs; adjust as needed
        public async Task<IActionResult> Upload([FromForm] ArticleDto dto)
        {
            // Ensure we have at least a file or content
            var hasFile = dto.File is not null && dto.File.Length > 0;
            var hasText = !string.IsNullOrWhiteSpace(dto.Content);

            if (!hasFile && !hasText)
                return BadRequest(new { message = "Please upload a PDF or provide article content." });

            // === Resolve uploader id (match Podcast approach): claims first, then header fallback ===
            var userIdClaim =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("sub")?.Value; // JWT 'sub'

            var headerUserId = Request.Headers["X-User-Id"].FirstOrDefault();
            var uploaderIdRaw = userIdClaim ?? headerUserId;

            if (string.IsNullOrWhiteSpace(uploaderIdRaw) || !Guid.TryParse(uploaderIdRaw, out var uploaderId))
                return BadRequest(new { message = "Missing or invalid uploader user id (claim or X-User-Id header)." });

            // === Resolve display name (match Podcast approach) ===
            // 1) Try friendly name from claims
            var claimName =
                User.FindFirst(ClaimTypes.Name)?.Value
                ?? User.FindFirst("name")?.Value
                ?? $"{User.FindFirst(ClaimTypes.GivenName)?.Value} {User.FindFirst(ClaimTypes.Surname)?.Value}".Trim()
                ?? User.FindFirst("given_name")?.Value
                ?? User.FindFirst("family_name")?.Value
                ?? null;

            string? createdByDisplay = null;

            if (!string.IsNullOrWhiteSpace(claimName))
            {
                createdByDisplay = claimName;
            }
            else
            {
                // 2) Fallback to DB lookup (Users table) — adjust property names to your schema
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

            // 3) Final fallback
            createdByDisplay ??= uploaderId.ToString();

            // Ensure web root
            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            Directory.CreateDirectory(webRoot);

            // Target folder for PDFs
            var articlesDir = Path.Combine(webRoot, "uploads", "articles");
            Directory.CreateDirectory(articlesDir);

            string? storedFileName = null;
            string? originalName = null;

            if (hasFile && dto.File is not null)
            {
                // only PDFs supported per your UI
                var ext = Path.GetExtension(dto.File.FileName).ToLowerInvariant();
                if (ext != ".pdf")
                    return BadRequest(new { message = "Only PDF files are supported for articles." });

                storedFileName = $"{Guid.NewGuid()}{ext}";
                var savePath = Path.Combine(articlesDir, storedFileName);

                await using (var fs = new FileStream(savePath, FileMode.Create))
                {
                    await dto.File.CopyToAsync(fs);
                }

                originalName = dto.File.FileName;
                // Public URL is: /uploads/articles/{storedFileName}
                // Frontend builds this via articlePdfUrl(fileName)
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
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = article.Id }, article);
        }

        // DELETE: api/v1/article/{id}
        [HttpDelete("{id:guid}")]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var article = await _context.Articles.FindAsync(id);
            if (article == null)
                return NotFound(new { message = $"Article {id} not found." });

            // Delete PDF file if present
            if (!string.IsNullOrWhiteSpace(article.FileName))
            {
                var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var filePath = Path.Combine(webRoot, "uploads", "articles", article.FileName);

                if (System.IO.File.Exists(filePath))
                {
                    try { System.IO.File.Delete(filePath); } catch { /* ignore */ }
                }
            }

            _context.Articles.Remove(article);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}