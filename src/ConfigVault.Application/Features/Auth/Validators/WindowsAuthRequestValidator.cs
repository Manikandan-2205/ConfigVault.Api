using ConfigVault.Application.Features.Auth.Models;
using FluentValidation;

namespace ConfigVault.Application.Features.Auth.Validators;

public sealed class WindowsAuthRequestValidator : AbstractValidator<WindowsAuthRequest>
{
    public WindowsAuthRequestValidator()
    {
        RuleFor(x => x.ApplicationCode).NotEmpty().MaximumLength(50);
        RuleFor(x => x.EnvironmentName).NotEmpty().MaximumLength(20);
    }
}
