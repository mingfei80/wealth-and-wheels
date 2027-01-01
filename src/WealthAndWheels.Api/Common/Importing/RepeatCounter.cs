namespace WealthAndWheels.Api.Common.Importing;

/// <summary>
/// Finds rows that are already saved, for rows without a reference. Two genuine rows can be identical, so they are
/// counted: if one of two is saved, one is new.
/// </summary>
/// <param name="saved">How many rows are saved for each hash.</param>
public sealed class RepeatCounter(IReadOnlyDictionary<string, int> saved)
{
    private readonly Dictionary<string, int> _saved = new(saved);
    private readonly Dictionary<string, int> _inFile = [];

    /// <summary>Call this once for each row of a file.</summary>
    public bool IsAlreadySaved(string rowHash)
    {
        var count = _inFile[rowHash] = _inFile.GetValueOrDefault(rowHash) + 1;
        return count <= _saved.GetValueOrDefault(rowHash);
    }

    /// <summary>The next file sees this file's rows as saved, so an overlap between two files isn't imported twice.</summary>
    public void EndFile()
    {
        foreach (var (rowHash, count) in _inFile)
        {
            _saved[rowHash] = Math.Max(_saved.GetValueOrDefault(rowHash), count);
        }

        _inFile.Clear();
    }
}
