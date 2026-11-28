namespace TracePass.Domain.Entities;

public enum PassportStatus
{
    Draft = 1,
    Submitted = 2,
    UnderReview = 3,
    CorrectionsRequested = 4,
    Approved = 5,
    Published = 6,
    Archived = 7
}

public enum ComplianceStatus
{
    NotEvaluated = 0,
    Compliant = 1,
    NonCompliant = 2,
    Warning = 3
}

public enum ClaimType
{
    OrganicCotton = 1,
    RecycledContent = 2,
    RestrictedSubstancesFree = 3,
    BetterCotton = 4,
    SocialCompliance = 5,
    Other = 6
}

public enum AuditSource
{
    User = 1,
    Agent = 2,
    Automation = 3,
    System = 4
}
