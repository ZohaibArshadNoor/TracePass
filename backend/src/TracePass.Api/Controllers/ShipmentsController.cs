using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TracePass.Application.Common.Paging;
using TracePass.Application.Traceability;
using TracePass.Domain.Entities;

namespace TracePass.Api.Controllers;

[ApiController]
[Route("api/shipments")]
[Authorize]
public class ShipmentsController : ControllerBase
{
    private readonly ITraceabilityService _traceabilityService;
    private readonly IValidator<CreateShipmentRequest> _validator;

    public ShipmentsController(
        ITraceabilityService traceabilityService,
        IValidator<CreateShipmentRequest> validator)
    {
        _traceabilityService = traceabilityService;
        _validator = validator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] PagedRequest request,
        [FromQuery] Guid? productId = null,
        [FromQuery] Guid? batchId = null,
        [FromQuery] ShipmentStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _traceabilityService.GetShipmentsAsync(request, productId, batchId, status, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "SupplyChainActor")]
    public async Task<IActionResult> Create(
        [FromBody] CreateShipmentRequest request,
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

        var created = await _traceabilityService.CreateShipmentAsync(request, cancellationToken);
        return Ok(created);
    }

    [HttpPost("{id:guid}/receive")]
    [Authorize(Policy = "SupplyChainActor")]
    public async Task<IActionResult> Receive(
        Guid id,
        [FromBody] ReceiveShipmentRequest? request,
        CancellationToken cancellationToken = default)
    {
        var result = await _traceabilityService.ReceiveShipmentAsync(
            id,
            request ?? new ReceiveShipmentRequest(),
            cancellationToken);

        return result is null
            ? NotFound(new { message = $"Shipment '{id}' was not found." })
            : Ok(result);
    }
}
