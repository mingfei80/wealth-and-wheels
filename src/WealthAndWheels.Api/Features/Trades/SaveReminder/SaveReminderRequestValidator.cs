using FluentValidation;

namespace WealthAndWheels.Api.Features.Trades.SaveReminder;

public sealed class SaveReminderRequestValidator : AbstractValidator<SaveReminderRequest>
{
    public SaveReminderRequestValidator()
    {
        RuleFor(request => request.Text).NotEmpty().MaximumLength(500);
        RuleFor(request => request.DueDate)
            .Must(date => date is null or { Year: >= 2000 and < 2100 }).WithMessage("The year must be between 2000 and 2099.");
        RuleFor(request => request.IsDateGuess)
            .Must((request, isGuess) => !isGuess || request.DueDate is not null).WithMessage("A guess needs a date.");
        RuleFor(request => request.Plan).IsInEnum();
        RuleFor(request => request.Comment).MaximumLength(500);
    }
}
