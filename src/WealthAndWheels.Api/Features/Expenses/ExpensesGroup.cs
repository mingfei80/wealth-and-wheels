namespace WealthAndWheels.Api.Features.Expenses;

public static class ExpensesGroup
{
    /// <summary>Schema of every table in this module.</summary>
    public const string Schema = "expenses";

    public static RouteGroupBuilder MapExpensesGroup(this IEndpointRouteBuilder app) =>
        app.MapGroup("/api/expenses").WithTags("Expenses");
}
