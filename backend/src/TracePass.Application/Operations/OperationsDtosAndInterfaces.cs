using TracePass.Application.Common.Paging;
using TracePass.Domain.Entities;

namespace TracePass.Application.Operations;

public class NotificationDto
{
    public Guid Id { get; set; }
    public NotificationType Type { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? LinkEntityType { get; set; }
    public string? LinkEntityId { get; set; }
    public bool IsRead { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class RecallNoticeDto
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public string OrganizationName { get; set; } = string.Empty;
    public string OrganizationType { get; set; } = string.Empty;
    public DateTimeOffset SentAt { get; set; }
    public DateTimeOffset? AcknowledgedAt { get; set; }
}

public class RecallDto
{
    public Guid Id { get; set; }
    public string RecallCode { get; set; } = string.Empty;
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string PassportCode { get; set; } = string.Empty;
    public Guid? BatchId { get; set; }
    public string? BatchNo { get; set; }
    public int AffectedQuantity { get; set; }
    public string Reason { get; set; } = string.Empty;
    public RecallStatus Status { get; set; }
    public string InitiatedBy { get; set; } = string.Empty;
    public DateTimeOffset InitiatedAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public IReadOnlyList<RecallNoticeDto> Notices { get; set; } = [];
}

public class CreateRecallRequest
{
    public Guid ProductId { get; set; }
    public Guid? BatchId { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public class IncidentDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string PassportCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public IncidentSeverity Severity { get; set; }
    public string ReportedBy { get; set; } = string.Empty;
    public string? AssignedTo { get; set; }
    public IncidentStatus Status { get; set; }
    public string? ResolutionNotes { get; set; }
    public DateTimeOffset ReportedAt { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
}

public class CreateIncidentRequest
{
    public Guid ProductId { get; set; }
    public string Description { get; set; } = string.Empty;
    public IncidentSeverity Severity { get; set; } = IncidentSeverity.Medium;
}

public class AssignIncidentRequest
{
    public string AssignedTo { get; set; } = string.Empty;
}

public class ResolveIncidentRequest
{
    public string ResolutionNotes { get; set; } = string.Empty;
}

public class ComplianceBreakdownDto
{
    public int Compliant { get; set; }
    public int Warning { get; set; }
    public int NonCompliant { get; set; }
    public int NotEvaluated { get; set; }
}

public class MonthlyApprovalPointDto
{
    public string Month { get; set; } = string.Empty;
    public int Approvals { get; set; }
}

public class DashboardSummaryDto
{
    public int TotalPassports { get; set; }
    public int PublishedPassports { get; set; }
    public decimal CompliantPercentage { get; set; }
    public int ExpiringCertificates { get; set; }
    public int ExpiredCertificates { get; set; }
    public double AverageTimeToApprovalDays { get; set; }
    public int OpenRecalls { get; set; }
    public int OpenIncidents { get; set; }
    public int PendingReviews { get; set; }
    public int CorrectionsRequested { get; set; }
    public ComplianceBreakdownDto ComplianceBreakdown { get; set; } = new();
    public IReadOnlyList<MonthlyApprovalPointDto> MonthlyApprovals { get; set; } = [];
}

public interface IEmailSender
{
    Task SendAsync(
        string toEmail,
        string subject,
        string body,
        CancellationToken cancellationToken = default);
}

public interface INotificationService
{
    Task<PagedResult<NotificationDto>> GetMyNotificationsAsync(
        PagedRequest request,
        bool? unreadOnly = null,
        CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(CancellationToken cancellationToken = default);

    Task<bool> MarkAsReadAsync(Guid id, CancellationToken cancellationToken = default);

    Task MarkAllAsReadAsync(CancellationToken cancellationToken = default);

    Task CreateForOrganizationAsync(
        Guid organizationId,
        NotificationType type,
        string message,
        string? linkEntityType = null,
        string? linkEntityId = null,
        CancellationToken cancellationToken = default);

    Task CreateForRolesAsync(
        IEnumerable<string> roles,
        NotificationType type,
        string message,
        string? linkEntityType = null,
        string? linkEntityId = null,
        CancellationToken cancellationToken = default);
}

public interface IRecallService
{
    Task<PagedResult<RecallDto>> GetPagedAsync(
        PagedRequest request,
        RecallStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<RecallDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<RecallDto> CreateAsync(CreateRecallRequest request, CancellationToken cancellationToken = default);

    Task<RecallDto?> AcknowledgeAsync(Guid recallId, CancellationToken cancellationToken = default);

    Task<RecallDto?> CloseAsync(Guid recallId, CancellationToken cancellationToken = default);
}

public interface IIncidentService
{
    Task<PagedResult<IncidentDto>> GetPagedAsync(
        PagedRequest request,
        IncidentStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<IncidentDto> CreateAsync(CreateIncidentRequest request, CancellationToken cancellationToken = default);

    Task<IncidentDto?> AssignAsync(Guid id, AssignIncidentRequest request, CancellationToken cancellationToken = default);

    Task<IncidentDto?> ResolveAsync(Guid id, ResolveIncidentRequest request, CancellationToken cancellationToken = default);
}

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
}

public interface IPdfReportService
{
    Task<byte[]?> GeneratePassportPdfAsync(Guid productId, CancellationToken cancellationToken = default);

    Task<byte[]?> GenerateComplianceReportPdfAsync(Guid productId, CancellationToken cancellationToken = default);
}
