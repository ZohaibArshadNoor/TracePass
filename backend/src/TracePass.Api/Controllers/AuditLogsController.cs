using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TracePass.Application.AuditLogs;
using TracePass.Application.Common.Paging;
using TracePass.Domain.Entities;

namespace TracePass.Api.Controllers;

[ApiController]
[Route("api/audit-logs")]
[Authorize(Policy = "AuditorOrAdmin")]
public class AuditLogsController : ControllerBase
{
    private readonly IAuditLogQueryService _auditLogQueryService;

    public AuditLogsController(IAuditLogQueryService auditLogQueryService)
    {
        _auditLogQueryService = auditLogQueryService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] PagedRequest request,
        [FromQuery] AuditSource? source = null,
        [FromQuery] string? entityType = null,
        [FromQuery] string? userId = null,
        [FromQuery] DateTimeOffset? fromDate = null,
        [FromQuery] DateTimeOffset? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _auditLogQueryService.GetPagedAsync(
            request, source, entityType, userId, fromDate, toDate, cancellationToken);
        return Ok(result);
    }
}
