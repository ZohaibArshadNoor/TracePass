using System.Text.Json;
using TracePass.Application.Compliance;
using TracePass.Domain.Entities;

namespace TracePass.Application.Compliance.Evaluators;

internal static class RuleConfigHelper
{
    public static JsonDocument Parse(string? configJson)
    {
        if (string.IsNullOrWhiteSpace(configJson))
        {
            return JsonDocument.Parse("{}");
        }

        return JsonDocument.Parse(configJson);
    }

    public static string? GetString(JsonElement root, string propertyName)
    {
        return root.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;
    }

    public static int GetInt(JsonElement root, string propertyName, int fallback)
    {
        return root.TryGetProperty(propertyName, out var prop) && prop.TryGetInt32(out var value)
            ? value
            : fallback;
    }
}

public class RequiredFieldsEvaluator : IRuleEvaluator
{
    public string RuleType => "RequiredFields";

    public RuleEvaluationResult Evaluate(ProductComplianceSnapshot snapshot, ComplianceRule rule)
    {
        using var doc = RuleConfigHelper.Parse(rule.ConfigJson);
        var fields = new List<string>();
        if (doc.RootElement.TryGetProperty("fields", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in arr.EnumerateArray())
            {
                var name = item.GetString();
                if (!string.IsNullOrWhiteSpace(name))
                {
                    fields.Add(name);
                }
            }
        }

        if (fields.Count == 0)
        {
            fields.AddRange(["Name", "Brand", "Description"]);
        }

        var missing = new List<string>();
        foreach (var field in fields)
        {
            var value = field.ToLowerInvariant() switch
            {
                "name" => snapshot.Name,
                "stylenumber" => snapshot.StyleNumber,
                "category" => snapshot.Category,
                "brand" => snapshot.Brand,
                "description" => snapshot.Description,
                _ => null
            };

            if (string.IsNullOrWhiteSpace(value))
            {
                missing.Add(field);
            }
        }

        return missing.Count == 0
            ? new RuleEvaluationResult(CheckResult.Pass, "REQUIRED_FIELDS_PRESENT", "All mandatory product fields are populated.")
            : new RuleEvaluationResult(CheckResult.Fail, "MISSING_REQUIRED_FIELDS", $"Missing required fields: {string.Join(", ", missing)}.");
    }
}

public class CompositionTotals100Evaluator : IRuleEvaluator
{
    public string RuleType => "CompositionTotals100";

    public RuleEvaluationResult Evaluate(ProductComplianceSnapshot snapshot, ComplianceRule rule)
    {
        var fibres = snapshot.Materials.Where(m => m.Category == MaterialCategory.Fibre).ToList();
        if (fibres.Count == 0)
        {
            return new RuleEvaluationResult(CheckResult.Fail, "NO_FIBRE_MATERIALS", "Product has no declared fibre materials.");
        }

        var sum = fibres.Sum(f => f.Percentage);
        return sum == 100m
            ? new RuleEvaluationResult(CheckResult.Pass, "COMPOSITION_SUM_100", "Fibre composition sums to 100%.")
            : new RuleEvaluationResult(CheckResult.Fail, "COMPOSITION_SUM_INVALID", $"Fibre composition sums to {sum}% instead of 100%.");
    }
}

public class RequiredCertificateEvaluator : IRuleEvaluator
{
    public string RuleType => "RequiredCertificate";

