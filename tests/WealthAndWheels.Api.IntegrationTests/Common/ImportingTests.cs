using FluentValidation;
using WealthAndWheels.Api.Common.Importing;

namespace WealthAndWheels.Api.IntegrationTests.Common;

/// <summary>The import rules that every module shares.</summary>
public sealed class ImportingTests
{
    [Fact]
    public void RepeatCounter_FindsOneNewRow_WhenOneOfTwoIdenticalRowsIsSaved()
    {
        var repeats = new RepeatCounter(new Dictionary<string, int> { ["same"] = 1 });

        repeats.IsAlreadySaved("same").ShouldBeTrue();
        repeats.IsAlreadySaved("same").ShouldBeFalse();
        repeats.IsAlreadySaved("other").ShouldBeFalse();
    }

    [Fact]
    public void RepeatCounter_FindsAnOverlapBetweenTwoFiles()
    {
        var repeats = new RepeatCounter(new Dictionary<string, int>());
        repeats.IsAlreadySaved("same").ShouldBeFalse();
        repeats.IsAlreadySaved("same").ShouldBeFalse();
        repeats.EndFile();

        repeats.IsAlreadySaved("same").ShouldBeTrue();
        repeats.IsAlreadySaved("same").ShouldBeTrue();
        repeats.IsAlreadySaved("same").ShouldBeFalse();
    }

    [Fact]
    public void ImportGap_IsFound_OnlyWhenNoFileCoversTheDates()
    {
        // The second file is inside the first, the third starts on its last day, and the fourth starts too late.
        var gaps = ImportGap.Find([(Day(1), Day(10)), (Day(2), Day(5)), (Day(10), Day(15)), (Day(17), Day(20))]);

        gaps.ShouldBe([new ImportGap(Day(15), Day(17))]);
        ImportGap.Find([(Day(1), Day(15)), (Day(17), Day(20))], allowedDays: 2).ShouldBeEmpty();
    }

    [Fact]
    public void AreImportFiles_SaysWhichFileIsWrong()
    {
        var good = new ImportFile("good.csv", [1]);

        GetErrors([good]).ShouldBeEmpty();
        GetErrors([good, new ImportFile("big.csv", new byte[1_000_001])]).ShouldBe(["Files[1].Content"]);
        GetErrors([good, new ImportFile("", [])]).ShouldBe(["Files[1].Name", "Files[1].Content"]);
        GetErrors([]).ShouldBe(["Files"]);
        GetErrors(null!).ShouldBe(["Files"]);
        GetErrors([.. Enumerable.Repeat(good, 21)]).ShouldBe(["Files"]);
    }

    private static IEnumerable<string> GetErrors(IReadOnlyList<ImportFile> files)
    {
        var validator = new InlineValidator<FilesRequest>();
        validator.RuleFor(request => request.Files).AreImportFiles();
        return validator.Validate(new FilesRequest(files)).Errors.Select(error => error.PropertyName);
    }

    private sealed record FilesRequest(IReadOnlyList<ImportFile> Files);

    private static DateOnly Day(int day) => new(2025, 1, day);
}
