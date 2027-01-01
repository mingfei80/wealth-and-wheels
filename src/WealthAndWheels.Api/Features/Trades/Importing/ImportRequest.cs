using FluentValidation;
using WealthAndWheels.Api.Common.Importing;

namespace WealthAndWheels.Api.Features.Trades.Importing;

/// <summary>Files to import into one account. They are sent again to save them, so the server never trusts a preview.</summary>
public sealed record ImportRequest(Guid AccountId, IReadOnlyList<ImportFile> Files, IReadOnlyList<CompanyChoice>? Companies = null);

/// <summary>The user's answer for a name in the file: a saved company, or a new one.</summary>
public sealed record CompanyChoice(string Name, Guid? SecurityId = null, string? NewName = null, string? QuoteCurrency = null);

public sealed class ImportRequestValidator : AbstractValidator<ImportRequest>
{
    public ImportRequestValidator()
    {
        RuleFor(request => request.Files).AreImportFiles();
        RuleForEach(request => request.Companies).ChildRules(company =>
        {
            company.RuleFor(item => item.NewName).NotEmpty().MaximumLength(200).When(item => item.SecurityId is null);
            company.RuleFor(item => item.QuoteCurrency).NotEmpty().Matches("^[A-Z]{3}$").When(item => item.SecurityId is null);
        });
    }
}