    public RuleEvaluationResult Evaluate(ProductComplianceSnapshot snapshot, ComplianceRule rule)
    {
        using var doc = RuleConfigHelper.Parse(rule.ConfigJson);
        var certTypeStr = RuleConfigHelper.GetString(doc.RootElement, "certType");
        if (!Enum.TryParse<CertType>(certTypeStr, true, out var certType))
        {
            return new RuleEvaluationResult(CheckResult.Fail, "INVALID_RULE_CONFIG", "RequiredCertificate rule missing valid certType.");
        }

        var matCategoryStr = RuleConfigHelper.GetString(doc.RootElement, "materialCategory");
        MaterialCategory? targetCategory = Enum.TryParse<MaterialCategory>(matCategoryStr, true, out var parsedMatCat)
            ? parsedMatCat
            : null;

        if (targetCategory.HasValue && snapshot.Materials.All(m => m.Category != targetCategory.Value))
        {
            return new RuleEvaluationResult(CheckResult.Pass, "NOT_APPLICABLE", $"No materials in category {targetCategory.Value}.");
        }

        var hasValidVerified = snapshot.Certificates.Any(c =>
            c.CertType == certType &&
            c.VerificationStatus == VerificationStatus.Verified &&
            c.ExpiryDate > snapshot.EvaluatedAtUtc);

        return hasValidVerified
            ? new RuleEvaluationResult(CheckResult.Pass, "REQUIRED_CERTIFICATE_PRESENT", $"Verified, unexpired {certType} certificate is linked.")
            : new RuleEvaluationResult(CheckResult.Fail, "MISSING_REQUIRED_CERTIFICATE", $"A verified, non-expired {certType} certificate is required.");
    }
}

public class CertificateValidEvaluator : IRuleEvaluator
{
    public string RuleType => "CertificateValid";

    public RuleEvaluationResult Evaluate(ProductComplianceSnapshot snapshot, ComplianceRule rule)
    {
        if (snapshot.Certificates.Count == 0)
        {
            return new RuleEvaluationResult(CheckResult.Pass, "NO_CERTIFICATES_TO_CHECK", "No linked certificates found to check expiry.");
        }

        using var doc = RuleConfigHelper.Parse(rule.ConfigJson);
        var warnDays = RuleConfigHelper.GetInt(doc.RootElement, "warnDaysBeforeExpiry", 30);

        var expired = snapshot.Certificates.Where(c => c.ExpiryDate <= snapshot.EvaluatedAtUtc).ToList();
        if (expired.Count > 0)
        {
            return new RuleEvaluationResult(
                CheckResult.Fail,
                "CERTIFICATE_EXPIRED",
                $"Expired certificate(s): {string.Join(", ", expired.Select(e => e.CertificateNo))}.");
        }

        var expiringSoon = snapshot.Certificates
            .Where(c => c.ExpiryDate <= snapshot.EvaluatedAtUtc.AddDays(warnDays))
            .ToList();

        if (expiringSoon.Count > 0)
        {
            return new RuleEvaluationResult(
                CheckResult.Warning,
                "CERTIFICATE_EXPIRING_SOON",
                $"Certificate(s) expiring within {warnDays} days: {string.Join(", ", expiringSoon.Select(e => e.CertificateNo))}.");
        }

        return new RuleEvaluationResult(CheckResult.Pass, "CERTIFICATES_VALID", "All linked certificates are within validity dates.");
    }
}

public class ClaimNeedsEvidenceEvaluator : IRuleEvaluator
{
    public string RuleType => "ClaimNeedsEvidence";

    public RuleEvaluationResult Evaluate(ProductComplianceSnapshot snapshot, ComplianceRule rule)
    {
        using var doc = RuleConfigHelper.Parse(rule.ConfigJson);
        var claimStr = RuleConfigHelper.GetString(doc.RootElement, "claim");
        var certTypeStr = RuleConfigHelper.GetString(doc.RootElement, "certType");

        if (!Enum.TryParse<ClaimType>(claimStr, true, out var claimType) ||
            !Enum.TryParse<CertType>(certTypeStr, true, out var certType))
        {
            return new RuleEvaluationResult(CheckResult.Fail, "INVALID_RULE_CONFIG", "ClaimNeedsEvidence rule requires valid claim and certType.");
        }

        if (!snapshot.Claims.Contains(claimType))
        {
            return new RuleEvaluationResult(CheckResult.Pass, "CLAIM_NOT_DECLARED", $"Product does not declare claim {claimType}.");
        }

        var hasVerifiedCert = snapshot.Certificates.Any(c =>
            c.CertType == certType &&
            c.VerificationStatus == VerificationStatus.Verified &&
            c.ExpiryDate > snapshot.EvaluatedAtUtc);

        return hasVerifiedCert
            ? new RuleEvaluationResult(CheckResult.Pass, "CLAIM_EVIDENCE_VERIFIED", $"Claim {claimType} is backed by verified {certType} evidence.")
            : new RuleEvaluationResult(CheckResult.Fail, "CLAIM_MISSING_EVIDENCE", $"Claim {claimType} requires a verified, non-expired {certType} certificate.");
    }
}

