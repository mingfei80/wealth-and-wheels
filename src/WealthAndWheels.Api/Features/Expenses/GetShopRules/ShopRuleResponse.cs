using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.GetShopRules;

/// <summary>A shop rule, with the number of payments it sorts now.</summary>
public sealed record ShopRuleResponse(
    Guid Id, string MatchText, string? ShopName, PaymentType Type, Guid? CategoryId, string? CategoryName, int PaymentCount);
