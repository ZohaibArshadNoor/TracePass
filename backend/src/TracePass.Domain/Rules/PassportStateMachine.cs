using TracePass.Domain.Entities;
using TracePass.Domain.Exceptions;

namespace TracePass.Domain.Rules;

/// <summary>
/// Centralizes allowed lifecycle transitions for product passports.
/// </summary>
public static class PassportStateMachine
{
    private static readonly IReadOnlyDictionary<PassportStatus, PassportStatus[]> AllowedTransitions =
        new Dictionary<PassportStatus, PassportStatus[]>
        {
            [PassportStatus.Draft] = [PassportStatus.Submitted],
            [PassportStatus.Submitted] = [PassportStatus.UnderReview],
            [PassportStatus.UnderReview] =
            [
                PassportStatus.Approved,
                PassportStatus.CorrectionsRequested,
                PassportStatus.Draft
            ],
            [PassportStatus.CorrectionsRequested] = [PassportStatus.Submitted],
            [PassportStatus.Approved] = [PassportStatus.Published],
            [PassportStatus.Published] = [PassportStatus.Archived],
            [PassportStatus.Archived] = []
        };

    public static bool CanTransition(PassportStatus from, PassportStatus to) =>
        AllowedTransitions.TryGetValue(from, out var targets) && targets.Contains(to);

    public static void EnsureValidTransition(PassportStatus from, PassportStatus to)
    {
        if (!CanTransition(from, to))
        {
            throw new DomainRuleException(
                "INVALID_PASSPORT_TRANSITION",
                $"Cannot transition passport from '{from}' to '{to}'.");
        }
    }

    public static bool CanEditPassportDetails(PassportStatus status) =>
        status is PassportStatus.Draft or PassportStatus.CorrectionsRequested;

    public static void EnsureCanPublish(PassportStatus status, ComplianceStatus complianceStatus)
    {
        EnsureValidTransition(status, PassportStatus.Published);

        if (complianceStatus != ComplianceStatus.Compliant && complianceStatus != ComplianceStatus.Warning)
        {
            throw new DomainRuleException(
                "PUBLISH_REQUIRES_COMPLIANCE",
                "A passport cannot be published unless compliance checks have passed without blocking failures.");
        }
    }
}
