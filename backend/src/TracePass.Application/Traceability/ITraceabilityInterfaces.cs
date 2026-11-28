using TracePass.Application.Common.Paging;
using TracePass.Domain.Entities;

namespace TracePass.Application.Traceability;

public interface ITimelineMergeService
{
    IReadOnlyList<TimelineEntryDto> Merge(
        IEnumerable<SupplyChainEventDto> events,
        IEnumerable<ShipmentDto> shipments,
        TimelineFilterQuery? filter = null);
}

public interface ITraceabilityService
{
    Task<PagedResult<SupplyChainEventDto>> GetEventsAsync(
        PagedRequest request,
        Guid? productId = null,
        Guid? batchId = null,
        SupplyChainEventType? eventType = null,
        Guid? organizationId = null,
        DateTimeOffset? fromDate = null,
        DateTimeOffset? toDate = null,
        CancellationToken cancellationToken = default);

    Task<SupplyChainEventDto> CreateEventAsync(
        CreateSupplyChainEventRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResult<ShipmentDto>> GetShipmentsAsync(
        PagedRequest request,
        Guid? productId = null,
        Guid? batchId = null,
        ShipmentStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<ShipmentDto> CreateShipmentAsync(
        CreateShipmentRequest request,
        CancellationToken cancellationToken = default);

    Task<ShipmentDto?> ReceiveShipmentAsync(
        Guid shipmentId,
        ReceiveShipmentRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TimelineEntryDto>?> GetProductTimelineAsync(
        Guid productId,
        TimelineFilterQuery? filter = null,
        CancellationToken cancellationToken = default);
}
