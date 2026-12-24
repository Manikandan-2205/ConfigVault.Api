using ConfigVault.Application.Features.Auth.Models;
using FluentValidation;

namespace ConfigVault.Application.Features.Auth.Validators;

public sealed class AppTokenRequestValidator : AbstractValidator<AppTokenRequest>
{
    public AppTokenRequestValidator()
    {
        RuleFor(x => x.ClientId)
            .NotEmpty().WithMessage("ClientId is required.")
            .MaximumLength(100);

        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.ClientSecret) || !string.IsNullOrWhiteSpace(x.ClientCertThumbprint))
            .WithMessage("Either ClientSecret or a valid client certificate is required.");
    }
}
