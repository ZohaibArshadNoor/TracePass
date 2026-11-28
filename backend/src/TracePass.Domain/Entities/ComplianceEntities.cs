namespace TracePass.Domain.Entities;

public enum RuleSeverity
{
    Blocking = 1,
    Warning = 2
}

public enum CheckResult
{
    Pass = 1,
    Fail = 2,
    Warning = 3
}

public enum ReviewDecision
{
    Approved = 1,
    Rejected = 2,
    CorrectionsRequested = 3
}

public class ComplianceRule
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public string RuleType { get; set; } = string.Empty;

    public string ConfigJson { get; set; } = "{}";

    public RuleSeverity Severity { get; set; } = RuleSeverity.Blocking;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<ComplianceRequirement> Requirements { get; set; } = new List<ComplianceRequirement>();
}

public class ComplianceRequirement
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid RuleId { get; set; }

    public ComplianceRule? Rule { get; set; }

    public string ProductCategory { get; set; } = string.Empty;

    public ClaimType? ClaimType { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class ComplianceCheckRun
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProductId { get; set; }

    public Product? Product { get; set; }

    public string StartedBy { get; set; } = string.Empty;

    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;

    public ComplianceStatus OverallResult { get; set; } = ComplianceStatus.NotEvaluated;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<ComplianceCheck> Checks { get; set; } = new List<ComplianceCheck>();
}

public class ComplianceCheck
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid RunId { get; set; }

    public ComplianceCheckRun? Run { get; set; }

    public Guid ProductId { get; set; }

    public Product? Product { get; set; }

    public Guid? BatchId { get; set; }

    public Guid RuleId { get; set; }

    public ComplianceRule? Rule { get; set; }

    public string RuleName { get; set; } = string.Empty;

    public string RuleType { get; set; } = string.Empty;

    public RuleSeverity Severity { get; set; }

    public CheckResult Result { get; set; }

    public string ReasonCode { get; set; } = string.Empty;

    public string Details { get; set; } = string.Empty;

    public string? Explanation { get; set; }

    public DateTimeOffset CheckedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class ComplianceReview
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProductId { get; set; }

    public Product? Product { get; set; }

    public Guid RunId { get; set; }

    public ComplianceCheckRun? Run { get; set; }

    public string ReviewerId { get; set; } = string.Empty;

    public ReviewDecision Decision { get; set; }

    public string Comments { get; set; } = string.Empty;

    public DateTimeOffset ReviewedAt { get; set; } = DateTimeOffset.UtcNow;
}
