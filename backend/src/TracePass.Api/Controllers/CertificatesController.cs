using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TracePass.Application.Certificates;
using TracePass.Application.Common.Paging;
using TracePass.Domain.Entities;

namespace TracePass.Api.Controllers;

[ApiController]
[Route("api/certificates")]
[Authorize]
public class CertificatesController : ControllerBase
{
    private readonly ICertificateService _certificateService;
    private readonly IValidator<CreateCertificateRequest> _validator;

    public CertificatesController(
        ICertificateService certificateService,
        IValidator<CreateCertificateRequest> validator)
    {
        _certificateService = certificateService;
        _validator = validator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] PagedRequest request,
        [FromQuery] Guid? productId = null,
        [FromQuery] Guid? organizationId = null,
        [FromQuery] CertType? certType = null,
        [FromQuery] VerificationStatus? verificationStatus = null,
        [FromQuery] bool? expiringSoonOnly = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _certificateService.GetPagedAsync(
            request, productId, organizationId, certType, verificationStatus, expiringSoonOnly, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var cert = await _certificateService.GetByIdAsync(id, cancellationToken);
        return cert is null
            ? NotFound(new { message = $"Certificate '{id}' was not found." })
            : Ok(cert);
    }

    [HttpPost]
    [Authorize(Policy = "SupplyChainActor")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<IActionResult> Create(
        [FromForm] CreateCertificateRequest request,
        IFormFile? file,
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

        FileUploadPayload? upload = null;
        if (file is not null)
        {
            upload = new FileUploadPayload
            {
                FileName = file.FileName,
                ContentType = file.ContentType,
                SizeBytes = file.Length,
                Content = file.OpenReadStream()
            };
        }

        var created = await _certificateService.CreateAsync(request, upload, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("{id:guid}/verify")]
    [Authorize(Policy = "AuditorOrAdmin")]
    public async Task<IActionResult> Verify(
        Guid id,
        [FromBody] VerifyCertificateRequest? request,
        CancellationToken cancellationToken = default)
    {
        var updated = await _certificateService.VerifyAsync(id, true, request?.Notes, cancellationToken);
        return updated is null
            ? NotFound(new { message = $"Certificate '{id}' was not found." })
            : Ok(updated);
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Policy = "AuditorOrAdmin")]
    public async Task<IActionResult> Reject(
        Guid id,
        [FromBody] VerifyCertificateRequest? request,
        CancellationToken cancellationToken = default)
    {
        var updated = await _certificateService.VerifyAsync(id, false, request?.Notes, cancellationToken);
        return updated is null
            ? NotFound(new { message = $"Certificate '{id}' was not found." })
            : Ok(updated);
    }

    [HttpGet("{id:guid}/file")]
    public async Task<IActionResult> DownloadFile(Guid id, CancellationToken cancellationToken = default)
    {
        var download = await _certificateService.DownloadCertificateFileAsync(id, cancellationToken);
        return download is null
            ? NotFound(new { message = $"Certificate file for '{id}' was not found." })
            : File(download.Stream, download.ContentType, download.FileName);
    }
}
