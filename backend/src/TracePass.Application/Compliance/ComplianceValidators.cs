using System.Text.Json;
using FluentValidation;

namespace TracePass.Application.Compliance;

public class UpdateComplianceRuleValidator : AbstractValidator<UpdateComplianceRuleRequest>
{
    public UpdateComplianceRuleValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Severity).IsInEnum();
        RuleFor(x => x.ConfigJson)
            .NotEmpty()
            .Must(BeValidJsonObject)
            .WithMessage("ConfigJson must be a valid JSON object.");
    }

    private static bool BeValidJsonObject(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == JsonValueKind.Object;
        }
        catch
        {
            return false;
        }
    }
}

public class SubmitComplianceReviewValidator : AbstractValidator<SubmitComplianceReviewRequest>
{
    public SubmitComplianceReviewValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Decision).IsInEnum();
        RuleFor(x => x.Comments).NotEmpty().MaximumLength(2000);
    }
}
