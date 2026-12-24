using ConfigVault.Application.Features.Applications.Models;
using FluentValidation;

namespace ConfigVault.Application.Features.Applications.Validators;

public sealed class CreateApplicationRequestValidator : AbstractValidator<CreateApplicationRequest>
{
    public CreateApplicationRequestValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty()
            .MaximumLength(50)
            .Matches(@"^[A-Za-z][A-Za-z0-9._-]*$")
            .WithMessage("Code must start with a letter and contain only letters, digits, '.', '_', or '-'.");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}
