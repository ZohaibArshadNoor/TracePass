namespace TracePass.Domain.Entities;

public class ProductBatch
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProductId { get; set; }

    public Product? Product { get; set; }

    public string BatchNo { get; set; } = string.Empty;

    public string? ProductionOrderNo { get; set; }

    public DateTimeOffset ManufactureDate { get; set; }

    public string ProductionLocation { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
