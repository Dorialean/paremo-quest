using FluentValidation;
using Quest.Contracts.Requests;

namespace Quest.Api.Validators;

public sealed class IssueScanRequestValidator : AbstractValidator<IssueScanRequest>
{
    public IssueScanRequestValidator()
    {
        RuleFor(x => x.BookingCode).NotEmpty().MaximumLength(100);
    }
}

public sealed class IssueConfirmRequestValidator : AbstractValidator<IssueConfirmRequest>
{
    public IssueConfirmRequestValidator()
    {
        RuleFor(x => x.BookingCode).NotEmpty().MaximumLength(100);
    }
}

public sealed class IssueCancelRequestValidator : AbstractValidator<IssueCancelRequest>
{
    public IssueCancelRequestValidator()
    {
        RuleFor(x => x.BookingCode).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}