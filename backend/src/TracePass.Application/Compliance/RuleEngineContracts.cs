using TracePass.Domain.Entities;

namespace TracePass.Application.Compliance;

public record ProductMaterialSnapshot(
    Guid MaterialId,
    string MaterialName,
    MaterialCategory Category,
    string OriginCountry,
    Guid SupplierOrgId,
    string SupplierOrgName,
    bool SupplierIsVerified,
    decimal Percentage);

public record CertificateSnapshot(
    Guid Id,
    Guid OrganizationId,
    Guid? ProductId,
    Guid? MaterialId,
    CertType CertType,
    string CertificateNo,
    DateTimeOffset ExpiryDate,
    VerificationStatus VerificationStatus);

public record SupplyChainEventSnapshot(
    Guid Id,
    SupplyChainEventType EventType,
    DateTimeOffset EventDate,
    string Location);

public record ShipmentSnapshot(
    Guid Id,
    DateTimeOffset ShippedDate,
    DateTimeOffset? ReceivedDate,
    ShipmentStatus Status);

public record ProductComplianceSnapshot(
    Guid ProductId,
    string Name,
    string StyleNumber,
    string Category,
    string Brand,
    string? Description,
    IReadOnlyList<ProductMaterialSnapshot> Materials,
    IReadOnlyList<ClaimType> Claims,
    IReadOnlyList<CertificateSnapshot> Certificates,
    IReadOnlyList<SupplyChainEventSnapshot> Events,
    IReadOnlyList<ShipmentSnapshot> Shipments,
    DateTimeOffset EvaluatedAtUtc);

public record RuleEvaluationResult(
    CheckResult Result,
    string ReasonCode,
    string Details);

public interface IRuleEvaluator
{
    string RuleType { get; }

    RuleEvaluationResult Evaluate(
        ProductComplianceSnapshot snapshot,
        ComplianceRule rule);
}
