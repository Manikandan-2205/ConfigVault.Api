using ConfigVault.Application.Features.ApiClients.Models;
using ConfigVault.Domain.Security;
using FluentValidation;

namespace ConfigVault.Application.Features.ApiClients.Validators;

public sealed class CreateApiClientRequestValidator : AbstractValidator<CreateApiClientRequest>
{
    public CreateApiClientRequestValidator()
    {
        RuleFor(x => x.ClientId)
            .NotEmpty()
            .MaximumLength(100)
            .Matches(@"^[A-Za-z0-9][A-Za-z0-9._-]*$")
            .WithMessage("ClientId may contain only letters, digits, '.', '_', or '-'.");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ApplicationId).GreaterThan(0);
        RuleFor(x => x.EnvironmentId).GreaterThan(0);
        RuleFor(x => x.AllowedIps)
            .Must(IpAllowListMatcher.AreEntriesValid)
            .WithMessage("AllowedIps must be a comma-separated list of valid IP addresses or CIDR ranges.");
        RuleFor(x => x)
            .Must(x => x.GenerateSecret || !string.IsNullOrWhiteSpace(x.CertThumbprint))
            .WithMessage("Either GenerateSecret must be enabled or a certificate thumbprint must be supplied.");
    }
}
