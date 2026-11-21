using FluentValidation;
using Quest.Contracts.Requests;

namespace Quest.Api.Validators;

public sealed class ScanQrRequestValidator : AbstractValidator<ScanQrRequest>
{
    public ScanQrRequestValidator()
    {
        RuleFor(x => x.QrToken).NotEmpty().MaximumLength(250);
    }
}