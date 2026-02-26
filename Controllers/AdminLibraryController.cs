using System.Security.Claims;
using DigContMngtAndSubsPtfrmApi.Dtos.Library;
using DigContMngtAndSubsPtfrmApi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigContMngtAndSubsPtfrmApi.Controllers
{
    /// <summary>
    /// Admin-only Media Library endpoints (Videos, Articles, Podcasts owned by the current Admin).
    /// </summary>
    [ApiController]
    [Route("api/v1/engagement/admin")]
    [Authorize(Policy = "IsAdmin")]
    [Produces("application/json")]
    public sealed class AdminLibraryController : ControllerBase
    {
        private readonly IAdminMediaLibraryService _library;

        public AdminLibraryController(IAdminMediaLibraryService library)
        {
            _library = library;
        }

        /// <summary>
        /// Returns a unified, paged list of media uploaded by the current admin.
        /// </summary>
        /// <param name="type">All | Video | Article | Podcast (default: All)</param>
        /// <param name="q">Free-text search over title, file name, category, or ID</param>
        /// <param name="category">Exact category match (case-insensitive)</param>
        /// <param name="limit">Page size (1..100, default 50)</param>
        /// <param name="after">Opaque cursor returned by the previous page</param>
        /// <param name="ct">Cancellation token</param>
        [HttpGet("library")]
        [ProducesResponseType(typeof(PagedAdminLibraryDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<PagedAdminLibraryDto>> GetLibrary(
            [FromQuery] string? type = "All",
            [FromQuery] string? q = null,
            [FromQuery] string? category = null,
            [FromQuery] int limit = 50,
            [FromQuery] string? after = null,
            CancellationToken ct = default)
        {
            // Derive admin user id from token (sub). Our Program.cs maps NameClaimType="sub".
            var sub = User.FindFirstValue("sub")
                      ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? User.FindFirstValue("uid");

            if (!Guid.TryParse(sub, out var adminUserId))
                return Unauthorized();

            // Normalize and clamp in the filter (service will also guard)
            var filter = new AdminLibraryFilter
            {
                Type = type ?? "All",
                Q = q,
                Category = category,
                Limit = limit,
                After = after
            };

            var dto = await _library.GetLibraryAsync(adminUserId, filter, ct);
            return Ok(dto);
        }
    }
}