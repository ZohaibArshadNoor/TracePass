using TracePass.Domain.Entities;

namespace TracePass.Application.Compliance;

public class ComplianceRuleDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string RuleType { get; set; } = string.Empty;
    public string ConfigJson { get; set; } = "{}";
    public RuleSeverity Severity { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public class UpdateComplianceRuleRequest
{
    public string Name { get; set; } = string.Empty;
    public string ConfigJson { get; set; } = "{}";
    public RuleSeverity Severity { get; set; }
    public bool IsActive { get; set; }
}

public class ComplianceCheckDto
{
    public Guid Id { get; set; }
    public Guid RuleId { get; set; }
    public string RuleName { get; set; } = string.Empty;
    public string RuleType { get; set; } = string.Empty;
    public RuleSeverity Severity { get; set; }
    public CheckResult Result { get; set; }
    public string ReasonCode { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public string? Explanation { get; set; }
    public DateTimeOffset CheckedAt { get; set; }
}

public class ComplianceCheckRunDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string StartedBy { get; set; } = string.Empty;
    public DateTimeOffset StartedAt { get; set; }
    public ComplianceStatus OverallResult { get; set; }
    public IReadOnlyList<ComplianceCheckDto> Checks { get; set; } = [];
}

public class ComplianceReviewDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public Guid RunId { get; set; }
    public string ReviewerId { get; set; } = string.Empty;
    public ReviewDecision Decision { get; set; }
    public string Comments { get; set; } = string.Empty;
    public DateTimeOffset ReviewedAt { get; set; }
}

public class ComplianceHistoryDto
{
    public Guid ProductId { get; set; }
    public PassportStatus PassportStatus { get; set; }
    public ComplianceStatus ComplianceStatus { get; set; }
    public IReadOnlyList<ComplianceCheckRunDto> Runs { get; set; } = [];
    public IReadOnlyList<ComplianceReviewDto> Reviews { get; set; } = [];
}

public class SubmitComplianceReviewRequest
{
    public Guid ProductId { get; set; }
    public Guid? RunId { get; set; }
    public ReviewDecision Decision { get; set; }
    public string Comments { get; set; } = string.Empty;
}
