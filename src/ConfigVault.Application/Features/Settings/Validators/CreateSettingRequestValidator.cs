using ConfigVault.Application.Features.Settings.Models;
using ConfigVault.Domain.Enums;
using FluentValidation;

namespace ConfigVault.Application.Features.Settings.Validators;

public sealed class CreateSettingRequestValidator : AbstractValidator<CreateSettingRequest>
{
    public CreateSettingRequestValidator()
    {
        RuleFor(x => x.ApplicationId).GreaterThan(0);
        RuleFor(x => x.EnvironmentId).GreaterThan(0);
        RuleFor(x => x.KeyName)
            .NotEmpty()
            .MaximumLength(200)
            .Matches(@"^[A-Za-z0-9][A-Za-z0-9:._-]*$")
            .WithMessage("KeyName may contain only letters, digits, ':', '.', '_', or '-'.");
        RuleFor(x => x.Value).NotNull();
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.ChangeNote).MaximumLength(300);
        RuleFor(x => x.ValueType)
            .Must(v => SettingValueTypes.All.Contains(v))
            .WithMessage("ValueType must be one of: string, int, bool, json, url, secret.");
    }
}
