using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.WindowsNative.Tests;

public sealed class WindowsNativeReadinessProviderTests
{
    [WindowsOnlyFact]
    public void FirmwareProvider_CanCollectOrReportUnavailableWithoutElevation()
    {
        NativeWindowsFirmwareReadinessSource source = new();

        bool firmwareTypeReadable = source.TryGetFirmwareType(out WindowsFirmwareType firmwareType);
        _ = source.TryGetSecureBootEnabled(out _);

        Assert.True(firmwareTypeReadable || firmwareType == WindowsFirmwareType.Unknown);
    }

    [WindowsOnlyFact]
    public void StorageProvider_CanCollectOrReportUnavailableWithoutElevation()
    {
        WindowsStorageReadinessResult result = new CimWindowsStorageReadinessSource().Collect();

        Assert.False(result.LayoutUnavailable && result.LayoutIncomplete);
        Assert.NotNull(result.Disks);
        foreach (WindowsReadinessDisk disk in result.Disks)
        {
            Assert.NotNull(disk.Partitions);
        }
    }

    [WindowsOnlyFact]
    public void BitLockerProvider_CanCollectOrReportUnavailableWithoutElevation()
    {
        WindowsBitLockerReadinessResult result = new WmiWindowsBitLockerReadinessSource().Collect();

        Assert.False(result.QueryUnavailable && result.QueryIncomplete);
        Assert.NotNull(result.Volumes);
    }

    [WindowsOnlyFact]
    public void CompositeReadinessProvider_CanCollectNativeReadinessWithoutSystemChanges()
    {
        ReadinessInventory inventory = new WindowsReadinessInventoryProvider().Collect();

        Assert.Equal(WindowsReadinessInventoryProvider.StableSource, inventory.Source);
        Assert.NotNull(inventory.Firmware);
        Assert.NotNull(inventory.Disks);
        Assert.NotNull(inventory.BitLocker.Volumes);
        Assert.NotNull(inventory.Warnings);
    }
}

internal sealed class WindowsOnlyFactAttribute : FactAttribute
{
    public WindowsOnlyFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip = "Windows native-provider integration tests require Windows.";
        }
    }
}
