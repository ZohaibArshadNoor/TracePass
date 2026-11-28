using TracePass.Domain.Entities;

namespace TracePass.Application.Public;

public class PublicCompositionItemDto
{
    public string MaterialName { get; set; } = string.Empty;
    public MaterialCategory MaterialCategory { get; set; }
    public string OriginCountry { get; set; } = string.Empty;
    public decimal Percentage { get; set; }
}

public class PublicClaimDto
{
    public ClaimType ClaimType { get; set; }
    public string Description { get; set; } = string.Empty;
}

public class PublicCertificateDto
{
    public CertType CertType { get; set; }
    public string Issuer { get; set; } = string.Empty;
    public DateTimeOffset IssueDate { get; set; }
    public DateTimeOffset ExpiryDate { get; set; }
    public string ValidityStatus { get; set; } = "Valid";
}

public class PublicSupplyChainStageDto
{
    public string Stage { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public DateTimeOffset EventDate { get; set; }
}

public class PublicSustainabilityDto
{
    public decimal? RecycledContentPercent { get; set; }
    public decimal? CarbonKgPerUnit { get; set; }
    public string? RecyclabilityNotes { get; set; }
}

public class PublicPassportDto
{
    public string PassportCode { get; set; } = string.Empty;
    public string StyleNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ManufacturerName { get; set; } = string.Empty;
    public string ManufacturerCountry { get; set; } = string.Empty;
    public ComplianceStatus ComplianceStatus { get; set; }
    public DateTimeOffset? VerifiedOn { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public bool IsRecalled { get; set; }
    public string? RecallReason { get; set; }
    public IReadOnlyList<PublicCompositionItemDto> Composition { get; set; } = [];
    public IReadOnlyList<PublicClaimDto> Claims { get; set; } = [];
    public IReadOnlyList<PublicCertificateDto> Certifications { get; set; } = [];
    public IReadOnlyList<PublicSupplyChainStageDto> SupplyChainJourney { get; set; } = [];
    public PublicSustainabilityDto? Sustainability { get; set; }
}

public interface IPublicPassportService
{
    Task<PublicPassportDto?> GetByPassportCodeAsync(
        string code,
        CancellationToken cancellationToken = default);
}
