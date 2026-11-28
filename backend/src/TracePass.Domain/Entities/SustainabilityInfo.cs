namespace TracePass.Domain.Entities;

public class SustainabilityInfo
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProductId { get; set; }

    public Product? Product { get; set; }

    public decimal? RecycledContentPercent { get; set; }

    public decimal? CarbonKgPerUnit { get; set; }

    public string? RecyclabilityNotes { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
