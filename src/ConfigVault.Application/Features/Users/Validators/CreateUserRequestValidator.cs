using ConfigVault.Application.Features.Users.Models;
using FluentValidation;

namespace ConfigVault.Application.Features.Users.Validators;

public sealed class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.UserName)
            .NotEmpty()
            .MaximumLength(100)
            .Matches(@"^[A-Za-z0-9][A-Za-z0-9._@\\-]*$")
            .WithMessage("Invalid username format.");
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email)).MaximumLength(200);
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.Password) || !string.IsNullOrWhiteSpace(x.WindowsSid))
            .WithMessage("Provide either a local password or a Windows SID.");
        RuleFor(x => x.Password)
            .MinimumLength(12).WithMessage("Password must be at least 12 characters long.")
            .Matches("[A-Z]").WithMessage("Password must include an uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must include a lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must include a digit.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must include a special character.")
            .When(x => !string.IsNullOrWhiteSpace(x.Password));
    }
}
