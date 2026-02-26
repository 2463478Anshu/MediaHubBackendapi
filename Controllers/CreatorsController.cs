using System.Security.Claims;
using DigContMngtAndSubsPtfrmApi.Dtos.Engagement;
using DigContMngtAndSubsPtfrmApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigContMngtAndSubsPtfrmApi.Controllers
{
    [ApiController]
    [Route("api/v1/creators")]
    public class CreatorsController : ControllerBase
    {
        private readonly ICreatorFollowService _service;

        public CreatorsController(ICreatorFollowService service) => _service = service;

        private (Guid userId, string role, bool hasUser) GetActorOrAnonymous()
        {
            var role = User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "User";
            var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? User.FindFirstValue("uid");

            if (Guid.TryParse(sub, out var uid)) return (uid, role, true);
            return (Guid.Empty, role, false);
        }

        [HttpGet("{creatorUserId:guid}")]
        public async Task<ActionResult<CreatorSummaryDto>> GetCreatorSummary([FromRoute] Guid creatorUserId)
        {
            var (uid, _, hasUser) = GetActorOrAnonymous();
            var dto = await _service.GetCreatorSummaryAsync(creatorUserId, hasUser ? uid : null);
            return Ok(dto);
        }

        [Authorize]
        [HttpPost("{creatorUserId:guid}/subscriptions")]
        public async Task<ActionResult> FollowCreator([FromRoute] Guid creatorUserId)
        {
            var (uid, role, hasUser) = GetActorOrAnonymous();
            if (!hasUser) return Unauthorized();

            var created = await _service.FollowAsync(creatorUserId, uid, role);
            return created ? StatusCode(201) : NoContent();
        }

        [Authorize]
        [HttpDelete("{creatorUserId:guid}/subscriptions")]
        public async Task<ActionResult> UnfollowCreator([FromRoute] Guid creatorUserId)
        {
            var (uid, role, hasUser) = GetActorOrAnonymous();
            if (!hasUser) return Unauthorized();

            var removed = await _service.UnfollowAsync(creatorUserId, uid, role);
            return removed ? Ok() : NoContent();
        }
    }
}