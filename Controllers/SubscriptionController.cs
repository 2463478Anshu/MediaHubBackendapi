// Controllers/SubscriptionController.cs
using System.Diagnostics;
using System.Security.Claims;
using DigContMngtAndSubsPtfrmApi.DTOs;
using DigContMngtAndSubsPtfrmApi.Models;
using DigContMngtAndSubsPtfrmApi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigContMngtAndSubsPtfrmApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SubscriptionController : ControllerBase
    {
        private readonly ISubscriptionService _service;
        private readonly ILogger<SubscriptionController> _logger;
        private readonly IWebHostEnvironment _env;

        public SubscriptionController(ISubscriptionService service, ILogger<SubscriptionController> logger, IWebHostEnvironment env)
        {
            _service = service;
            _logger = logger;
            _env = env;
        }

        private bool TryResolveUserId(out Guid userId)
        {
            var uidRaw =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
                User.FindFirst("sub")?.Value ??
                Request.Headers["X-User-Id"].FirstOrDefault();
            return Guid.TryParse(uidRaw, out userId);
        }

        // GET /api/subscription/me/current
        [HttpGet("me/current")]
        [Authorize]
        public async Task<IActionResult> GetMyCurrent(CancellationToken ct)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                if (!TryResolveUserId(out var userId))
                {
                    return BadRequest(new ProblemDetails
                    {
                        Title = "Missing user id",
                        Detail = "Missing or invalid user id (claim or X-User-Id header).",
                        Status = StatusCodes.Status400BadRequest,
                        Type = "https://httpstatuses.com/400"
                    });
                }

                var current = await _service.GetCurrentAsync(userId, ct);
                Response.Headers["X-Correlation-ID"] = HttpContext.TraceIdentifier;
                sw.Stop();

                if (current is null)
                {
                    _logger.LogInformation("No active subscription user={UserId} durMs={Dur}", userId, sw.ElapsedMilliseconds);
                    return NoContent();
                }

                var dto = new SubscriptionDto
                {
                    SubscriptionId = current.SubscriptionId,
                    Plan = current.Plan.ToString(),
                    Status = current.Status.ToString(),
                    StartDate = current.StartDate,
                    EndDate = current.EndDate,
                    Amount = current.Amount,
                    Currency = current.Currency,
                    PaymentReference = current.PaymentReference,
                    AutoRenew = current.AutoRenew
                };

                _logger.LogInformation("Current subscription returned user={UserId} sub={SubId} durMs={Dur}",
                    userId, current.SubscriptionId, sw.ElapsedMilliseconds);

                return Ok(dto);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("GetMyCurrent canceled");
                return Problem(detail: "Request was canceled.", statusCode: StatusCodes.Status499ClientClosedRequest,
                    title: "Client closed request", type: "https://httpstatuses.com/499");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetMyCurrent failed");
                return Problem(detail: _env.IsDevelopment() ? ex.ToString() : null,
                    statusCode: StatusCodes.Status500InternalServerError,
                    title: "Failed to fetch current subscription",
                    type: "https://httpstatuses.com/500");
            }
        }

        // POST /api/subscription/quote
        [HttpPost("quote")]
        [Authorize]
        public async Task<IActionResult> Quote([FromBody] QuoteSubscriptionRequestDto req, CancellationToken ct)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                if (!TryResolveUserId(out var userId))
                {
                    return BadRequest(new ProblemDetails
                    {
                        Title = "Missing user id",
                        Detail = "Missing or invalid user id (claim or X-User-Id header).",
                        Status = StatusCodes.Status400BadRequest,
                        Type = "https://httpstatuses.com/400"
                    });
                }

                var result = await _service.QuoteAsync(userId, req.Plan, ct);
                Response.Headers["X-Correlation-ID"] = HttpContext.TraceIdentifier;
                sw.Stop();

                return result.Status switch
                {
                    QuoteStatus.Success => Ok(new
                    {
                        plan = result.Data!.Plan,
                        startDate = result.Data!.StartDate,
                        endDate = result.Data!.EndDate,
                        amount = result.Data!.Amount,
                        currency = result.Data!.Currency
                    }),
                    QuoteStatus.AlreadyActive => Conflict(new ProblemDetails
                    {
                        Title = "Already subscribed",
                        Detail = "You already have an active subscription.",
                        Status = StatusCodes.Status409Conflict,
                        Type = "https://httpstatuses.com/409"
                    }),
                    _ => UnprocessableEntity(new ProblemDetails
                    {
                        Title = "Unknown plan",
                        Detail = "The selected plan is not available.",
                        Status = StatusCodes.Status422UnprocessableEntity,
                        Type = "https://httpstatuses.com/422"
                    })
                };
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Quote canceled");
                return Problem(detail: "Request was canceled.", statusCode: StatusCodes.Status499ClientClosedRequest,
                    title: "Client closed request", type: "https://httpstatuses.com/499");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Quote failed");
                return Problem(detail: _env.IsDevelopment() ? ex.ToString() : null,
                    statusCode: StatusCodes.Status500InternalServerError,
                    title: "Failed to generate quote",
                    type: "https://httpstatuses.com/500");
            }
        }

        // POST /api/subscription/confirm
        // Uses ConfirmSubscriptionRequestDto so FluentValidation can validate like other modules.
        [HttpPost("confirm")]
        [Authorize]
        public async Task<IActionResult> Confirm([FromBody] ConfirmSubscriptionRequestDto req, CancellationToken ct)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                if (!TryResolveUserId(out var userId))
                {
                    return BadRequest(new ProblemDetails
                    {
                        Title = "Missing user id",
                        Detail = "Missing or invalid user id (claim or X-User-Id header).",
                        Status = StatusCodes.Status400BadRequest,
                        Type = "https://httpstatuses.com/400"
                    });
                }

                var result = await _service.ConfirmAsync(userId, req.Plan, req.PaymentReference, req.AutoRenew, ct);
                Response.Headers["X-Correlation-ID"] = HttpContext.TraceIdentifier;
                sw.Stop();

                return result.Status switch
                {
                    ConfirmStatus.Success => CreatedAtAction(nameof(GetMyCurrent), null, new
                    {
                        subscriptionId = result.Created!.SubscriptionId,
                        plan = result.Created.Plan.ToString(),
                        status = result.Created.Status.ToString(),
                        startDate = result.Created.StartDate,
                        endDate = result.Created.EndDate,
                        amount = result.Created.Amount,
                        currency = result.Created.Currency,
                        autoRenew = result.Created.AutoRenew
                    }),

                    ConfirmStatus.AlreadyActive => Conflict(new ProblemDetails
                    {
                        Title = "Already subscribed",
                        Detail = "You already have an active subscription.",
                        Status = StatusCodes.Status409Conflict,
                        Type = "https://httpstatuses.com/409"
                    }),

                    ConfirmStatus.UnknownPlan => UnprocessableEntity(new ProblemDetails
                    {
                        Title = "Unknown plan",
                        Detail = "The selected plan is not available.",
                        Status = StatusCodes.Status422UnprocessableEntity,
                        Type = "https://httpstatuses.com/422"
                    }),

                    ConfirmStatus.PaymentRejected => UnprocessableEntity(new ProblemDetails
                    {
                        Title = "Payment rejected",
                        Detail = "The payment could not be verified.",
                        Status = StatusCodes.Status422UnprocessableEntity,
                        Type = "https://httpstatuses.com/422"
                    }),

                    _ => StatusCode(StatusCodes.Status500InternalServerError, new ProblemDetails
                    {
                        Title = "Subscription failed",
                        Detail = "Unexpected error while creating subscription.",
                        Status = StatusCodes.Status500InternalServerError,
                        Type = "https://httpstatuses.com/500"
                    })
                };
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Confirm canceled");
                return Problem(detail: "Request was canceled.", statusCode: StatusCodes.Status499ClientClosedRequest,
                    title: "Client closed request", type: "https://httpstatuses.com/499");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Confirm failed");
                return Problem(detail: _env.IsDevelopment() ? ex.ToString() : null,
                    statusCode: StatusCodes.Status500InternalServerError,
                    title: "Failed to create subscription",
                    type: "https://httpstatuses.com/500");
            }
        }
    }
}
