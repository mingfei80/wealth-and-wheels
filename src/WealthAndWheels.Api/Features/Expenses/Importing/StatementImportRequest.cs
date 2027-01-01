using FluentValidation;
using WealthAndWheels.Api.Common.Importing;

namespace WealthAndWheels.Api.Features.Expenses.Importing;

/// <summary>Files to import into one account. They are sent again to save them, so the server never trusts a preview.</summary>
public sealed record StatementImportRequest(Guid SpendingAccountId, IReadOnlyList<ImportFile> Files);

public sealed class StatementImportRequestValidator : AbstractValidator<StatementImportRequest>
{
    public StatementImportRequestValidator() => RuleFor(request => request.Files).AreImportFiles();
}
