using TracePass.Application.Traceability;

namespace TracePass.Infrastructure.Services;

public class TimelineMergeService : ITimelineMergeService
{
    public IReadOnlyList<TimelineEntryDto> Merge(
        IEnumerable<SupplyChainEventDto> events,
        IEnumerable<ShipmentDto> shipments,
        TimelineFilterQuery? filter = null)
    {
        var entries = new List<TimelineEntryDto>();

        foreach (var ev in events)
        {
            if (filter?.BatchId.HasValue == true && ev.BatchId != filter.BatchId)
            {
                continue;
            }

            if (filter?.EventType.HasValue == true && ev.EventType != filter.EventType)
            {
                continue;
            }

            if (filter?.OrganizationId.HasValue == true && ev.OrganizationId != filter.OrganizationId)
            {
                continue;
            }

            if (filter?.FromDate.HasValue == true && ev.EventDate < filter.FromDate.Value)
            {
                continue;
            }

            if (filter?.ToDate.HasValue == true && ev.EventDate > filter.ToDate.Value)
            {
                continue;
            }

            entries.Add(new TimelineEntryDto
            {
                SourceId = ev.Id,
                EntryKind = "Event",
                Timestamp = ev.EventDate,
                Title = FormatEventTitle(ev.EventType),
                StageOrStatus = ev.EventType.ToString(),
                BatchId = ev.BatchId,
                BatchNo = ev.BatchNo,
                OrganizationId = ev.OrganizationId,
                OrganizationName = ev.OrganizationName,
                Location = ev.Location,
                ReferenceNo = ev.ReferenceNo,
                Notes = ev.Notes
            });
        }

        // EventType filter applies only to supply-chain events; exclude shipments when filtering specifically for an EventType.
        if (filter?.EventType.HasValue != true)
        {
            foreach (var shipment in shipments)
            {
                if (filter?.BatchId.HasValue == true && shipment.BatchId != filter.BatchId)
                {
                    continue;
                }

                if (filter?.OrganizationId.HasValue == true &&
                    shipment.FromOrgId != filter.OrganizationId &&
                    shipment.ToOrgId != filter.OrganizationId)
                {
                    continue;
                }

                if (filter?.FromDate.HasValue == true && shipment.ShippedDate < filter.FromDate.Value)
                {
                    continue;
                }

                if (filter?.ToDate.HasValue == true && shipment.ShippedDate > filter.ToDate.Value)
                {
                    continue;
                }

                entries.Add(new TimelineEntryDto
                {
                    SourceId = shipment.Id,
                    EntryKind = "Shipment",
                    Timestamp = shipment.ShippedDate,
                    Title = $"Shipment: {shipment.FromOrgName} -> {shipment.ToOrgName}",
                    StageOrStatus = shipment.Status.ToString(),
                    BatchId = shipment.BatchId,
                    BatchNo = shipment.BatchNo,
                    OrganizationId = shipment.FromOrgId,
                    OrganizationName = shipment.FromOrgName,
                    TargetOrganizationName = shipment.ToOrgName,
                    ReferenceNo = shipment.ReferenceNo,
                    Quantity = shipment.Quantity
                });
            }
        }

        return entries
            .OrderBy(e => e.Timestamp)
            .ThenBy(e => e.EntryKind == "Event" ? 0 : 1)
            .ThenBy(e => e.SourceId)
            .ToList();
    }

    private static string FormatEventTitle(Domain.Entities.SupplyChainEventType type) =>
        type switch
        {
            Domain.Entities.SupplyChainEventType.FibreSourced => "Fibre Sourced",
            Domain.Entities.SupplyChainEventType.QualityInspection => "Quality Inspection",
            _ => type.ToString()
        };
}
