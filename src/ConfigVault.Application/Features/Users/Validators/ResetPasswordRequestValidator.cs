using ConfigVault.Application.Features.Users.Models;
using FluentValidation;

namespace ConfigVault.Application.Features.Users.Validators;

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(12).WithMessage("Password must be at least 12 characters long.")
            .Matches("[A-Z]").WithMessage("Password must include an uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must include a lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must include a digit.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must include a special character.");
    }
}
