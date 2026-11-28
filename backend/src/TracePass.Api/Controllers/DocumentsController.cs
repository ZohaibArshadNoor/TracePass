using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TracePass.Application.Certificates;
using TracePass.Application.Common.Paging;

namespace TracePass.Api.Controllers;

[ApiController]
[Route("api/documents")]
[Authorize]
public class DocumentsController : ControllerBase
{
    private readonly ICertificateService _certificateService;

    public DocumentsController(ICertificateService certificateService)
    {
        _certificateService = certificateService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] PagedRequest request,
        [FromQuery] Guid? productId = null,
        [FromQuery] Guid? organizationId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _certificateService.GetDocumentsAsync(request, productId, organizationId, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "SupplyChainActor")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        [FromForm] Guid? organizationId,
        [FromForm] Guid? productId,
        [FromForm] Guid? batchId,
        [FromForm] string? description,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        if (file is null)
        {
            return BadRequest(new { message = "A file upload is required." });
        }

        var payload = new FileUploadPayload
        {
            FileName = file.FileName,
            ContentType = file.ContentType,
            SizeBytes = file.Length,
            Content = file.OpenReadStream()
        };

        var created = await _certificateService.UploadDocumentAsync(
            organizationId,
            productId,
            batchId,
            description ?? string.Empty,
            payload,
            cancellationToken);

        return Ok(created);
    }

    [HttpGet("{id:guid}/file")]
    public async Task<IActionResult> DownloadFile(Guid id, CancellationToken cancellationToken = default)
    {
        var download = await _certificateService.DownloadDocumentFileAsync(id, cancellationToken);
        return download is null
            ? NotFound(new { message = $"Document file for '{id}' was not found." })
            : File(download.Stream, download.ContentType, download.FileName);
    }
}
