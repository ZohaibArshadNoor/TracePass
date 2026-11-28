namespace TracePass.Domain.Entities;

public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string PassportCode { get; set; } = string.Empty;

    public string StyleNumber { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Brand { get; set; } = string.Empty;

    public Guid ManufacturerOrgId { get; set; }

    public Organization? ManufacturerOrg { get; set; }

    public string? Description { get; set; }

    public PassportStatus PassportStatus { get; set; } = PassportStatus.Draft;

    public ComplianceStatus ComplianceStatus { get; set; } = ComplianceStatus.NotEvaluated;

    public DateTimeOffset? PublishedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<ProductBatch> Batches { get; set; } = new List<ProductBatch>();

    public ICollection<ProductMaterial> Materials { get; set; } = new List<ProductMaterial>();

    public ICollection<ProductClaim> Claims { get; set; } = new List<ProductClaim>();

    public SustainabilityInfo? SustainabilityInfo { get; set; }

    public QrCode? QrCode { get; set; }
}
