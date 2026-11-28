using Microsoft.EntityFrameworkCore;
using TracePass.Domain.Entities;

namespace TracePass.Infrastructure.Data.Seeding;

public static class ComplianceRuleSeeder
{
    public static async Task SeedAsync(ApplicationDbContext dbContext)
    {
        if (await dbContext.ComplianceRules.AnyAsync())
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var rules = new List<ComplianceRule>
        {
            new()
            {
                Name = "Mandatory Product Fields",
                RuleType = "RequiredFields",
                ConfigJson = """{"fields":["Name","StyleNumber","Category","Brand","Description"]}""",
                Severity = RuleSeverity.Blocking,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Name = "Fibre Composition Totals 100%",
                RuleType = "CompositionTotals100",
                ConfigJson = "{}",
                Severity = RuleSeverity.Blocking,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Name = "OEKO-TEX Standard 100 Verified",
                RuleType = "RequiredCertificate",
                ConfigJson = """{"certType":"OekoTex100","scope":"Product"}""",
                Severity = RuleSeverity.Warning,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Name = "Certificate Validity & Expiry Window",
                RuleType = "CertificateValid",
                ConfigJson = """{"warnDaysBeforeExpiry":30}""",
                Severity = RuleSeverity.Blocking,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Name = "Organic Cotton Claim Requires GOTS",
                RuleType = "ClaimNeedsEvidence",
                ConfigJson = """{"claim":"OrganicCotton","certType":"GOTS"}""",
                Severity = RuleSeverity.Blocking,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Name = "Recycled Content Claim Requires GRS",
                RuleType = "ClaimNeedsEvidence",
                ConfigJson = """{"claim":"RecycledContent","certType":"GRS"}""",
                Severity = RuleSeverity.Blocking,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Name = "Restricted Substances Free Requires OEKO-TEX 100",
                RuleType = "ClaimNeedsEvidence",
                ConfigJson = """{"claim":"RestrictedSubstancesFree","certType":"OekoTex100"}""",
                Severity = RuleSeverity.Blocking,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Name = "All Linked Suppliers Verified",
                RuleType = "SupplierVerified",
                ConfigJson = "{}",
                Severity = RuleSeverity.Blocking,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Name = "Fibre & Fabric Origin Declared",
                RuleType = "OriginDeclared",
                ConfigJson = "{}",
                Severity = RuleSeverity.Blocking,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Name = "Supply-Chain Timeline Consistent",
                RuleType = "TimelineConsistent",
                ConfigJson = "{}",
                Severity = RuleSeverity.Blocking,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            }
        };

        await dbContext.ComplianceRules.AddRangeAsync(rules);
        await dbContext.SaveChangesAsync();
    }
}
