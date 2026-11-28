using TracePass.Domain.Entities;

namespace TracePass.Application.Passports;

public class ProductSummaryDto
{
    public Guid Id { get; set; }
    public string PassportCode { get; set; } = string.Empty;
    public string StyleNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public Guid ManufacturerOrgId { get; set; }
    public string ManufacturerOrgName { get; set; } = string.Empty;
    public PassportStatus PassportStatus { get; set; }
    public ComplianceStatus ComplianceStatus { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public class ProductDetailDto : ProductSummaryDto
{
    public string? Description { get; set; }
    public IReadOnlyList<ProductBatchDto> Batches { get; set; } = [];
    public IReadOnlyList<ProductMaterialDto> Materials { get; set; } = [];
    public IReadOnlyList<ProductClaimDto> Claims { get; set; } = [];
    public SustainabilityInfoDto? SustainabilityInfo { get; set; }
    public QrCodeDto? QrCode { get; set; }
}

public class ProductBatchDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string BatchNo { get; set; } = string.Empty;
    public string? ProductionOrderNo { get; set; }
    public DateTimeOffset ManufactureDate { get; set; }
    public string ProductionLocation { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class ProductMaterialDto
{
    public Guid Id { get; set; }
    public Guid MaterialId { get; set; }
    public string MaterialName { get; set; } = string.Empty;
    public MaterialCategory MaterialCategory { get; set; }
    public string OriginCountry { get; set; } = string.Empty;
    public Guid SupplierOrgId { get; set; }
    public string SupplierOrgName { get; set; } = string.Empty;
    public decimal Percentage { get; set; }
    public string? Notes { get; set; }
}

public class ProductClaimDto
{
    public Guid Id { get; set; }
    public ClaimType ClaimType { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}

public class SustainabilityInfoDto
{
    public Guid Id { get; set; }
    public decimal? RecycledContentPercent { get; set; }
    public decimal? CarbonKgPerUnit { get; set; }
    public string? RecyclabilityNotes { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public class QrCodeDto
{
    public Guid Id { get; set; }
    public string CodeValue { get; set; } = string.Empty;
    public DateTimeOffset GeneratedAt { get; set; }
}

public class CreateProductRequest
{
    public string StyleNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? ManufacturerOrgId { get; set; }
}

public class UpdateProductRequest
{
    public string StyleNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class ProductMaterialItemRequest
{
    public Guid MaterialId { get; set; }
    public Guid SupplierOrgId { get; set; }
    public decimal Percentage { get; set; }
    public string? Notes { get; set; }
}

public class UpdateCompositionRequest
{
    public List<ProductMaterialItemRequest> Items { get; set; } = [];
}

public class ProductClaimItemRequest
{
    public ClaimType ClaimType { get; set; }
    public string Description { get; set; } = string.Empty;
}

public class UpdateClaimsRequest
{
    public List<ProductClaimItemRequest> Claims { get; set; } = [];
}

public class UpdateSustainabilityRequest
{
    public decimal? RecycledContentPercent { get; set; }
    public decimal? CarbonKgPerUnit { get; set; }
    public string? RecyclabilityNotes { get; set; }
}

public class CreateBatchRequest
{
    public string BatchNo { get; set; } = string.Empty;
    public string? ProductionOrderNo { get; set; }
    public DateTimeOffset ManufactureDate { get; set; }
    public string ProductionLocation { get; set; } = string.Empty;
    public int Quantity { get; set; }
}

public class UpdateBatchRequest
{
    public string BatchNo { get; set; } = string.Empty;
    public string? ProductionOrderNo { get; set; }
    public DateTimeOffset ManufactureDate { get; set; }
    public string ProductionLocation { get; set; } = string.Empty;
    public int Quantity { get; set; }
}
