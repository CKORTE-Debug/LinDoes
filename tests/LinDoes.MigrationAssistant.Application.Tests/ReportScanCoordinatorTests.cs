using LinDoes.MigrationAssistant.Application;
using Xunit;

namespace LinDoes.MigrationAssistant.Application.Tests;

public sealed class ReportScanCoordinatorTests
{
    [Fact]
    public async Task RunAsync_SerializesProviderWorkWithoutBlockingTheCaller()
    {
        ReportScanCoordinator coordinator = new();
        TaskCompletionSource firstStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource releaseFirst = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource secondStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);

        Task<int> first = coordinator.RunAsync(async () =>
        {
            firstStarted.SetResult();
            await releaseFirst.Task;
            return 1;
        });
        await firstStarted.Task;

        Task<int> second = coordinator.RunAsync(() =>
        {
            secondStarted.SetResult();
            return Task.FromResult(2);
        });

        Assert.False(secondStarted.Task.IsCompleted);
        Assert.False(second.IsCompleted);
        releaseFirst.SetResult();

        Assert.Equal(1, await first);
        Assert.Equal(2, await second);
        Assert.True(secondStarted.Task.IsCompletedSuccessfully);
    }
}
