using System.Security.Claims;
using DigContMngtAndSubsPtfrmApi.Dtos.Engagement;
using DigContMngtAndSubsPtfrmApi.Models;
using DigContMngtAndSubsPtfrmApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigContMngtAndSubsPtfrmApi.Controllers
{
    [ApiController]
    [Route("api/v1/engagement")]
    public class EngagementController : ControllerBase
    {
        private readonly IEngagementService _service;

        public EngagementController(IEngagementService service) => _service = service;

        private static bool TryParseKind(string type, out ContentKind kind) =>
            Enum.TryParse(type, ignoreCase: true, out kind);

        private (Guid userId, string role, bool hasUser) GetActorOrAnonymous()
        {
            var role = User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "User";
            var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? User.FindFirstValue("uid");
            if (Guid.TryParse(sub, out var uid)) return (uid, role, true);
            return (Guid.Empty, role, false);
        }

        // Summary (likes, comments, creator info)
        [HttpGet("{type}/{contentId:guid}")]
        public async Task<ActionResult<EngagementSummaryDto>> GetSummary([FromRoute] string type, [FromRoute] Guid contentId)
        {
            if (!TryParseKind(type, out var kind)) return BadRequest("Invalid content type.");
            var (uid, _, hasUser) = GetActorOrAnonymous();
            var dto = await _service.GetSummaryAsync(kind, contentId, hasUser ? uid : null);
            return Ok(dto);
        }

        // Paged comments
        [HttpGet("{type}/{contentId:guid}/comments")]
        public async Task<ActionResult<PagedCommentsDto>> GetComments(
            [FromRoute] string type, [FromRoute] Guid contentId,
            [FromQuery] int limit = 20, [FromQuery] string? after = null)
        {
            if (!TryParseKind(type, out var kind)) return BadRequest("Invalid content type.");
            limit = Math.Clamp(limit, 1, 100);
            var page = await _service.GetCommentsAsync(kind, contentId, limit, after);
            return Ok(page);
        }

        // Likes
        [Authorize]
        [HttpPost("{type}/{contentId:guid}/likes")]
        public async Task<ActionResult> Like([FromRoute] string type, [FromRoute] Guid contentId)
        {
            if (!TryParseKind(type, out var kind))
                return BadRequest("Invalid content type.");

            var (uid, role, hasUser) = GetActorOrAnonymous();
            if (!hasUser)
                return Unauthorized();

            // Block Admins from affecting engagement
            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
                return Forbid(); // 403

            var created = await _service.LikeAsync(kind, contentId, uid, role);
            return created ? StatusCode(201) : NoContent();
        }

        [Authorize]
        [HttpDelete("{type}/{contentId:guid}/likes")]
        public async Task<ActionResult> Unlike([FromRoute] string type, [FromRoute] Guid contentId)
        {
            if (!TryParseKind(type, out var kind)) return BadRequest("Invalid content type.");
            var (uid, role, hasUser) = GetActorOrAnonymous();
            if (!hasUser) return Unauthorized();

            var removed = await _service.UnlikeAsync(kind, contentId, uid, role);
            return removed ? Ok() : NoContent();
        }

        // Comments
        [Authorize]
        [HttpPost("{type}/{contentId:guid}/comments")]
        public async Task<ActionResult> AddComment([FromRoute] string type, [FromRoute] Guid contentId, [FromBody] CreateCommentRequest request)
        {
            if (!TryParseKind(type, out var kind))
                return BadRequest("Invalid content type.");

            var (uid, role, hasUser) = GetActorOrAnonymous();
            if (!hasUser)
                return Unauthorized();

            // Block Admins from affecting engagement
            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
                return Forbid(); // 403

            var id = await _service.AddCommentAsync(kind, contentId, uid, role, request.Body);
            return CreatedAtAction(nameof(GetComments), new { type, contentId }, new { commentId = id });
        }
        //DElete Comment

        [Authorize]
        [HttpDelete("comments/{commentId:guid}")]
        public async Task<ActionResult> DeleteComment([FromRoute] Guid commentId)
        {
            var (uid, role, hasUser) = GetActorOrAnonymous();
            if (!hasUser) return Unauthorized();

            var ok = await _service.DeleteCommentAsync(commentId, uid, role);
            return ok ? Ok() : NotFound();
        }

        // NOTE: "views" endpoint here — For Engagement Tracking.

        // Views (anonymous allowed)
        // Views (auth required; Admins blocked)
        [Authorize]
        [HttpPost("{type}/{contentId:guid}/views")]
        public async Task<ActionResult> AddView(
            [FromRoute] string type,
            [FromRoute] Guid contentId,
            [FromBody] TrackViewRequest? request)
        {
            if (!TryParseKind(type, out var kind))
                return BadRequest("Invalid content type.");

            var (uid, userRole, hasUser) = GetActorOrAnonymous();
            if (!hasUser)
                return Unauthorized(); // 401

            // Admins are authenticated but not permitted to affect engagement metrics.
            if (string.Equals(userRole, "Admin", StringComparison.OrdinalIgnoreCase))
                return Forbid(); // 403

            // If client didn't send the body or didn't reach the threshold, do nothing (idempotent no-op).
            var watched = request?.WatchedSeconds ?? 0;

            await _service.AddViewAsync(kind, contentId, uid, userRole, watched);

            // Always 204 to keep client simple; increment (if any) is done server-side.
            return NoContent();
        }

    }
}