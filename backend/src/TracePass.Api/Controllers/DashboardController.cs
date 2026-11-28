using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TracePass.Application.Operations;

namespace TracePass.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly IPdfReportService _pdfReportService;

    public DashboardController(IDashboardService dashboardService, IPdfReportService pdfReportService)
    {
        _dashboardService = dashboardService;
        _pdfReportService = pdfReportService;
    }

    [HttpGet("dashboard/summary")]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken = default)
    {
        return Ok(await _dashboardService.GetSummaryAsync(cancellationToken));
    }

    [HttpGet("reports/products/{productId:guid}/passport-pdf")]
    public async Task<IActionResult> DownloadPassportPdf(Guid productId, CancellationToken cancellationToken = default)
    {
        var bytes = await _pdfReportService.GeneratePassportPdfAsync(productId, cancellationToken);
        return bytes is null
            ? NotFound(new { message = $"Product passport '{productId}' was not found." })
            : File(bytes, "application/pdf", $"tracepass-passport-{productId:N}.pdf");
    }

    [HttpGet("reports/products/{productId:guid}/compliance-pdf")]
    public async Task<IActionResult> DownloadCompliancePdf(Guid productId, CancellationToken cancellationToken = default)
    {
        var bytes = await _pdfReportService.GenerateComplianceReportPdfAsync(productId, cancellationToken);
        return bytes is null
            ? NotFound(new { message = $"Product passport '{productId}' was not found." })
            : File(bytes, "application/pdf", $"tracepass-compliance-{productId:N}.pdf");
    }
}
