using FluentValidation;

namespace WealthAndWheels.Api.Features.Expenses.SaveCategoryOrder;

/// <summary>Every group, and every category in it, in the new order.</summary>
public sealed record CategoryOrderRequest(IReadOnlyList<CategoryGroupOrder> Groups);

public sealed record CategoryGroupOrder(Guid Id, IReadOnlyList<Guid> CategoryIds);

public sealed class CategoryOrderRequestValidator : AbstractValidator<CategoryOrderRequest>
{
    public CategoryOrderRequestValidator()
    {
        RuleFor(request => request.Groups).NotNull();
        RuleForEach(request => request.Groups).Must(group => group?.CategoryIds is not null);
    }
}
