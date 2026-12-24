using ConfigVault.Application.Features.Groups.Models;
using FluentValidation;

namespace ConfigVault.Application.Features.Groups.Validators;

public sealed class UpdateGroupRequestValidator : AbstractValidator<UpdateGroupRequest>
{
    public UpdateGroupRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(300);
    }
}
