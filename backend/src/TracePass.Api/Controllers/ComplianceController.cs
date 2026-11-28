using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TracePass.Application.Compliance;

namespace TracePass.Api.Controllers;

[ApiController]
[Route("api/compliance")]
[Authorize]
public class ComplianceController : ControllerBase
{
    private readonly IComplianceService _complianceService;
    private readonly IValidator<UpdateComplianceRuleRequest> _ruleValidator;
    private readonly IValidator<SubmitComplianceReviewRequest> _reviewValidator;

    public ComplianceController(
        IComplianceService complianceService,
        IValidator<UpdateComplianceRuleRequest> ruleValidator,
        IValidator<SubmitComplianceReviewRequest> reviewValidator)
    {
        _complianceService = complianceService;
        _ruleValidator = ruleValidator;
        _reviewValidator = reviewValidator;
    }

    [HttpGet("rules")]
    public async Task<IActionResult> GetRules(CancellationToken cancellationToken = default)
    {
        return Ok(await _complianceService.GetRulesAsync(cancellationToken));
    }

    [HttpPut("rules/{id:guid}")]
    [Authorize(Policy = "AdministratorOnly")]
    public async Task<IActionResult> UpdateRule(
        Guid id,
        [FromBody] UpdateComplianceRuleRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = await _ruleValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(new
            {
                message = "Validation failed.",
                errors = validation.Errors.Select(e => new { field = e.PropertyName, message = e.ErrorMessage })
            });
        }

        var updated = await _complianceService.UpdateRuleAsync(id, request, cancellationToken);
        return updated is null
            ? NotFound(new { message = $"Compliance rule '{id}' was not found." })
            : Ok(updated);
    }

    [HttpPost("products/{productId:guid}/run")]
    [Authorize(Policy = "ManufacturerAuditorOrAdmin")]
    public async Task<IActionResult> RunCheck(Guid productId, CancellationToken cancellationToken = default)
    {
        var run = await _complianceService.RunCheckAsync(productId, cancellationToken);
        return run is null
            ? NotFound(new { message = $"Product passport '{productId}' was not found." })
            : Ok(run);
    }

    [HttpGet("products/{productId:guid}/history")]
    public async Task<IActionResult> GetHistory(Guid productId, CancellationToken cancellationToken = default)
    {
        var history = await _complianceService.GetHistoryAsync(productId, cancellationToken);
        return history is null
            ? NotFound(new { message = $"Product passport '{productId}' was not found." })
            : Ok(history);
    }

    [HttpPost("reviews")]
    [Authorize(Policy = "AuditorOrAdmin")]
    public async Task<IActionResult> SubmitReview(
        [FromBody] SubmitComplianceReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = await _reviewValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return BadRequest(new
            {
                message = "Validation failed.",
                errors = validation.Errors.Select(e => new { field = e.PropertyName, message = e.ErrorMessage })
            });
        }

        var review = await _complianceService.SubmitReviewAsync(request, cancellationToken);
        return review is null
            ? NotFound(new { message = $"Product passport '{request.ProductId}' was not found." })
            : Ok(review);
    }
}
