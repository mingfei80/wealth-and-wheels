using FluentValidation;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses;

/// <summary>Without an ID, a rule is added. With one, all its values are replaced.</summary>
public sealed record SaveShopRuleRequest(
    string MatchText, PaymentType Type, Guid? Id = null, string? ShopName = null, Guid? CategoryId = null)
{
    public void CopyTo(ShopRule rule)
    {
        rule.MatchText = ExpensesRules.UseSingleSpaces(MatchText);
        rule.ShopName = string.IsNullOrWhiteSpace(ShopName) ? null : ShopName.Trim();
        (rule.Type, rule.CategoryId) = (Type, CategoryId);
    }
}

public sealed class SaveShopRuleRequestValidator : AbstractValidator<SaveShopRuleRequest>
{
    public SaveShopRuleRequestValidator()
    {
        // A single letter or a "*" would match payments of many shops.
        RuleFor(request => request.MatchText)
            .MaximumLength(100)
            .Must(text => text?.Count(char.IsLetterOrDigit) >= 2).WithMessage("Use at least 2 letters or digits.");
        RuleFor(request => request.ShopName).MaximumLength(100);
        RuleFor(request => request.Type).IsInEnum();
        RuleFor(request => request.CategoryId)
            .Must((request, categoryId) => categoryId.HasValue == (request.Type == PaymentType.Spending))
            .WithMessage("Choose a category for spending. The other types have none.");
    }
}
