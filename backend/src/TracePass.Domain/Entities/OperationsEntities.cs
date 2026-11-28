namespace TracePass.Domain.Entities;

public enum RecallStatus
{
    Open = 1,
    Closed = 2
}

public enum IncidentSeverity
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

public enum IncidentStatus
{
    Open = 1,
    Investigating = 2,
    Resolved = 3
}

public enum NotificationType
{
    CheckFailed = 1,
    ReviewRequested = 2,
    CorrectionsRequested = 3,
    CertificateExpiring = 4,
    RecallIssued = 5,
    IncidentReported = 6,
    General = 7
}

public class Recall
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProductId { get; set; }

    public Product? Product { get; set; }

    public Guid? BatchId { get; set; }

    public ProductBatch? Batch { get; set; }

    public string RecallCode { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public RecallStatus Status { get; set; } = RecallStatus.Open;

    public string InitiatedBy { get; set; } = string.Empty;

    public DateTimeOffset InitiatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? ClosedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<RecallNotice> Notices { get; set; } = new List<RecallNotice>();
}

public class RecallNotice
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid RecallId { get; set; }

    public Recall? Recall { get; set; }

    public Guid OrganizationId { get; set; }

    public Organization? Organization { get; set; }

    public DateTimeOffset SentAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? AcknowledgedAt { get; set; }
}

public class Incident
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProductId { get; set; }

    public Product? Product { get; set; }

    public string Description { get; set; } = string.Empty;

    public IncidentSeverity Severity { get; set; } = IncidentSeverity.Medium;

    public string ReportedBy { get; set; } = string.Empty;

    public string? AssignedTo { get; set; }

    public IncidentStatus Status { get; set; } = IncidentStatus.Open;

    public string? ResolutionNotes { get; set; }

    public DateTimeOffset ReportedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? ResolvedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string UserId { get; set; } = string.Empty;

    public NotificationType Type { get; set; } = NotificationType.General;

    public string Message { get; set; } = string.Empty;

    public string? LinkEntityType { get; set; }

    public string? LinkEntityId { get; set; }

    public bool IsRead { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
