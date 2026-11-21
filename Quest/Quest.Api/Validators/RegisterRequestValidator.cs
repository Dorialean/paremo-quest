using FluentValidation;
using Quest.Contracts.Requests;

namespace Quest.Api.Validators;

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.LaunchParams).NotEmpty();
    }
}