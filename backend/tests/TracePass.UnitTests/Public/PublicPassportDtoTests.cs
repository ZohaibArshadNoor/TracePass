using System.Text.Json;
using System.Text.Json.Serialization;
using TracePass.Application.Public;
using TracePass.Domain.Entities;

namespace TracePass.UnitTests.Public;

public class PublicPassportDtoTests
{
    private static readonly JsonSerializerOptions ApiJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public void PublicPassportDto_SerializedOutput_DoesNotLeakForbiddenInternalFields()
    {
        var dto = new PublicPassportDto
        {
            PassportCode = "TP-BF4K9X",
            StyleNumber = "GW-2025-001",
            Name = "Organic Cotton Polo Shirt",
            Category = "Knitwear",
            Brand = "GreenWear",
            Description = "Verified garment passport",
            ManufacturerName = "Karachi Knit Works",
            ManufacturerCountry = "Pakistan",
            ComplianceStatus = ComplianceStatus.Compliant,
            VerifiedOn = DateTimeOffset.UtcNow,
            PublishedAt = DateTimeOffset.UtcNow,
            Composition =
            [
                new PublicCompositionItemDto
                {
                    MaterialName = "Organic Cotton",
                    MaterialCategory = MaterialCategory.Fibre,
                    OriginCountry = "Pakistan",
                    Percentage = 100m
                }
            ],
            Claims =
            [
                new PublicClaimDto { ClaimType = ClaimType.OrganicCotton, Description = "100% Organic Cotton" }
            ],
            Certifications =
            [
                new PublicCertificateDto
                {
                    CertType = CertType.GOTS,
                    Issuer = "Control Union",
                    IssueDate = DateTimeOffset.UtcNow.AddMonths(-2),
                    ExpiryDate = DateTimeOffset.UtcNow.AddMonths(10),
                    ValidityStatus = "Valid"
                }
            ],
            SupplyChainJourney =
            [
                new PublicSupplyChainStageDto
                {
                    Stage = "FibreSourced",
                    Location = "Multan, Pakistan",
                    EventDate = DateTimeOffset.UtcNow.AddDays(-20)
                }
            ]
        };

        var json = JsonSerializer.Serialize(dto, ApiJsonOptions);

        string[] forbiddenKeys =
        [
            "\"id\":",
            "\"manufacturerOrgId\"",
            "\"supplierOrgId\"",
            "\"contactEmail\"",
            "\"contactPhone\"",
            "\"registrationNumber\"",
            "\"reviewerId\"",
            "\"comments\"",
            "\"fileId\"",
            "\"storedName\"",
            "\"sha256\"",
            "\"referenceNo\"",
            "\"userId\"",
            "\"certificateNo\""
        ];

        foreach (var forbidden in forbiddenKeys)
        {
            Assert.DoesNotContain(forbidden, json, StringComparison.OrdinalIgnoreCase);
        }
    }
}
