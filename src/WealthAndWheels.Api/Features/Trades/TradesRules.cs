using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Features.Trades.Importing;

namespace WealthAndWheels.Api.Features.Trades;

/// <summary>Validation shared by the slices in this module.</summary>
public static class TradesRules
{
    private static readonly DateOnly _earliestDate = new(1990, 1, 1);

    public static IRuleBuilderOptions<T, string> IsCode<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().Matches("^[A-Za-z0-9]{1,10}$").WithMessage("Use 1 to 10 letters and digits.");

    public static IRuleBuilderOptions<T, string> IsName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(100);

    /// <summary>One day ahead is allowed, because the server's date is UTC.</summary>
    public static IRuleBuilderOptions<T, DateOnly> IsPastDate<T>(this IRuleBuilder<T, DateOnly> rule) =>
        rule.Must(date => date >= _earliestDate && date <= DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1))
            .WithMessage("The date must be between 1990 and today.");

    /// <summary>Codes are stored in upper case, so "t1" and "T1" are the same.</summary>
    public static string NormalizeCode(string code) => code.ToUpperInvariant();

    public static ValidationProblem FileProblem(BrokerFileException exception) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["Files"] = [exception.Message] });

    public static ValidationProblem NameProblem(string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["Name"] = [message] });

    public static ValidationProblem EventProblem(string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["CompanyEvent"] = [message] });

    public static ValidationProblem SaleProblem(string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["Sale"] = [message] });

    public static ValidationProblem CodeInUse(string code) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["Code"] = [$"{code} is already in use."] });
}
