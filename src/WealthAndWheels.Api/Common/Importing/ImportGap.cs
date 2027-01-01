namespace WealthAndWheels.Api.Common.Importing;

/// <summary>Dates between two files that no file covers.</summary>
public sealed record ImportGap(DateOnly AfterDate, DateOnly BeforeDate)
{
    /// <summary>
    /// A file must start on or before the last day already covered: that day may have been exported before it ended.
    /// With <paramref name="allowedDays"/>, it can start that many days later.
    /// </summary>
    public static IEnumerable<ImportGap> Find(IEnumerable<(DateOnly StartDate, DateOnly EndDate)> periods, int allowedDays = 0)
    {
        DateOnly? coveredTo = null;
        foreach (var (startDate, endDate) in periods.OrderBy(period => period.StartDate))
        {
            if (startDate > coveredTo?.AddDays(allowedDays))
            {
                yield return new ImportGap(coveredTo.Value, startDate);
            }

            coveredTo = coveredTo > endDate ? coveredTo : endDate;
        }
    }
}
