using ConfigVault.Application.Features.Auth.Models;
using FluentValidation;

namespace ConfigVault.Application.Features.Auth.Validators;

public sealed class MfaVerifyRequestValidator : AbstractValidator<MfaVerifyRequest>
{
    public MfaVerifyRequestValidator()
    {
        RuleFor(x => x.ChallengeToken).NotEmpty();
        RuleFor(x => x.Code)
            .NotEmpty()
            .Matches(@"^\d{6}$").WithMessage("MFA code must be a 6-digit number.");
    }
}
