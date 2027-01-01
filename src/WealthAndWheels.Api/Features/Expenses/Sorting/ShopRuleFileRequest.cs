using FluentValidation;
using WealthAndWheels.Api.Common.Importing;

namespace WealthAndWheels.Api.Features.Expenses.Sorting;

/// <summary>The user's own list of rules. It is sent again to save it, so the server never trusts a preview.</summary>
public sealed record ShopRuleFileRequest(ImportFile File);

public sealed class ShopRuleFileRequestValidator : AbstractValidator<ShopRuleFileRequest>
{
    public ShopRuleFileRequestValidator() => RuleFor(request => request.File).NotNull().SetValidator(new ImportFileValidator());
}
