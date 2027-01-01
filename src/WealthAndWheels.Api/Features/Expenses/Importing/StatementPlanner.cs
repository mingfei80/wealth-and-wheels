using Microsoft.EntityFrameworkCore;
using WealthAndWheels.Api.Common.Importing;
using WealthAndWheels.Api.Common.Persistence;
using WealthAndWheels.Api.Features.Expenses.Entities;

namespace WealthAndWheels.Api.Features.Expenses.Importing;

/// <summary>Reads files and compares them with what is saved. Used by both the preview and the import. Saves nothing.</summary>
public sealed class StatementPlanner(AppDbContext dbContext, IEnumerable<IStatementFileReader> readers)
{
    /// <returns>The plan, or null when the account isn't found.</returns>
    /// <exception cref="ImportFileException">A file can't be read.</exception>
    public async Task<StatementPlan?> PlanAsync(StatementImportRequest request, CancellationToken cancellationToken)
    {
        var account = await dbContext.Set<SpendingAccount>()
            .SingleOrDefaultAsync(account => account.Id == request.SpendingAccountId, cancellationToken);
        if (account is null)
        {
            return null;
        }

        var reader = readers.SingleOrDefault(reader => reader.Format == account.FileFormat)
            ?? throw new ImportFileException("Files can't be imported into this account.");
        var files = request.Files
            .Select(file => (file.Name, Content: file.Read(reader.Read)))
            .OrderBy(file => file.Content.PeriodStartDate)
            .ToList();

        var saved = await dbContext.Set<Payment>()
            .Where(payment => payment.SpendingAccountId == account.Id)
            .Select(payment => new { payment.SourceReference, payment.RowHash, payment.PaymentDate, payment.AmountGbp })
            .ToListAsync(cancellationToken);
        var references = saved.Where(payment => payment.SourceReference is not null)
            .ToDictionary(payment => payment.SourceReference!, payment => (payment.PaymentDate, payment.AmountGbp));
        var repeats = new RepeatCounter(saved.Where(payment => payment.RowHash is not null)
            .GroupBy(payment => payment.RowHash!)
            .ToDictionary(group => group.Key, group => group.Count()));

        var planned = new List<PlannedStatement>();
        foreach (var (name, content) in files)
        {
            var rows = content.Payments.Select(payment => Compare(payment, references, repeats))
                .Concat(content.Problems.Select(problem =>
                    new PlannedPayment(problem.LineNumber, PaymentRowStatus.Problem, Message: problem.Message)))
                .OrderBy(row => row.LineNumber)
                .ToList();
            repeats.EndFile();
            planned.Add(new PlannedStatement(name, rows));
        }

        return new StatementPlan(planned);
    }

    private static PlannedPayment Compare(
        FilePayment payment, Dictionary<string, (DateOnly, decimal)> references, RepeatCounter repeats)
    {
        var current = (payment.PaymentDate, payment.AmountGbp);
        var status = payment switch
        {
            _ when payment.PaymentDate < ExpensesRules.FirstStatementDate => PaymentRowStatus.TooEarly,
            { SourceReference: null } => repeats.IsAlreadySaved(payment.RowHash!) ? PaymentRowStatus.AlreadySaved : PaymentRowStatus.New,
            _ when references.TryAdd(payment.SourceReference, current) => PaymentRowStatus.New,
            _ when references[payment.SourceReference] == current => PaymentRowStatus.AlreadySaved,
            _ => PaymentRowStatus.Problem,
        };
        return new PlannedPayment(payment.LineNumber, status, payment, status == PaymentRowStatus.Problem
            ? "Already saved with another date or amount. The saved one is kept."
            : null);
    }
}
