using FluentValidation;
using WealthAndWheels.Api.Features.Trades.Entities;

namespace WealthAndWheels.Api.Features.Trades.CreateTransaction;

public sealed class CreateTransactionRequestValidator : AbstractValidator<CreateTransactionRequest>
{
    private static readonly DateOnly _earliestDate = new(1990, 1, 1);

    public CreateTransactionRequestValidator()
    {
        RuleFor(request => request.Type).IsInEnum();

        // One day ahead is allowed, because the server's date is UTC.
        RuleFor(request => request.TradeDate)
            .Must(date => date >= _earliestDate && date <= DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1))
            .WithMessage("The date must be between 1990 and today.");

        // Numbers that don't fit the column are refused, never rounded.
        RuleFor(request => request.AmountGbp).GreaterThanOrEqualTo(0).PrecisionScale(18, 6, true);
        RuleFor(request => request.FeesGbp).GreaterThanOrEqualTo(0).PrecisionScale(18, 6, true);
        RuleFor(request => request.Quantity).GreaterThan(0).PrecisionScale(28, 10, true);
        RuleFor(request => request.DisplayPriceUsd).GreaterThan(0).PrecisionScale(28, 10, true);

        // Two decimals fewer than the column, because pence and cents are divided by 100.
        RuleFor(request => request.UnitPrice!).ChildRules(price =>
        {
            price.RuleFor(entered => entered.Amount).GreaterThan(0).PrecisionScale(26, 8, true);
            price.RuleFor(entered => entered.Unit).IsInEnum();
        }).When(request => request.UnitPrice is not null);

        RuleFor(request => request.SecurityId).NotNull().WithMessage("Choose a company.")
            .When(request => request.Type is TransactionType.Buy or TransactionType.Sell or TransactionType.Dividend
                or TransactionType.CompanyPayment);
        RuleFor(request => request.Quantity).NotNull()
            .When(request => request.Type is TransactionType.Buy or TransactionType.Sell);
        RuleFor(request => request.Note).MaximumLength(500);
    }
}
