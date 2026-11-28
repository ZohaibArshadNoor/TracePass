namespace TracePass.Domain.Entities;

public class ProductMaterial
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProductId { get; set; }

    public Product? Product { get; set; }

    public Guid MaterialId { get; set; }

    public Material? Material { get; set; }

    public Guid SupplierOrgId { get; set; }

    public Organization? SupplierOrg { get; set; }

    public decimal Percentage { get; set; }

    public string? Notes { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
