using FluentValidation;

namespace TracePass.Application.Certificates;

public class CreateCertificateValidator : AbstractValidator<CreateCertificateRequest>
{
    public CreateCertificateValidator()
    {
        RuleFor(x => x.CertType).IsInEnum();
        RuleFor(x => x.CertificateNo).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Issuer).NotEmpty().MaximumLength(200);
        RuleFor(x => x.IssueDate).NotEmpty();
        RuleFor(x => x.ExpiryDate)
            .NotEmpty()
            .GreaterThan(x => x.IssueDate)
            .WithMessage("Expiry date must be later than issue date.");
    }
}
