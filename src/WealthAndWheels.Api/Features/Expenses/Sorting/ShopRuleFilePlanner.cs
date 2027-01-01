using System.Text.Json.Serialization;
using CsvHelper;
using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.Sorting;

/// <summary>Reads a file with shop rules and compares it with the saved ones. The columns are in docs/modules/expenses.md#shop-rules.</summary>
public sealed class ShopRuleFilePlanner(AppDbContext dbContext)
{
    private static readonly string[] _columns = ["Contains", "Shop", "Type", "Category"];
    private static readonly SaveShopRuleRequestValidator _validator = new();

    /// <exception cref="ImportFileException">The file can't be read.</exception>
    public async Task<List<PlannedShopRule>> PlanAsync(ImportFile file, CancellationToken cancellationToken)
    {
        var saved = await dbContext.Set<ShopRule>()
            .ToDictionaryAsync(rule => rule.MatchText, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var categories = await dbContext.Set<Category>()
            .ToDictionaryAsync(category => category.Name, category => category.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var linesByText = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        return file.Read((_, content) => ReadRows(content).ConvertAll(Plan));

        PlannedShopRule Plan(ShopRuleFileRow row)
        {
            if (row.Type is null)
            {
                return new(row, ShopRuleRowStatus.Skipped);
            }

            var type = Enum.GetValues<PaymentType>().Cast<PaymentType?>()
                .FirstOrDefault(type => string.Equals($"{type}", row.Type.Replace(" ", ""), StringComparison.OrdinalIgnoreCase));
            Guid? categoryId = categories.TryGetValue(row.CategoryName ?? "", out var id) ? id : null;
            var request = new SaveShopRuleRequest(row.MatchText, type ?? default, ShopName: row.ShopName, CategoryId: categoryId);
            var problem = type is null ? $"There is no type \"{row.Type}\"."
                : row.CategoryName is not null && categoryId is null ? $"There is no category \"{row.CategoryName}\"."
                : _validator.Validate(request).Errors.FirstOrDefault()?.ErrorMessage
                ?? (linesByText.TryAdd(row.MatchText, row.LineNumber) ? null : $"Line {linesByText[row.MatchText]} has the same text.");
            if (problem is not null)
            {
                return new(row, ShopRuleRowStatus.Problem, problem);
            }

            var rule = saved.GetValueOrDefault(row.MatchText);
            var status = rule is null ? ShopRuleRowStatus.New
                : (rule.ShopName, rule.Type, rule.CategoryId) == (row.ShopName, type, categoryId) ? ShopRuleRowStatus.Unchanged
                : ShopRuleRowStatus.Changed;
            return new(row, status, null, request, rule);
        }
    }

    private static List<ShopRuleFileRow> ReadRows(byte[] content)
    {
        try
        {
            using var csv = CsvReader.Create(content, FileParsing.CsvOptions);
            if (_columns.Except(csv.Headers).FirstOrDefault() is { } missing)
            {
                throw new ImportFileException($"This isn't a file with shop rules: it has no column \"{missing}\".");
            }

            var rows = new List<ShopRuleFileRow>();
            while (csv.Read())
            {
                rows.Add(new ShopRuleFileRow(
                    (int)csv.LineNumber, ExpensesRules.UseSingleSpaces(csv.GetText("Contains")),
                    csv.GetText("Shop"), csv.GetText("Type"), csv.GetText("Category")));
            }

            return rows;
        }
        catch (CsvFormatException)
        {
            throw new ImportFileException("The file is damaged: a row has a missing quote or the wrong number of columns.");
        }
    }
}

/// <summary>One line of the file, as it is written there.</summary>
public sealed record ShopRuleFileRow(int LineNumber, string MatchText, string? ShopName, string? Type, string? CategoryName);

/// <summary>
/// What loading a row would do. Without a <c>Request</c> there is nothing to save. <c>Rule</c> is the saved rule with the
/// same text, if there is one.
/// </summary>
public sealed record PlannedShopRule(
    ShopRuleFileRow Row, ShopRuleRowStatus Status, string? Message = null, SaveShopRuleRequest? Request = null, ShopRule? Rule = null);

[JsonConverter(typeof(JsonStringEnumConverter<ShopRuleRowStatus>))]
public enum ShopRuleRowStatus
{
    New,

    /// <summary>The text has a rule with another shop, type or category. The file wins.</summary>
    Changed,

    Unchanged,

    /// <summary>A row without a type: the user hasn't decided yet.</summary>
    Skipped,

    /// <summary>The message says what is wrong. The row isn't saved.</summary>
    Problem,
}
