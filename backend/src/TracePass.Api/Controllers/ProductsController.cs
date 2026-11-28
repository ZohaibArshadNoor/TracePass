using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TracePass.Application.Common.Paging;
using TracePass.Application.Passports;
using TracePass.Application.Traceability;
using TracePass.Domain.Entities;

namespace TracePass.Api.Controllers;

[ApiController]
[Route("api/products")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly ITraceabilityService _traceabilityService;
    private readonly IValidator<CreateProductRequest> _createValidator;
    private readonly IValidator<UpdateProductRequest> _updateValidator;
    private readonly IValidator<UpdateCompositionRequest> _compositionValidator;
    private readonly IValidator<UpdateClaimsRequest> _claimsValidator;
    private readonly IValidator<UpdateSustainabilityRequest> _sustainabilityValidator;
    private readonly IValidator<CreateBatchRequest> _createBatchValidator;
    private readonly IValidator<UpdateBatchRequest> _updateBatchValidator;

    public ProductsController(
        IProductService productService,
        ITraceabilityService traceabilityService,
        IValidator<CreateProductRequest> createValidator,
        IValidator<UpdateProductRequest> updateValidator,
        IValidator<UpdateCompositionRequest> compositionValidator,
        IValidator<UpdateClaimsRequest> claimsValidator,
        IValidator<UpdateSustainabilityRequest> sustainabilityValidator,
        IValidator<CreateBatchRequest> createBatchValidator,
        IValidator<UpdateBatchRequest> updateBatchValidator)
    {
        _productService = productService;
        _traceabilityService = traceabilityService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _compositionValidator = compositionValidator;
        _claimsValidator = claimsValidator;
        _sustainabilityValidator = sustainabilityValidator;
        _createBatchValidator = createBatchValidator;
        _updateBatchValidator = updateBatchValidator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] PagedRequest request,
        [FromQuery] PassportStatus? status = null,
        [FromQuery] string? category = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _productService.GetPagedAsync(request, status, category, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _productService.GetByIdAsync(id, cancellationToken);
        return product is null
            ? NotFound(new { message = $"Product passport '{id}' was not found." })
            : Ok(product);
    }

    [HttpPost]
    [Authorize(Policy = "ManufacturerOrAdmin")]
    public async Task<IActionResult> Create(
        [FromBody] CreateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ValidationBadRequest(validation);
        }

        var product = await _productService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "ManufacturerOrAdmin")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ValidationBadRequest(validation);
        }

        var product = await _productService.UpdateAsync(id, request, cancellationToken);
        return product is null
            ? NotFound(new { message = $"Product passport '{id}' was not found." })
            : Ok(product);
    }

    [HttpPut("{id:guid}/materials")]
    [Authorize(Policy = "ManufacturerOrAdmin")]
    public async Task<IActionResult> UpdateComposition(
        Guid id,
        [FromBody] UpdateCompositionRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = await _compositionValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ValidationBadRequest(validation);
        }

        var product = await _productService.UpdateCompositionAsync(id, request, cancellationToken);
        return product is null
            ? NotFound(new { message = $"Product passport '{id}' was not found." })
            : Ok(product);
    }

    [HttpPut("{id:guid}/claims")]
    [Authorize(Policy = "ManufacturerOrAdmin")]
    public async Task<IActionResult> UpdateClaims(
        Guid id,
        [FromBody] UpdateClaimsRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = await _claimsValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ValidationBadRequest(validation);
        }

        var product = await _productService.UpdateClaimsAsync(id, request, cancellationToken);
        return product is null
            ? NotFound(new { message = $"Product passport '{id}' was not found." })
            : Ok(product);
    }

    [HttpPut("{id:guid}/sustainability")]
    [Authorize(Policy = "ManufacturerOrAdmin")]
    public async Task<IActionResult> UpdateSustainability(
        Guid id,
        [FromBody] UpdateSustainabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = await _sustainabilityValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ValidationBadRequest(validation);
        }

        var product = await _productService.UpdateSustainabilityAsync(id, request, cancellationToken);
        return product is null
            ? NotFound(new { message = $"Product passport '{id}' was not found." })
            : Ok(product);
    }

    [HttpPost("{id:guid}/batches")]
    [Authorize(Policy = "ManufacturerOrAdmin")]
    public async Task<IActionResult> AddBatch(
        Guid id,
        [FromBody] CreateBatchRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = await _createBatchValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ValidationBadRequest(validation);
        }

        var batch = await _productService.AddBatchAsync(id, request, cancellationToken);
        return batch is null
            ? NotFound(new { message = $"Product passport '{id}' was not found." })
            : Ok(batch);
    }

    [HttpPut("{id:guid}/batches/{batchId:guid}")]
    [Authorize(Policy = "ManufacturerOrAdmin")]
    public async Task<IActionResult> UpdateBatch(
        Guid id,
        Guid batchId,
        [FromBody] UpdateBatchRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = await _updateBatchValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ValidationBadRequest(validation);
        }

        var batch = await _productService.UpdateBatchAsync(id, batchId, request, cancellationToken);
        return batch is null
            ? NotFound(new { message = $"Batch '{batchId}' for product '{id}' was not found." })
            : Ok(batch);
    }

    [HttpDelete("{id:guid}/batches/{batchId:guid}")]
    [Authorize(Policy = "ManufacturerOrAdmin")]
    public async Task<IActionResult> DeleteBatch(
        Guid id,
        Guid batchId,
        CancellationToken cancellationToken = default)
    {
        var deleted = await _productService.DeleteBatchAsync(id, batchId, cancellationToken);
        return deleted
            ? NoContent()
            : NotFound(new { message = $"Batch '{batchId}' for product '{id}' was not found." });
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = "ManufacturerOrAdmin")]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _productService.SubmitAsync(id, cancellationToken);
        return product is null
            ? NotFound(new { message = $"Product passport '{id}' was not found." })
            : Ok(product);
    }

    [HttpPost("{id:guid}/publish")]
    [Authorize(Policy = "ManufacturerOrAdmin")]
    public async Task<IActionResult> Publish(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _productService.PublishAsync(id, cancellationToken);
        return product is null
            ? NotFound(new { message = $"Product passport '{id}' was not found." })
            : Ok(product);
    }

    [HttpGet("{id:guid}/qr")]
    public async Task<IActionResult> GetQr(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await _productService.GetOrGenerateQrAsync(id, cancellationToken);
        if (result is null)
        {
            return NotFound(new { message = $"Product passport '{id}' was not found." });
        }

        return Ok(new
        {
            result.Value.Metadata.Id,
            result.Value.Metadata.CodeValue,
            result.Value.Metadata.GeneratedAt,
            imageBase64 = Convert.ToBase64String(result.Value.PngBytes)
        });
    }

    [HttpGet("{id:guid}/qr/download")]
    public async Task<IActionResult> DownloadQr(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await _productService.GetOrGenerateQrAsync(id, cancellationToken);
        if (result is null)
        {
            return NotFound(new { message = $"Product passport '{id}' was not found." });
        }

        return File(result.Value.PngBytes, "image/png", $"tracepass-qr-{id:N}.png");
    }

    [HttpGet("{id:guid}/timeline")]
    public async Task<IActionResult> GetTimeline(
        Guid id,
        [FromQuery] TimelineFilterQuery filter,
        CancellationToken cancellationToken = default)
    {
        var timeline = await _traceabilityService.GetProductTimelineAsync(id, filter, cancellationToken);
        return timeline is null
            ? NotFound(new { message = $"Product passport '{id}' was not found." })
            : Ok(timeline);
    }

    private BadRequestObjectResult ValidationBadRequest(FluentValidation.Results.ValidationResult validation)
    {
        return BadRequest(new
        {
            message = "Validation failed.",
            errors = validation.Errors.Select(e => new { field = e.PropertyName, message = e.ErrorMessage })
        });
    }
}
