using Microsoft.AspNetCore.Http.HttpResults;

namespace WealthAndWheels.Api.Features.Expenses;

/// <summary>Validation shared by the slices in this module.</summary>
public static class ExpensesRules
{
    public static ValidationProblem NameInUse(string name) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["Name"] = [$"{name} is already in use."] });
}