public class SupplierVerifiedEvaluator : IRuleEvaluator
{
    public string RuleType => "SupplierVerified";

    public RuleEvaluationResult Evaluate(ProductComplianceSnapshot snapshot, ComplianceRule rule)
    {
        if (snapshot.Materials.Count == 0)
        {
            return new RuleEvaluationResult(CheckResult.Fail, "NO_SUPPLIERS_LINKED", "No supplier materials are linked to this product.");
        }

        var unverified = snapshot.Materials
            .Where(m => !m.SupplierIsVerified)
            .Select(m => m.SupplierOrgName)
            .Distinct()
            .ToList();

        return unverified.Count == 0
            ? new RuleEvaluationResult(CheckResult.Pass, "ALL_SUPPLIERS_VERIFIED", "All linked suppliers are verified organizations.")
            : new RuleEvaluationResult(CheckResult.Fail, "UNVERIFIED_SUPPLIERS", $"Unverified supplier(s): {string.Join(", ", unverified)}.");
    }
}

public class OriginDeclaredEvaluator : IRuleEvaluator
{
    public string RuleType => "OriginDeclared";

    public RuleEvaluationResult Evaluate(ProductComplianceSnapshot snapshot, ComplianceRule rule)
    {
        var requiredMaterials = snapshot.Materials
            .Where(m => m.Category is MaterialCategory.Fibre or MaterialCategory.Fabric)
            .ToList();

        if (requiredMaterials.Count == 0)
        {
            return new RuleEvaluationResult(CheckResult.Fail, "NO_FIBRE_OR_FABRIC", "No fibre or fabric materials declared.");
        }

        var missingOrigin = requiredMaterials
            .Where(m => string.IsNullOrWhiteSpace(m.OriginCountry))
            .Select(m => m.MaterialName)
            .ToList();

        return missingOrigin.Count == 0
            ? new RuleEvaluationResult(CheckResult.Pass, "ORIGINS_DECLARED", "Origin country is declared for all fibre and fabric materials.")
            : new RuleEvaluationResult(CheckResult.Fail, "ORIGIN_MISSING", $"Missing origin country for: {string.Join(", ", missingOrigin)}.");
    }
}

public class TimelineConsistentEvaluator : IRuleEvaluator
{
    public string RuleType => "TimelineConsistent";

    public RuleEvaluationResult Evaluate(ProductComplianceSnapshot snapshot, ComplianceRule rule)
    {
        foreach (var shipment in snapshot.Shipments)
        {
            if (shipment.ReceivedDate.HasValue && shipment.ReceivedDate.Value < shipment.ShippedDate)
            {
                return new RuleEvaluationResult(
                    CheckResult.Fail,
                    "SHIPMENT_RECEIVED_BEFORE_SHIPPED",
                    $"Shipment {shipment.Id} has ReceivedDate earlier than ShippedDate.");
            }
        }

        if (snapshot.Events.Count == 0 && snapshot.Shipments.Count == 0)
        {
            return new RuleEvaluationResult(
                CheckResult.Warning,
                "TIMELINE_EMPTY",
                "No supply-chain traceability events or shipments have been recorded yet.");
        }

        var orderedEvents = snapshot.Events.OrderBy(e => e.EventDate).ToList();
        var fibreDate = orderedEvents.FirstOrDefault(e => e.EventType == SupplyChainEventType.FibreSourced)?.EventDate;
        var dispatchDate = orderedEvents.FirstOrDefault(e => e.EventType == SupplyChainEventType.Dispatched)?.EventDate;
        if (fibreDate.HasValue && dispatchDate.HasValue && dispatchDate.Value < fibreDate.Value)
        {
            return new RuleEvaluationResult(
                CheckResult.Fail,
                "DISPATCH_BEFORE_FIBRE_SOURCING",
                "Dispatch event occurs earlier than FibreSourced event.");
        }

        return new RuleEvaluationResult(CheckResult.Pass, "TIMELINE_CONSISTENT", "Supply-chain events and shipments are chronologically consistent.");
    }
}
