using Microsoft.AspNetCore.Http.HttpResults;
using WealthAndWheels.Api.Common.Importing;

namespace WealthAndWheels.Api.Features.Expenses;

/// <summary>Validation shared by the slices in this module.</summary>
public static class ExpensesRules
{
    /// <summary>Older payments come from the old workbooks. From a statement too, they would count twice.</summary>
    public static readonly DateOnly FirstStatementDate = new(2025, 1, 1);

    public static ValidationProblem FileProblem(ImportFileException exception) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["Files"] = [exception.Message] });

    public static ValidationProblem NameInUse(string name, string field = "Name") =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [$"{name} is already in use."] });

    /// <summary>For a description and for the text of a shop rule, so that they can match.</summary>
    public static string UseSingleSpaces(string? text) =>
        string.Join(' ', (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
