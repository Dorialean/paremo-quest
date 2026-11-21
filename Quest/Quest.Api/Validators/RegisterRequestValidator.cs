using FluentValidation;
using Quest.Contracts.Requests;

namespace Quest.Api.Validators;

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.VkUserId).GreaterThan(0);
        RuleFor(x => x.AppId).GreaterThan(0);
    }
}