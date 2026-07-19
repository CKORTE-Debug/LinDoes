using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Core.Tests;

public sealed class WindowsSystemInfoInventoryProviderTests
{
    [Fact]
    public void Constructor_ThrowsPlatformNotSupportedExceptionOnNonWindows()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        PlatformNotSupportedException exception = Assert.Throws<PlatformNotSupportedException>(() => new WindowsSystemInfoInventoryProvider());

        Assert.Contains("Windows system-info inventory requires Windows native system APIs", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Collect_ReturnsCompleteSuccessfulInventory()
    {
        FakeWindowsSystemInfoSource source = new()
        {
            Architecture = 9,
            LogicalProcessorCount = 16,
            ProcessorDisplayName = "  Test CPU  ",
            InstalledMemoryKilobytes = 8,
            TotalPhysicalMemoryBytes = 7_000
        };

        SystemInfoInventory inventory = new WindowsSystemInfoInventoryProvider(source).Collect();

        Assert.Equal(WindowsSystemInfoInventoryProvider.StableSource, inventory.Source);
        Assert.Equal("x64", inventory.Cpu.Architecture);
        Assert.Equal(16u, inventory.Cpu.LogicalProcessorCount);
        Assert.Equal("Test CPU", inventory.Cpu.DisplayName);
        Assert.Equal(8_192ul, inventory.Memory.InstalledPhysicalBytes);
        Assert.Equal(7_000ul, inventory.Memory.TotalPhysicalBytes);
        Assert.Empty(inventory.Warnings);
    }

    [Theory]
    [InlineData(0, "x86")]
    [InlineData(5, "arm")]
    [InlineData(9, "x64")]
    [InlineData(12, "arm64")]
    public void CanonicalizeArchitecture_ReturnsDocumentedValues(ushort input, string expected)
    {
        Assert.Equal(expected, WindowsSystemInfoInventoryProvider.CanonicalizeArchitecture(input));
    }

    [Fact]
    public void CanonicalizeArchitecture_ReturnsUnknownForUnrecognizedArchitecture()
    {
        Assert.Equal("unknown", WindowsSystemInfoInventoryProvider.CanonicalizeArchitecture(65535));
    }

    [Fact]
    public void Collect_ReturnsNullDisplayNameWhenUnavailable()
    {
        FakeWindowsSystemInfoSource source = CompleteSource();
        source.ProcessorDisplayNameSucceeds = false;

        SystemInfoInventory inventory = new WindowsSystemInfoInventoryProvider(source).Collect();

        Assert.Null(inventory.Cpu.DisplayName);
        Assert.Contains("cpu.display_name_unavailable", inventory.Warnings);
    }

    [Fact]
    public void Collect_ReturnsNullInstalledMemoryWhenInstalledMemoryFailsButUsableMemorySucceeds()
    {
        FakeWindowsSystemInfoSource source = CompleteSource();
        source.InstalledMemorySucceeds = false;

        SystemInfoInventory inventory = new WindowsSystemInfoInventoryProvider(source).Collect();

        Assert.Null(inventory.Memory.InstalledPhysicalBytes);
        Assert.Equal(4_096ul, inventory.Memory.TotalPhysicalBytes);
        Assert.Contains("memory.installed_physical_bytes_unavailable", inventory.Warnings);
    }

    [Fact]
    public void Collect_ReturnsNullUsableMemoryWhenUsableMemoryFailsButInstalledMemorySucceeds()
    {
        FakeWindowsSystemInfoSource source = CompleteSource();
        source.TotalPhysicalMemorySucceeds = false;

        SystemInfoInventory inventory = new WindowsSystemInfoInventoryProvider(source).Collect();

        Assert.Equal(2_048ul, inventory.Memory.InstalledPhysicalBytes);
        Assert.Null(inventory.Memory.TotalPhysicalBytes);
        Assert.Contains("memory.total_physical_bytes_unavailable", inventory.Warnings);
    }

    [Fact]
    public void ConvertKilobytesToBytes_ConvertsInstalledMemoryKilobytesToBytes()
    {
        Assert.Equal(1_048_576ul, WindowsSystemInfoInventoryProvider.ConvertKilobytesToBytes(1_024));
    }

    [Fact]
    public void ConvertKilobytesToBytes_ReturnsNullWhenConversionWouldOverflow()
    {
        Assert.Null(WindowsSystemInfoInventoryProvider.ConvertKilobytesToBytes((ulong.MaxValue / 1_024) + 1));
    }

    [Fact]
    public void Collect_ReturnsDeterministicallyOrderedWarningsWhenMultipleFieldsFail()
    {
        FakeWindowsSystemInfoSource source = CompleteSource();
        source.TotalPhysicalMemorySucceeds = false;
        source.ArchitectureSucceeds = false;
        source.InstalledMemorySucceeds = false;
        source.ProcessorDisplayNameSucceeds = false;

        SystemInfoInventory inventory = new WindowsSystemInfoInventoryProvider(source).Collect();

        Assert.Equal(new[]
        {
            "cpu.architecture_unavailable",
            "cpu.display_name_unavailable",
            "memory.installed_physical_bytes_unavailable",
            "memory.total_physical_bytes_unavailable"
        }, inventory.Warnings);
    }

    private static FakeWindowsSystemInfoSource CompleteSource() => new()
    {
        Architecture = 9,
        LogicalProcessorCount = 8,
        ProcessorDisplayName = "Test CPU",
        InstalledMemoryKilobytes = 2,
        TotalPhysicalMemoryBytes = 4_096
    };

    private sealed class FakeWindowsSystemInfoSource : IWindowsSystemInfoSource
    {
        public bool ArchitectureSucceeds { get; set; } = true;
        public ushort Architecture { get; set; }
        public bool LogicalProcessorCountSucceeds { get; set; } = true;
        public uint LogicalProcessorCount { get; set; }
        public bool ProcessorDisplayNameSucceeds { get; set; } = true;
        public string? ProcessorDisplayName { get; set; }
        public bool InstalledMemorySucceeds { get; set; } = true;
        public ulong InstalledMemoryKilobytes { get; set; }
        public bool TotalPhysicalMemorySucceeds { get; set; } = true;
        public ulong TotalPhysicalMemoryBytes { get; set; }

        public bool TryGetNativeProcessorArchitecture(out ushort architecture)
        {
            architecture = Architecture;
            return ArchitectureSucceeds;
        }

        public bool TryGetActiveLogicalProcessorCount(out uint count)
        {
            count = LogicalProcessorCount;
            return LogicalProcessorCountSucceeds;
        }

        public bool TryGetProcessorDisplayName(out string? displayName)
        {
            displayName = ProcessorDisplayName;
            return ProcessorDisplayNameSucceeds;
        }

        public bool TryGetPhysicallyInstalledMemoryKilobytes(out ulong kilobytes)
        {
            kilobytes = InstalledMemoryKilobytes;
            return InstalledMemorySucceeds;
        }

        public bool TryGetTotalPhysicalMemoryBytes(out ulong bytes)
        {
            bytes = TotalPhysicalMemoryBytes;
            return TotalPhysicalMemorySucceeds;
        }
    }
}
