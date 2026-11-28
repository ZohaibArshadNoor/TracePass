namespace TracePass.Domain.Entities;

public enum SupplyChainEventType
{
    FibreSourced = 1,
    Spinning = 2,
    Weaving = 3,
    Knitting = 4,
    Dyeing = 5,
    Cutting = 6,
    Stitching = 7,
    Finishing = 8,
    QualityInspection = 9,
    Packing = 10,
    Dispatched = 11,
    Received = 12
}

public enum ShipmentStatus
{
    InTransit = 1,
    Received = 2,
    Delayed = 3,
    Cancelled = 4
}

public class SupplyChainEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProductId { get; set; }

    public Product? Product { get; set; }

    public Guid? BatchId { get; set; }

    public ProductBatch? Batch { get; set; }

    public SupplyChainEventType EventType { get; set; }

    public DateTimeOffset EventDate { get; set; }

    public string Location { get; set; } = string.Empty;

    public Guid OrganizationId { get; set; }

    public Organization? Organization { get; set; }

    public string? ReferenceNo { get; set; }

    public string? Notes { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class Shipment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ProductId { get; set; }

    public Product? Product { get; set; }

    public Guid? BatchId { get; set; }

    public ProductBatch? Batch { get; set; }

    public Guid FromOrgId { get; set; }

    public Organization? FromOrg { get; set; }

    public Guid ToOrgId { get; set; }

    public Organization? ToOrg { get; set; }

    public DateTimeOffset ShippedDate { get; set; }

    public DateTimeOffset? ReceivedDate { get; set; }

    public int Quantity { get; set; }

    public ShipmentStatus Status { get; set; } = ShipmentStatus.InTransit;

    public string? ReferenceNo { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
