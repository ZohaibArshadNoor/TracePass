using TracePass.Application.Traceability;
using TracePass.Domain.Entities;
using TracePass.Infrastructure.Services;

namespace TracePass.UnitTests.Traceability;

public class TimelineMergeServiceTests
{
    private readonly TimelineMergeService _service = new();

    [Fact]
    public void Merge_SortsEventsAndShipmentsChronologically()
    {
        var orgA = Guid.NewGuid();
        var orgB = Guid.NewGuid();
        var t1 = new DateTimeOffset(2026, 1, 10, 8, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 1, 12, 10, 0, 0, TimeSpan.Zero);
        var t3 = new DateTimeOffset(2026, 1, 15, 14, 0, 0, TimeSpan.Zero);

        var events = new[]
        {
            new SupplyChainEventDto
            {
                Id = Guid.NewGuid(),
                EventType = SupplyChainEventType.Stitching,
                EventDate = t3,
                OrganizationId = orgB,
                OrganizationName = "Karachi Knit Works",
                Location = "Karachi"
            },
            new SupplyChainEventDto
            {
                Id = Guid.NewGuid(),
                EventType = SupplyChainEventType.FibreSourced,
                EventDate = t1,
                OrganizationId = orgA,
                OrganizationName = "Indus Spinning",
                Location = "Faisalabad"
            }
        };

        var shipments = new[]
        {
            new ShipmentDto
            {
                Id = Guid.NewGuid(),
                FromOrgId = orgA,
                FromOrgName = "Indus Spinning",
                ToOrgId = orgB,
                ToOrgName = "Karachi Knit Works",
                ShippedDate = t2,
                Quantity = 500,
                Status = ShipmentStatus.Received
            }
        };

        var timeline = _service.Merge(events, shipments);

        Assert.Equal(3, timeline.Count);
        Assert.Equal("Fibre Sourced", timeline[0].Title);
        Assert.Equal("Shipment", timeline[1].EntryKind);
        Assert.Equal("Stitching", timeline[2].Title);
    }

    [Fact]
    public void Merge_FiltersByBatchAndOrganization()
    {
        var batch1 = Guid.NewGuid();
        var batch2 = Guid.NewGuid();
        var org1 = Guid.NewGuid();
        var org2 = Guid.NewGuid();

        var events = new[]
        {
            new SupplyChainEventDto { Id = Guid.NewGuid(), BatchId = batch1, OrganizationId = org1, EventType = SupplyChainEventType.Spinning, EventDate = DateTimeOffset.UtcNow },
            new SupplyChainEventDto { Id = Guid.NewGuid(), BatchId = batch2, OrganizationId = org1, EventType = SupplyChainEventType.Dyeing, EventDate = DateTimeOffset.UtcNow }
        };

        var shipments = new[]
        {
            new ShipmentDto { Id = Guid.NewGuid(), BatchId = batch1, FromOrgId = org2, ToOrgId = org1, ShippedDate = DateTimeOffset.UtcNow, Quantity = 100 }
        };

        var filtered = _service.Merge(events, shipments, new TimelineFilterQuery { BatchId = batch1, OrganizationId = org1 });

        Assert.Equal(2, filtered.Count);
        Assert.All(filtered, item => Assert.Equal(batch1, item.BatchId));
    }
}
