namespace TracePass.Application.Compliance;

public interface IComplianceService
{
    Task<IReadOnlyList<ComplianceRuleDto>> GetRulesAsync(
        CancellationToken cancellationToken = default);

    Task<ComplianceRuleDto?> UpdateRuleAsync(
        Guid ruleId,
        UpdateComplianceRuleRequest request,
        CancellationToken cancellationToken = default);

    Task<ComplianceCheckRunDto?> RunCheckAsync(
        Guid productId,
        CancellationToken cancellationToken = default);

    Task<ComplianceHistoryDto?> GetHistoryAsync(
        Guid productId,
        CancellationToken cancellationToken = default);

    Task<ComplianceReviewDto?> SubmitReviewAsync(
        SubmitComplianceReviewRequest request,
        CancellationToken cancellationToken = default);
}
