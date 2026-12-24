using ConfigVault.Application.Features.ApiClients.Models;
using ConfigVault.Domain.Security;
using FluentValidation;

namespace ConfigVault.Application.Features.ApiClients.Validators;

public sealed class UpdateApiClientRequestValidator : AbstractValidator<UpdateApiClientRequest>
{
    public UpdateApiClientRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.AllowedIps)
            .Must(IpAllowListMatcher.AreEntriesValid)
            .WithMessage("AllowedIps must be a comma-separated list of valid IP addresses or CIDR ranges.");
    }
}
