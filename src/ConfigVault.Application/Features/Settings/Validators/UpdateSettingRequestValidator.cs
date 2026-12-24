using ConfigVault.Application.Features.Settings.Models;
using ConfigVault.Domain.Enums;
using FluentValidation;

namespace ConfigVault.Application.Features.Settings.Validators;

public sealed class UpdateSettingRequestValidator : AbstractValidator<UpdateSettingRequest>
{
    public UpdateSettingRequestValidator()
    {
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.ChangeNote).MaximumLength(300);
        RuleFor(x => x.ValueType)
            .Must(v => SettingValueTypes.All.Contains(v))
            .WithMessage("ValueType must be one of: string, int, bool, json, url, secret.");
    }
}
