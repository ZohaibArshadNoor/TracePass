using FluentValidation;

namespace TracePass.Application.Passports;

public class CreateProductValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.StyleNumber)
            .NotEmpty().WithMessage("Style number is required.")
            .MaximumLength(100);

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Product name is required.")
            .MaximumLength(200);

        RuleFor(x => x.Category)
            .NotEmpty().WithMessage("Product category is required.")
            .MaximumLength(100);

        RuleFor(x => x.Brand)
            .NotEmpty().WithMessage("Brand is required.")
            .MaximumLength(150);

        RuleFor(x => x.Description)
            .MaximumLength(2000);
    }
}

public class UpdateProductValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductValidator()
    {
        RuleFor(x => x.StyleNumber)
            .NotEmpty().WithMessage("Style number is required.")
            .MaximumLength(100);

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Product name is required.")
            .MaximumLength(200);

        RuleFor(x => x.Category)
            .NotEmpty().WithMessage("Product category is required.")
            .MaximumLength(100);

        RuleFor(x => x.Brand)
            .NotEmpty().WithMessage("Brand is required.")
            .MaximumLength(150);

        RuleFor(x => x.Description)
            .MaximumLength(2000);
    }
}

public class UpdateCompositionValidator : AbstractValidator<UpdateCompositionRequest>
{
    public UpdateCompositionValidator()
    {
        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("At least one material item is required.");

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.MaterialId).NotEmpty();
            item.RuleFor(i => i.SupplierOrgId).NotEmpty();
            item.RuleFor(i => i.Percentage).GreaterThan(0m).LessThanOrEqualTo(100m);
            item.RuleFor(i => i.Notes).MaximumLength(500);
        });
    }
}

public class UpdateClaimsValidator : AbstractValidator<UpdateClaimsRequest>
{
    public UpdateClaimsValidator()
    {
        RuleForEach(x => x.Claims).ChildRules(claim =>
        {
            claim.RuleFor(c => c.ClaimType).IsInEnum();
            claim.RuleFor(c => c.Description).NotEmpty().MaximumLength(500);
        });
    }
}

public class UpdateSustainabilityValidator : AbstractValidator<UpdateSustainabilityRequest>
{
    public UpdateSustainabilityValidator()
    {
        RuleFor(x => x.RecycledContentPercent)
            .InclusiveBetween(0m, 100m)
            .When(x => x.RecycledContentPercent.HasValue);

        RuleFor(x => x.CarbonKgPerUnit)
            .GreaterThanOrEqualTo(0m)
            .When(x => x.CarbonKgPerUnit.HasValue);

        RuleFor(x => x.RecyclabilityNotes)
            .MaximumLength(1000);
    }
}

public class CreateBatchValidator : AbstractValidator<CreateBatchRequest>
{
    public CreateBatchValidator()
    {
        RuleFor(x => x.BatchNo).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ProductionOrderNo).MaximumLength(100);
        RuleFor(x => x.ProductionLocation).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

public class UpdateBatchValidator : AbstractValidator<UpdateBatchRequest>
{
    public UpdateBatchValidator()
    {
        RuleFor(x => x.BatchNo).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ProductionOrderNo).MaximumLength(100);
        RuleFor(x => x.ProductionLocation).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}
