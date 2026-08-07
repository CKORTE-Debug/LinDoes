namespace LinDoes.MigrationAssistant.Application;

public sealed class ReportScanCoordinator
{
    private readonly SemaphoreSlim scanGate = new(1, 1);

    public async Task<T> RunAsync<T>(Func<Task<T>> scan)
    {
        ArgumentNullException.ThrowIfNull(scan);
        await scanGate.WaitAsync();
        try
        {
            return await scan();
        }
        finally
        {
            scanGate.Release();
        }
    }
}
