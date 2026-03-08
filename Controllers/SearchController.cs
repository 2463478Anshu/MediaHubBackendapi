// Controllers/SearchController.cs
using System.Diagnostics;
using DigContMngtAndSubsPtfrmApi.DTOs;
using DigContMngtAndSubsPtfrmApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DigContMngtAndSubsPtfrmApi.Controllers
{
    [ApiController]
    [Route("api/v1/[controller]")] // => /api/v1/Search
    public class SearchController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly ILogger<SearchController> _logger;
        private readonly IWebHostEnvironment _env;

        public SearchController(AppDbContext db, ILogger<SearchController> logger, IWebHostEnvironment env)
        {
            _db = db;
            _logger = logger;
            _env = env;
        }

        [HttpGet]
        public async Task<IActionResult> Search([FromQuery] SearchQueryDto query, CancellationToken ct)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                // Normalize inputs
                var q = (query.Q ?? string.Empty).Trim();
                var type = (query.Type ?? "all").ToLowerInvariant();
                var categoryRaw = query.Category;
                var premium = query.Premium;
                var sortBy = (query.SortBy ?? "createdAt").ToLowerInvariant();
                var sortDir = (query.SortDir ?? "desc").ToLowerInvariant();
                var page = query.Page <= 0 ? 1 : query.Page;
                var pageSize = query.PageSize <= 0 ? 20 : query.PageSize;

                // --- Base queryables per type ---
                IQueryable<Video> vBase = _db.Videos.AsNoTracking();
                IQueryable<Podcast> pBase = _db.Podcasts.AsNoTracking();
                IQueryable<Article> aBase = _db.Articles.AsNoTracking();

                // Text matching — include Title/Description/Content AND Category
                if (!string.IsNullOrWhiteSpace(q))
                {
                    var like = $"%{q}%";

                    vBase = vBase.Where(v =>
                        EF.Functions.Like(v.Title, like) ||
                        EF.Functions.Like(v.Category ?? "", like)
                    // TODO (when you add tags):
                    // || EF.Functions.Like(v.TagsCsv ?? "", like)
                    );

                    pBase = pBase.Where(p =>
                        EF.Functions.Like(p.Title, like) ||
                        EF.Functions.Like(p.Description ?? "", like) ||
                        EF.Functions.Like(p.Category ?? "", like)
                    // TODO:
                    // || EF.Functions.Like(p.TagsCsv ?? "", like)
                    );

                    aBase = aBase.Where(a =>
                        EF.Functions.Like(a.Title, like) ||
                        EF.Functions.Like(a.Content ?? "", like) ||
                        EF.Functions.Like(a.OriginalFileName ?? "", like) ||
                        EF.Functions.Like(a.Category ?? "", like)
                    // TODO:
                    // || EF.Functions.Like(a.TagsCsv ?? "", like)
                    );
                }

                // Category filter (optional; case-insensitive)
                if (!string.IsNullOrWhiteSpace(categoryRaw))
                {
                    var c = categoryRaw.Trim().ToLower();
                    vBase = vBase.Where(v => (v.Category ?? "").ToLower() == c);
                    pBase = pBase.Where(p => (p.Category ?? "").ToLower() == c);
                    aBase = aBase.Where(a => (a.Category ?? "").ToLower() == c);
                }

                // Premium filter (optional)
                if (premium.HasValue)
                {
                    vBase = vBase.Where(v => v.Premium == premium.Value);
                    pBase = pBase.Where(p => p.Premium == premium.Value);
                    aBase = aBase.Where(a => a.Premium == premium.Value);
                }

                // Project to unified shape (note: ASP.NET JSON is camelCase by default)
                var vProj = vBase.Select(v => new SearchItemDto
                {
                    Id = v.Id,
                    Type = "video",
                    Title = v.Title,
                    Category = v.Category,
                    Premium = v.Premium,
                    CreatedAt = v.CreatedAt,
                    Extra = new { v.FilePath } // serializes as filePath
                });

                var pProj = pBase.Select(p => new SearchItemDto
                {
                    Id = p.Id,
                    Type = "podcast",
                    Title = p.Title,
                    Category = p.Category,
                    Premium = p.Premium,
                    CreatedAt = p.CreatedAt,
                    Extra = new { p.Duration, p.CoverImagePath, p.FilePath, p.Description } // duration, coverImagePath, filePath, description
                });

                var aProj = aBase.Select(a => new SearchItemDto
                {
                    Id = a.Id,
                    Type = "article",
                    Title = a.Title,
                    Category = a.Category,
                    Premium = a.Premium,
                    CreatedAt = a.CreatedAt,
                    Extra = new { a.FileName, a.OriginalFileName, a.Content } // fileName, originalFileName, content
                });

                // Execute based on "type"
                List<SearchItemDto> union;
                if (type == "video") union = await vProj.ToListAsync(ct);
                else if (type == "podcast") union = await pProj.ToListAsync(ct);
                else if (type == "article") union = await aProj.ToListAsync(ct);
                else
                {
                    var vv = await vProj.ToListAsync(ct);
                    var pp = await pProj.ToListAsync(ct);
                    var aa = await aProj.ToListAsync(ct);
                    union = vv.Concat(pp).Concat(aa).ToList();
                }

                // Sort in-memory (simple + safe)
                IEnumerable<SearchItemDto> sorted = (sortBy, sortDir) switch
                {
                    ("title", "asc") => union.OrderBy(x => x.Title),
                    ("title", "desc") => union.OrderByDescending(x => x.Title),
                    ("createdAt", "asc") => union.OrderBy(x => x.CreatedAt),
                    _ => union.OrderByDescending(x => x.CreatedAt)
                };

                // Pagination
                var total = sorted.Count();
                var items = sorted.Skip((page - 1) * pageSize).Take(pageSize).ToList();

                // Log + return
                sw.Stop();
                Response.Headers["X-Correlation-ID"] = HttpContext.TraceIdentifier;
                _logger.LogInformation("Search OK q='{Q}', type={Type}, category={Category}, premium={Premium}, total={Total}, page={Page}, size={Size}, durMs={Dur}",
                    q, type, categoryRaw ?? "-", premium, total, page, pageSize, sw.ElapsedMilliseconds);

                return Ok(new SearchResultDto
                {
                    Total = total,
                    Page = page,
                    PageSize = pageSize,
                    Items = items
                });
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Search canceled q='{Q}'", query.Q);
                return Problem(detail: "Search was canceled.", statusCode: StatusCodes.Status499ClientClosedRequest,
                    title: "Client closed request", type: "https://httpstatuses.com/499");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Search failed q='{Q}', type={Type}", query.Q, query.Type);
                return Problem(detail: _env.IsDevelopment() ? ex.ToString() : null,
                    statusCode: StatusCodes.Status500InternalServerError,
                    title: "Failed to perform search",
                    type: "https://httpstatuses.com/500");
            }
        }
    }
}