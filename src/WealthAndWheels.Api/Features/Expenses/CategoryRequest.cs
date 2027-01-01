using FluentValidation;

namespace WealthAndWheels.Api.Features.Expenses;

/// <summary>A category and the group it belongs to, to add or to change one.</summary>
public sealed record CategoryRequest(string Name, Guid CategoryGroupId);

public sealed class CategoryRequestValidator : AbstractValidator<CategoryRequest>
{
    public CategoryRequestValidator() => RuleFor(request => request.Name).NotEmpty().MaximumLength(100);
}

/// <summary>A group of categories, to add or to change one.</summary>
public sealed record CategoryGroupRequest(string Name);

public sealed class CategoryGroupRequestValidator : AbstractValidator<CategoryGroupRequest>
{
    public CategoryGroupRequestValidator() => RuleFor(request => request.Name).NotEmpty().MaximumLength(100);
}
