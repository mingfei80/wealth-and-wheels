using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace WealthAndWheels.Api.Features.Trades;

/// <summary>Validation shared by the slices in this module.</summary>
public static class TradesRules
{
    public static IRuleBuilderOptions<T, string> IsCode<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().Matches("^[A-Za-z0-9]{1,10}$").WithMessage("Use 1 to 10 letters and digits.");

    public static IRuleBuilderOptions<T, string> IsName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(100);

    /// <summary>Codes are stored in upper case, so "t1" and "T1" are the same.</summary>
    public static string NormalizeCode(string code) => code.ToUpperInvariant();

    public static ValidationProblem CodeInUse(string code) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["Code"] = [$"{code} is already in use."] });
}
