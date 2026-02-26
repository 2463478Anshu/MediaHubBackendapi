using System.Security.Claims;
using DigContMngtAndSubsPtfrmApi.Dtos.Engagement;
using DigContMngtAndSubsPtfrmApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigContMngtAndSubsPtfrmApi.Controllers
{
    [ApiController]
    [Route("api/v1/engagement/admin")]
    [Authorize(Policy = "IsAdmin")] // ← use resilient policy
    public class AdminEngagementController : ControllerBase
    {
        private readonly IAdminEngagementService _service;

        public AdminEngagementController(IAdminEngagementService service) => _service = service;

        private (Guid userId, bool hasUser) GetAdmin()
        {
            // With MapInboundClaims=false and NameClaimType="sub", ClaimTypes.NameIdentifier may not be set.
            // So check "sub" and ClaimTypes.NameIdentifier.
            var sub = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("uid");
            return Guid.TryParse(sub, out var uid) ? (uid, true) : (Guid.Empty, false);
        }

        [HttpGet("summary")]
        [ProducesResponseType(typeof(AdminEngagementSummaryDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<AdminEngagementSummaryDto>> GetSummary([FromQuery] string? type = "All")
        {
            var (uid, hasUser) = GetAdmin();
            if (!hasUser) return Unauthorized();
            var dto = await _service.GetAdminSummaryAsync(uid, type);
            return Ok(dto);
        }

        [HttpGet("comments")]
        [ProducesResponseType(typeof(PagedAdminCommentsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<PagedAdminCommentsDto>> GetComments([FromQuery] int limit = 50, [FromQuery] string? after = null)
        {
            var (uid, hasUser) = GetAdmin();
            if (!hasUser) return Unauthorized();
            var dto = await _service.GetAdminCommentsAsync(uid, limit, after);
            return Ok(dto);
        }

        [HttpPost("comments/{commentId:guid}/review")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> MarkReviewed([FromRoute] Guid commentId)
        {
            var (uid, hasUser) = GetAdmin();
            if (!hasUser) return Unauthorized();
            var ok = await _service.MarkCommentReviewedAsync(commentId, uid);
            return ok ? Ok() : NotFound();
        }

        [HttpGet("growth")]
        [ProducesResponseType(typeof(GrowthSeriesDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<GrowthSeriesDto>> GetGrowth([FromQuery] string metric = "views", [FromQuery] int weeks = 12)
        {
            var (uid, hasUser) = GetAdmin();
            if (!hasUser) return Unauthorized();
            var dto = await _service.GetGrowthAsync(uid, metric, weeks);
            return Ok(dto);
        }
    }
}