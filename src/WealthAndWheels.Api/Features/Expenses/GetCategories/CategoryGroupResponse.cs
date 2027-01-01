namespace WealthAndWheels.Api.Features.Expenses.GetCategories;

public sealed record CategoryGroupResponse(Guid Id, string Name, IReadOnlyList<CategoryResponse> Categories);

public sealed record CategoryResponse(Guid Id, string Name, int PaymentCount);
