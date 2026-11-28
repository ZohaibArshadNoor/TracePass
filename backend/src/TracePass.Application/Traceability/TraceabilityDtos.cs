using TracePass.Domain.Entities;

namespace TracePass.Application.Traceability;

public class SupplyChainEventDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string PassportCode { get; set; } = string.Empty;
    public Guid? BatchId { get; set; }
    public string? BatchNo { get; set; }
    public SupplyChainEventType EventType { get; set; }
    public DateTimeOffset EventDate { get; set; }
    public string Location { get; set; } = string.Empty;
    public Guid OrganizationId { get; set; }
    public string OrganizationName { get; set; } = string.Empty;
    public string? ReferenceNo { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class ShipmentDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string PassportCode { get; set; } = string.Empty;
    public Guid? BatchId { get; set; }
    public string? BatchNo { get; set; }
    public Guid FromOrgId { get; set; }
    public string FromOrgName { get; set; } = string.Empty;
    public Guid ToOrgId { get; set; }
    public string ToOrgName { get; set; } = string.Empty;
    public DateTimeOffset ShippedDate { get; set; }
    public DateTimeOffset? ReceivedDate { get; set; }
    public int Quantity { get; set; }
    public ShipmentStatus Status { get; set; }
    public string? ReferenceNo { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class TimelineEntryDto
{
    public Guid SourceId { get; set; }
    public string EntryKind { get; set; } = string.Empty; // "Event" | "Shipment"
    public DateTimeOffset Timestamp { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? StageOrStatus { get; set; }
    public Guid? BatchId { get; set; }
    public string? BatchNo { get; set; }
    public Guid OrganizationId { get; set; }
    public string OrganizationName { get; set; } = string.Empty;
    public string? TargetOrganizationName { get; set; }
    public string? Location { get; set; }
    public string? ReferenceNo { get; set; }
    public string? Notes { get; set; }
    public int? Quantity { get; set; }
}

public class CreateSupplyChainEventRequest
{
    public Guid ProductId { get; set; }
    public Guid? BatchId { get; set; }
    public SupplyChainEventType EventType { get; set; }
    public DateTimeOffset EventDate { get; set; }
    public string Location { get; set; } = string.Empty;
    public Guid? OrganizationId { get; set; }
    public string? ReferenceNo { get; set; }
    public string? Notes { get; set; }
}

public class CreateShipmentRequest
{
    public Guid ProductId { get; set; }
    public Guid? BatchId { get; set; }
    public Guid? FromOrgId { get; set; }
    public Guid ToOrgId { get; set; }
    public DateTimeOffset ShippedDate { get; set; }
    public DateTimeOffset? ReceivedDate { get; set; }
    public int Quantity { get; set; }
    public string? ReferenceNo { get; set; }
}

public class ReceiveShipmentRequest
{
    public DateTimeOffset ReceivedDate { get; set; } = DateTimeOffset.UtcNow;
}

public class TimelineFilterQuery
{
    public Guid? BatchId { get; set; }
    public SupplyChainEventType? EventType { get; set; }
    public Guid? OrganizationId { get; set; }
    public DateTimeOffset? FromDate { get; set; }
    public DateTimeOffset? ToDate { get; set; }
}
