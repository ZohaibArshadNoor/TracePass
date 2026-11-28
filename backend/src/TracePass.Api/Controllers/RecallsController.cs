using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TracePass.Application.Common.Paging;
using TracePass.Application.Operations;
using TracePass.Domain.Entities;

namespace TracePass.Api.Controllers;

[ApiController]
[Route("api/recalls")]
[Authorize]
public class RecallsController : ControllerBase
{
    private readonly IRecallService _recallService;
    private readonly IValidator<CreateRecallRequest> _validator;

    public RecallsController(IRecallService recallService, IValidator<CreateRecallRequest> validator)
    {
        _recallService = recallService;
        _validator = validator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] PagedRequest request,
        [FromQuery] RecallStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _recallService.GetPagedAsync(request, status, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var recall = await _recallService.GetByIdAsync(id, cancellationToken);
        return recall is null ? NotFound(new { message = $"Recall '{id}' was not found." }) : Ok(recall);
    }

    [HttpPost]
    [Authorize(Policy = "ManufacturerAuditorOrAdmin")]
    public async Task<IActionResult> Create(
        [FromBody] CreateRecallRequest request,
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

        var recall = await _recallService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = recall.Id }, recall);
    }

    [HttpPost("{id:guid}/acknowledge")]
    public async Task<IActionResult> Acknowledge(Guid id, CancellationToken cancellationToken = default)
    {
        var recall = await _recallService.AcknowledgeAsync(id, cancellationToken);
        return recall is null
            ? NotFound(new { message = $"Recall notice for '{id}' was not found for your organization." })
            : Ok(recall);
    }

    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = "ManufacturerAuditorOrAdmin")]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken = default)
    {
        var recall = await _recallService.CloseAsync(id, cancellationToken);
        return recall is null ? NotFound(new { message = $"Recall '{id}' was not found." }) : Ok(recall);
    }
}
