namespace WealthAndWheels.Api.Features.Expenses;

/// <summary>
/// Imports and changes of shop rules or categories run one at a time. Two at once would miss what the other saves:
/// a payment would count twice, or keep the category of an old rule.
/// </summary>
public static class PaymentLock
{
    private static readonly SemaphoreSlim _oneAtATime = new(1, 1);

    /// <summary>Waits for its turn. Dispose the result to let the next one in.</summary>
    public static async Task<IDisposable> EnterAsync(CancellationToken cancellationToken)
    {
        await _oneAtATime.WaitAsync(cancellationToken);
        return new Turn();
    }

    private sealed class Turn : IDisposable
    {
        public void Dispose() => _oneAtATime.Release();
    }
}
