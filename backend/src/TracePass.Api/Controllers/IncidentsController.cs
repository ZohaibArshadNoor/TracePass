using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TracePass.Application.Common.Paging;
using TracePass.Application.Operations;
using TracePass.Domain.Entities;

namespace TracePass.Api.Controllers;

[ApiController]
[Route("api/incidents")]
[Authorize]
public class IncidentsController : ControllerBase
{
    private readonly IIncidentService _incidentService;
    private readonly IValidator<CreateIncidentRequest> _createValidator;
    private readonly IValidator<AssignIncidentRequest> _assignValidator;
    private readonly IValidator<ResolveIncidentRequest> _resolveValidator;

    public IncidentsController(
        IIncidentService incidentService,
        IValidator<CreateIncidentRequest> createValidator,
        IValidator<AssignIncidentRequest> assignValidator,
        IValidator<ResolveIncidentRequest> resolveValidator)
    {
        _incidentService = incidentService;
        _createValidator = createValidator;
        _assignValidator = assignValidator;
        _resolveValidator = resolveValidator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] PagedRequest request,
        [FromQuery] IncidentStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _incidentService.GetPagedAsync(request, status, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateIncidentRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(new
            {
                message = "Validation failed.",
                errors = validation.Errors.Select(e => new { field = e.PropertyName, message = e.ErrorMessage })
            });
        }

        return Ok(await _incidentService.CreateAsync(request, cancellationToken));
    }

    [HttpPost("{id:guid}/assign")]
    [Authorize(Policy = "AuditorOrAdmin")]
    public async Task<IActionResult> Assign(
        Guid id,
        [FromBody] AssignIncidentRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = await _assignValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(new
            {
                message = "Validation failed.",
                errors = validation.Errors.Select(e => new { field = e.PropertyName, message = e.ErrorMessage })
            });
        }

        var updated = await _incidentService.AssignAsync(id, request, cancellationToken);
        return updated is null ? NotFound(new { message = $"Incident '{id}' was not found." }) : Ok(updated);
    }

    [HttpPost("{id:guid}/resolve")]
    [Authorize(Policy = "AuditorOrAdmin")]
    public async Task<IActionResult> Resolve(
        Guid id,
        [FromBody] ResolveIncidentRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = await _resolveValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(new
            {
                message = "Validation failed.",
                errors = validation.Errors.Select(e => new { field = e.PropertyName, message = e.ErrorMessage })
            });
        }

        var updated = await _incidentService.ResolveAsync(id, request, cancellationToken);
        return updated is null ? NotFound(new { message = $"Incident '{id}' was not found." }) : Ok(updated);
    }
}
