using FluentValidation;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses;

/// <summary>The details of an account, to add or to change one.</summary>
public sealed record SpendingAccountRequest(
    string Name, SpendingAccountType AccountType, StatementFormat? FileFormat = null, string? Note = null)
{
    public void CopyTo(SpendingAccount account)
    {
        account.Name = Name.Trim();
        account.AccountType = AccountType;
        account.FileFormat = FileFormat;
        account.Note = string.IsNullOrWhiteSpace(Note) ? null : Note.Trim();
    }
}

public sealed class SpendingAccountRequestValidator : AbstractValidator<SpendingAccountRequest>
{
    public SpendingAccountRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(100);
        RuleFor(request => request.AccountType).IsInEnum();
        RuleFor(request => request.FileFormat).IsInEnum();
        RuleFor(request => request.FileFormat)
            .Null().When(request => request.AccountType == SpendingAccountType.Cash, ApplyConditionTo.CurrentValidator)
            .WithMessage("Cash has no statement files.")
            .NotNull().When(request => request.AccountType != SpendingAccountType.Cash, ApplyConditionTo.CurrentValidator)
            .WithMessage("Choose the format of the statement files.");
        RuleFor(request => request.Note).MaximumLength(500);
    }
}
