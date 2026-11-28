using FluentValidation;

namespace TracePass.Application.Traceability;

public class CreateSupplyChainEventValidator : AbstractValidator<CreateSupplyChainEventRequest>
{
    public CreateSupplyChainEventValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.EventType).IsInEnum();
        RuleFor(x => x.EventDate).NotEmpty();
        RuleFor(x => x.Location).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ReferenceNo).MaximumLength(100);
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}

public class CreateShipmentValidator : AbstractValidator<CreateShipmentRequest>
{
    public CreateShipmentValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.ToOrgId).NotEmpty();
        RuleFor(x => x.ShippedDate).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.ReferenceNo).MaximumLength(100);
        RuleFor(x => x.ReceivedDate)
            .GreaterThanOrEqualTo(x => x.ShippedDate)
            .When(x => x.ReceivedDate.HasValue)
            .WithMessage("Received date cannot be earlier than shipped date.");
    }
}
