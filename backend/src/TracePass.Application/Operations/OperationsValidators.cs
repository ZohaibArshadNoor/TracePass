using FluentValidation;

namespace TracePass.Application.Operations;

public class CreateRecallValidator : AbstractValidator<CreateRecallRequest>
{
    public CreateRecallValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}

public class CreateIncidentValidator : AbstractValidator<CreateIncidentRequest>
{
    public CreateIncidentValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Severity).IsInEnum();
    }
}

public class AssignIncidentValidator : AbstractValidator<AssignIncidentRequest>
{
    public AssignIncidentValidator()
    {
        RuleFor(x => x.AssignedTo).NotEmpty().MaximumLength(150);
    }
}

public class ResolveIncidentValidator : AbstractValidator<ResolveIncidentRequest>
{
    public ResolveIncidentValidator()
    {
        RuleFor(x => x.ResolutionNotes).NotEmpty().MaximumLength(2000);
    }
}
