using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TracePass.Application.Common.Paging;
using TracePass.Application.Traceability;
using TracePass.Domain.Entities;

namespace TracePass.Api.Controllers;

[ApiController]
[Route("api/events")]
[Authorize]
public class EventsController : ControllerBase
{
    private readonly ITraceabilityService _traceabilityService;
    private readonly IValidator<CreateSupplyChainEventRequest> _validator;

    public EventsController(
        ITraceabilityService traceabilityService,
        IValidator<CreateSupplyChainEventRequest> validator)
    {
        _traceabilityService = traceabilityService;
        _validator = validator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] PagedRequest request,
        [FromQuery] Guid? productId = null,
        [FromQuery] Guid? batchId = null,
        [FromQuery] SupplyChainEventType? eventType = null,
        [FromQuery] Guid? organizationId = null,
        [FromQuery] DateTimeOffset? fromDate = null,
        [FromQuery] DateTimeOffset? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _traceabilityService.GetEventsAsync(
            request, productId, batchId, eventType, organizationId, fromDate, toDate, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "SupplyChainActor")]
    public async Task<IActionResult> Create(
        [FromBody] CreateSupplyChainEventRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(new
            {
                message = "Validation failed.",
                errors = validation.Errors.Select(e => new { field = e.PropertyName, message = e.ErrorMessage })
            });
        }

        var created = await _traceabilityService.CreateEventAsync(request, cancellationToken);
        return Ok(created);
    }
}
