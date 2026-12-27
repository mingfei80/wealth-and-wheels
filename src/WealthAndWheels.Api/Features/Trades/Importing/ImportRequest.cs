using FluentValidation;

namespace WealthAndWheels.Api.Features.Trades.Importing;

/// <summary>Files to import into one account. They are sent again to save them, so the server never trusts a preview.</summary>
public sealed record ImportRequest(Guid AccountId, IReadOnlyList<ImportFile> Files, IReadOnlyList<CompanyChoice>? Companies = null);

/// <summary>The content is base64 in JSON, not a form upload (docs/architecture.md#authentication).</summary>
public sealed record ImportFile(string Name, byte[] Content);

/// <summary>The user's answer for a name in the file: a saved company, or a new one.</summary>
public sealed record CompanyChoice(string Name, Guid? SecurityId = null, string? NewName = null, string? QuoteCurrency = null);

public sealed class ImportRequestValidator : AbstractValidator<ImportRequest>
{
    private const int MaxFiles = 20;
    private const int MaxFileBytes = 1_000_000;

    public ImportRequestValidator()
    {
        RuleFor(request => request.Files).NotEmpty()
            .Must(files => files is null || files.Count <= MaxFiles).WithMessage($"Import up to {MaxFiles} files at a time.");
        RuleForEach(request => request.Files).ChildRules(file =>
        {
            file.RuleFor(item => item.Name).NotEmpty().MaximumLength(260);
            file.RuleFor(item => item.Content).NotEmpty()
                .Must(content => content is null || content.Length <= MaxFileBytes).WithMessage("A file can be up to 1 MB.");
        });
        RuleForEach(request => request.Companies).ChildRules(company =>
        {
            company.RuleFor(item => item.NewName).NotEmpty().MaximumLength(200).When(item => item.SecurityId is null);
            company.RuleFor(item => item.QuoteCurrency).NotEmpty().Matches("^[A-Z]{3}$").When(item => item.SecurityId is null);
        });
    }
}
