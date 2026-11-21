using FluentValidation;
using Quest.Contracts.Requests;

namespace Quest.Api.Validators;

public sealed class CreateReservationRequestValidator : AbstractValidator<CreateReservationRequest>
{
    public CreateReservationRequestValidator()
    {
        RuleFor(x => x.ProductId).GreaterThan(0);
    }
}