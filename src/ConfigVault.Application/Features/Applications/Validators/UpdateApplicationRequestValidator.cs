using ConfigVault.Application.Features.Applications.Models;
using FluentValidation;

namespace ConfigVault.Application.Features.Applications.Validators;

public sealed class UpdateApplicationRequestValidator : AbstractValidator<UpdateApplicationRequest>
{
    public UpdateApplicationRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}
