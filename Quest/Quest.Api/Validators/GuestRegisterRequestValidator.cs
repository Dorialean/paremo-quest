using FluentValidation;
using Quest.Contracts.Requests;
using Quest.Domain.Security;

namespace Quest.Api.Validators;

public sealed class GuestRegisterRequestValidator : AbstractValidator<GuestRegisterRequest>
{
    public GuestRegisterRequestValidator()
    {
        RuleFor(x => x.Profile)
            .NotEmpty().WithMessage("Укажите ссылку на ваш профиль ВК.")
            .Must(profile => VkProfileNormalizer.Normalize(profile) is not null)
            .WithMessage("Введите корректную ссылку или ник профиля ВК (минимум 2 символа).");
    }
}
