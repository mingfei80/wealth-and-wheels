using FluentValidation;

namespace WealthAndWheels.Api.Common.Importing;

/// <summary>
/// The content is base64 in JSON, not a form upload (docs/architecture.md#authentication). A downloaded file was last
/// modified on the day of the download.
/// </summary>
public sealed record ImportFile(string Name, byte[] Content, DateOnly? ModifiedDate = null)
{
    /// <summary>Reads the file. An error says which file it is about.</summary>
    public T Read<T>(Func<string, byte[], T> read)
    {
        try
        {
            return read(Name, Content);
        }
        catch (ImportFileException exception)
        {
            throw new ImportFileException($"{Name}: {exception.Message}");
        }
    }
}

/// <summary>A file can't be read or imported. The message is shown to the user.</summary>
public sealed class ImportFileException(string message) : Exception(message);

public static class ImportFileRules
{
    private const int MaxFiles = 20;
    private const int MaxFileBytes = 1_000_000;

    public static void AreImportFiles<T>(this IRuleBuilderInitial<T, IReadOnlyList<ImportFile>> rule) =>
        rule.NotEmpty()
            .Must(files => files is null || files.Count <= MaxFiles).WithMessage($"Import up to {MaxFiles} files at a time.")
            .ForEach(file => file.SetValidator(new ImportFileValidator()));

    private sealed class ImportFileValidator : AbstractValidator<ImportFile>
    {
        public ImportFileValidator()
        {
            RuleFor(file => file.Name).NotEmpty().MaximumLength(260);
            RuleFor(file => file.Content).NotEmpty()
                .Must(content => content is null || content.Length <= MaxFileBytes).WithMessage("A file can be up to 1 MB.");
        }
    }
}
