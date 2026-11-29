using TracePass.Application.Compliance;
using TracePass.Application.Compliance.Evaluators;
using TracePass.Domain.Entities;

namespace TracePass.UnitTests.Compliance;

public class RuleEvaluatorsTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

    private static ProductComplianceSnapshot CreateValidSnapshot() => new(
        ProductId: Guid.NewGuid(),
        Name: "Organic Cotton Polo Shirt",
        StyleNumber: "GW-2025-001",
        Category: "Knitwear",
        Brand: "GreenWear",
        Description: "Premium organic cotton polo shirt.",
        Materials:
        [
            new ProductMaterialSnapshot(Guid.NewGuid(), "Organic Cotton", MaterialCategory.Fibre, "Pakistan", Guid.NewGuid(), "Indus Spinning", true, 100m)
        ],
        Claims: [ClaimType.OrganicCotton],
        Certificates:
        [
            new CertificateSnapshot(Guid.NewGuid(), Guid.NewGuid(), null, null, CertType.GOTS, "GOTS-123456", Now.AddDays(120), VerificationStatus.Verified)
        ],
        Events:
        [
            new SupplyChainEventSnapshot(Guid.NewGuid(), SupplyChainEventType.FibreSourced, Now.AddDays(-10), "Multan"),
            new SupplyChainEventSnapshot(Guid.NewGuid(), SupplyChainEventType.Dispatched, Now.AddDays(-1), "Karachi")
        ],
        Shipments:
        [
            new ShipmentSnapshot(Guid.NewGuid(), Now.AddDays(-5), Now.AddDays(-3), ShipmentStatus.Received)
        ],
        EvaluatedAtUtc: Now);

    [Fact]
    public void RequiredFieldsEvaluator_PassesAndFails()
    {
        var evaluator = new RequiredFieldsEvaluator();
        var rule = new ComplianceRule { Name = "Mandatory Fields", RuleType = "RequiredFields", ConfigJson = """{"fields":["Name","Brand","Description"]}""" };

        Assert.Equal(CheckResult.Pass, evaluator.Evaluate(CreateValidSnapshot(), rule).Result);

        var missing = CreateValidSnapshot() with { Description = "" };
        Assert.Equal(CheckResult.Fail, evaluator.Evaluate(missing, rule).Result);
    }

    [Fact]
    public void CompositionTotals100Evaluator_PassesAndFails()
    {
        var evaluator = new CompositionTotals100Evaluator();
        var rule = new ComplianceRule { RuleType = "CompositionTotals100" };

        Assert.Equal(CheckResult.Pass, evaluator.Evaluate(CreateValidSnapshot(), rule).Result);

        var badSum = CreateValidSnapshot() with
        {
            Materials = [new ProductMaterialSnapshot(Guid.NewGuid(), "Cotton", MaterialCategory.Fibre, "Pakistan", Guid.NewGuid(), "Indus", true, 80m)]
        };
        Assert.Equal(CheckResult.Fail, evaluator.Evaluate(badSum, rule).Result);
    }

    [Fact]
    public void RequiredCertificateEvaluator_ChecksVerifiedUnexpired()
    {
        var evaluator = new RequiredCertificateEvaluator();
        var rule = new ComplianceRule { RuleType = "RequiredCertificate", ConfigJson = """{"certType":"GOTS","materialCategory":"Fibre"}""" };

        Assert.Equal(CheckResult.Pass, evaluator.Evaluate(CreateValidSnapshot(), rule).Result);

        var unverified = CreateValidSnapshot() with
        {
            Certificates = [new CertificateSnapshot(Guid.NewGuid(), Guid.NewGuid(), null, null, CertType.GOTS, "GOTS-1", Now.AddDays(30), VerificationStatus.Pending)]
        };
        Assert.Equal(CheckResult.Fail, evaluator.Evaluate(unverified, rule).Result);
    }

    [Fact]
    public void CertificateValidEvaluator_ReturnsWarningAndFailAppropriately()
    {
        var evaluator = new CertificateValidEvaluator();
        var rule = new ComplianceRule { RuleType = "CertificateValid", ConfigJson = """{"warnDaysBeforeExpiry":30}""" };

        Assert.Equal(CheckResult.Pass, evaluator.Evaluate(CreateValidSnapshot(), rule).Result);

        var expiringSoon = CreateValidSnapshot() with
        {
            Certificates = [new CertificateSnapshot(Guid.NewGuid(), Guid.NewGuid(), null, null, CertType.GOTS, "GOTS-SOON", Now.AddDays(15), VerificationStatus.Verified)]
        };
        Assert.Equal(CheckResult.Warning, evaluator.Evaluate(expiringSoon, rule).Result);

        var expired = CreateValidSnapshot() with
        {
            Certificates = [new CertificateSnapshot(Guid.NewGuid(), Guid.NewGuid(), null, null, CertType.GOTS, "GOTS-OLD", Now.AddDays(-2), VerificationStatus.Verified)]
        };
        Assert.Equal(CheckResult.Fail, evaluator.Evaluate(expired, rule).Result);
    }

    [Fact]
    public void ClaimNeedsEvidenceEvaluator_FailsWhenClaimLacksCert()
    {
        var evaluator = new ClaimNeedsEvidenceEvaluator();
        var rule = new ComplianceRule { RuleType = "ClaimNeedsEvidence", ConfigJson = """{"claim":"OrganicCotton","certType":"GOTS"}""" };

        Assert.Equal(CheckResult.Pass, evaluator.Evaluate(CreateValidSnapshot(), rule).Result);

        var noCert = CreateValidSnapshot() with { Certificates = [] };
        Assert.Equal(CheckResult.Fail, evaluator.Evaluate(noCert, rule).Result);
    }

    [Fact]
    public void SupplierVerifiedEvaluator_FailsForUnverifiedSupplier()
    {
        var evaluator = new SupplierVerifiedEvaluator();
        var rule = new ComplianceRule { RuleType = "SupplierVerified" };

        Assert.Equal(CheckResult.Pass, evaluator.Evaluate(CreateValidSnapshot(), rule).Result);

        var unverified = CreateValidSnapshot() with
        {
            Materials = [new ProductMaterialSnapshot(Guid.NewGuid(), "Cotton", MaterialCategory.Fibre, "Pakistan", Guid.NewGuid(), "Unverified Mill", false, 100m)]
        };
        Assert.Equal(CheckResult.Fail, evaluator.Evaluate(unverified, rule).Result);
    }

    [Fact]
    public void OriginDeclaredEvaluator_FailsWhenOriginBlank()
    {
        var evaluator = new OriginDeclaredEvaluator();
        var rule = new ComplianceRule { RuleType = "OriginDeclared" };

        Assert.Equal(CheckResult.Pass, evaluator.Evaluate(CreateValidSnapshot(), rule).Result);

        var blankOrigin = CreateValidSnapshot() with
        {
            Materials = [new ProductMaterialSnapshot(Guid.NewGuid(), "Cotton", MaterialCategory.Fibre, "", Guid.NewGuid(), "Indus", true, 100m)]
        };
        Assert.Equal(CheckResult.Fail, evaluator.Evaluate(blankOrigin, rule).Result);
    }

    [Fact]
    public void TimelineConsistentEvaluator_FailsOnInvalidDatesOrOrder()
    {
        var evaluator = new TimelineConsistentEvaluator();
        var rule = new ComplianceRule { RuleType = "TimelineConsistent" };

        Assert.Equal(CheckResult.Pass, evaluator.Evaluate(CreateValidSnapshot(), rule).Result);

        var badShipment = CreateValidSnapshot() with
        {
            Shipments = [new ShipmentSnapshot(Guid.NewGuid(), Now, Now.AddDays(-1), ShipmentStatus.Received)]
        };
        Assert.Equal(CheckResult.Fail, evaluator.Evaluate(badShipment, rule).Result);
    }

    [Fact]
    public void Evaluators_SupportSeededRuleConfigSchemas()
    {
        var snapshot = CreateValidSnapshot();

        var reqFields = new RequiredFieldsEvaluator();
        Assert.Equal(CheckResult.Pass, reqFields.Evaluate(snapshot, new ComplianceRule
        {
            RuleType = "RequiredFields",
            ConfigJson = """{"requiredFields":["styleNumber","name","category","brand","description"]}"""
        }).Result);

        var reqCert = new RequiredCertificateEvaluator();
        Assert.Equal(CheckResult.Pass, reqCert.Evaluate(snapshot, new ComplianceRule
        {
            RuleType = "RequiredCertificate",
            ConfigJson = """{"certTypes":["GOTS"],"requiredForClaim":"OrganicCotton"}"""
        }).Result);

        var claimEvidence = new ClaimNeedsEvidenceEvaluator();
        Assert.Equal(CheckResult.Pass, claimEvidence.Evaluate(snapshot, new ComplianceRule
        {
            RuleType = "ClaimNeedsEvidence",
            ConfigJson = """{"requireVerifiedEvidence":true}"""
        }).Result);
    }
}
