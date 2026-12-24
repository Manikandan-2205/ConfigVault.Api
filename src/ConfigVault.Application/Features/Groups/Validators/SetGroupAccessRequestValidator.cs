using ConfigVault.Application.Features.Groups.Models;
using ConfigVault.Domain.Enums;
using FluentValidation;

namespace ConfigVault.Application.Features.Groups.Validators;

public sealed class SetGroupAccessRequestValidator : AbstractValidator<SetGroupAccessRequest>
{
    public SetGroupAccessRequestValidator()
    {
        RuleFor(x => x.ApplicationId).GreaterThan(0);
        RuleFor(x => x.EnvironmentId).GreaterThan(0);
        RuleFor(x => x.Role)
            .Must(r => AppRoles.TryParse(r, out _))
            .WithMessage("Role must be Viewer, Editor, or Admin.");
    }
}
