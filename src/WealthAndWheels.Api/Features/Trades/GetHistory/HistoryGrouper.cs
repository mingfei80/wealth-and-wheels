using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.Features.Trades.GetHistory;

/// <summary>Adds up approved sales and their income per group. Another way to group only needs a new case in <see cref="GetGroup"/>.</summary>
public static class HistoryGrouper
{
    /// <summary>Years start with the newest one, companies are in alphabetical order.</summary>
    public static List<HistoryGroupResponse> Group(
        IReadOnlyList<ReviewedSale> approvedSales, IReadOnlyList<OtherIncome> otherIncome, HistoryGrouping groupBy, HoldingNames names)
    {
        var salesByGroup = approvedSales.ToLookup(item => GetGroup(groupBy, item.Approval!.SaleDate, item.Sale.SecurityId, names));
        var incomeByGroup = otherIncome.ToLookup(item => GetGroup(groupBy, item.Line.Date, item.Line.SecurityId, names));
        var groups = salesByGroup.Select(group => group.Key)
            .Union(incomeByGroup.Select(group => group.Key))
            .Select(group => new HistoryGroupResponse(
                group.Key,
                group.Name,
                AddUp([.. salesByGroup[group]], incomeByGroup[group]),
                [.. salesByGroup[group].OrderByDescending(item => item.Approval!.SaleDate).Select(item => ToResponse(item, names))],
                [.. incomeByGroup[group].Select(item => new HistoryIncomeResponse(names.Accounts[item.AccountId].Code, ToResponse(item.Line, names)))]));

        return groupBy == HistoryGrouping.Company
            ? [.. groups.OrderBy(group => group.Name, StringComparer.OrdinalIgnoreCase)]
            : [.. groups.OrderByDescending(group => group.Name, StringComparer.Ordinal)];
    }

    public static HistoryFigures AddUp(IReadOnlyList<ReviewedSale> approvedSales, IEnumerable<OtherIncome> otherIncome)
    {
        var cost = approvedSales.Sum(item => item.Approval!.CostGbp);
        var proceeds = approvedSales.Sum(item => item.Approval!.ProceedsGbp);
        var income = approvedSales.Sum(item => item.Sale.IncomeGbp) + otherIncome.Sum(item => item.Line.AmountGbp);
        var total = proceeds - cost + income;
        return new HistoryFigures(
            approvedSales.Count, cost, proceeds, approvedSales.Sum(item => item.Sale.ChargesGbp), proceeds - cost, income, total,
            cost == 0 ? null : Math.Round(total / cost * 100, 2));
    }

    private static (string Key, string Name) GetGroup(HistoryGrouping groupBy, DateOnly date, Guid securityId, HoldingNames names) =>
        groupBy switch
        {
            HistoryGrouping.Year => ($"{date.Year}", $"{date.Year}"),
            HistoryGrouping.Company => ($"{securityId}", names.Securities[securityId]),
            _ => throw new ArgumentOutOfRangeException(nameof(groupBy)),
        };

    private static HistorySaleResponse ToResponse(ReviewedSale item, HoldingNames names)
    {
        var approval = item.Approval!;
        return new HistorySaleResponse(
            approval.Id,
            approval.SaleDate,
            names.Accounts[approval.AccountId].Code,
            names.Securities[item.Sale.SecurityId],
            approval.CompanyEventId is not null,
            approval.Quantity,
            approval.DaysHeld,
            item.Status,
            AddUp([item], []),
            [.. item.Sale.Lines.OrderBy(line => line.Date).Select(line => ToResponse(line, names))]);
    }

    private static HistoryLineResponse ToResponse(HoldingLine line, HoldingNames names) => new(
        line.Type, line.Date, names.Securities[line.SecurityId], line.Quantity, line.FullQuantity, line.UnitPrice, line.PriceCurrency,
        line.AmountGbp, line.FullAmountGbp, line.ChargesGbp);
}
