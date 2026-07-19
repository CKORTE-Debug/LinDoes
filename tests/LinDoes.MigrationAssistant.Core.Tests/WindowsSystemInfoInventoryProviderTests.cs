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
        FakeWindowsGpuAdapterSource gpuSource = new([HardwareGpu()]);

        SystemInfoInventory inventory = new WindowsSystemInfoInventoryProvider(source, gpuSource).Collect();

        Assert.Equal(WindowsSystemInfoInventoryProvider.StableSource, inventory.Source);
        Assert.Equal("x64", inventory.Cpu.Architecture);
        Assert.Equal(16u, inventory.Cpu.LogicalProcessorCount);
        Assert.Equal("Test CPU", inventory.Cpu.DisplayName);
        Assert.Equal(8_192ul, inventory.Memory.InstalledPhysicalBytes);
        Assert.Equal(7_000ul, inventory.Memory.TotalPhysicalBytes);
        GpuInfo gpu = Assert.Single(inventory.Gpus);
        Assert.Equal("Test GPU", gpu.Description);
        Assert.Equal("10DE", gpu.VendorId);
        Assert.Equal("0001", gpu.DeviceId);
        Assert.Equal("1234ABCD", gpu.SubsystemId);
        Assert.Equal(7u, gpu.Revision);
        Assert.Equal("0000000100000002", gpu.AdapterLuid);
        Assert.False(gpu.IsSoftware);
        Assert.Equal(123ul, gpu.DedicatedVideoMemoryBytes);
        Assert.Equal(456ul, gpu.SharedSystemMemoryBytes);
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


    [Fact]
    public void Collect_TrimsGpuDescriptionAndFormatsCanonicalIds()
    {
        SystemInfoInventory inventory = new WindowsSystemInfoInventoryProvider(CompleteSource(), new FakeWindowsGpuAdapterSource(new[]
        {
            new WindowsGpuAdapter("  Adapter  ", 0x8086, 0x9, 0xABC, 42, 0xABC, false, 11, 22)
        })).Collect();

        GpuInfo gpu = Assert.Single(inventory.Gpus);
        Assert.Equal("Adapter", gpu.Description);
        Assert.Equal("8086", gpu.VendorId);
        Assert.Equal("0009", gpu.DeviceId);
        Assert.Equal("00000ABC", gpu.SubsystemId);
        Assert.Equal(42u, gpu.Revision);
        Assert.Equal("0000000000000ABC", gpu.AdapterLuid);
    }

    [Fact]
    public void Collect_ReturnsHardwareAndSoftwareAdapters()
    {
        SystemInfoInventory inventory = new WindowsSystemInfoInventoryProvider(CompleteSource(), new FakeWindowsGpuAdapterSource(new[]
        {
            SoftwareGpu(),
            HardwareGpu()
        })).Collect();

        Assert.Equal(2, inventory.Gpus.Count);
        Assert.False(inventory.Gpus[0].IsSoftware);
        Assert.True(inventory.Gpus[1].IsSoftware);
    }

    [Fact]
    public void Collect_OrdersGpuAdaptersDeterministicallyForReversedInput()
    {
        WindowsGpuAdapter[] adapters = [SoftwareGpu(), HardwareGpu(), AnotherHardwareGpu()];

        SystemInfoInventory first = new WindowsSystemInfoInventoryProvider(CompleteSource(), new FakeWindowsGpuAdapterSource(adapters)).Collect();
        SystemInfoInventory second = new WindowsSystemInfoInventoryProvider(CompleteSource(), new FakeWindowsGpuAdapterSource(adapters.Reverse().ToArray())).Collect();

        Assert.Equal(first.Gpus, second.Gpus);
    }

    [Fact]
    public void Collect_PreservesCpuAndMemoryWhenGpuEnumerationFails()
    {
        SystemInfoInventory inventory = new WindowsSystemInfoInventoryProvider(CompleteSource(), FakeWindowsGpuAdapterSource.Unavailable()).Collect();

        Assert.Equal("x64", inventory.Cpu.Architecture);
        Assert.Equal(4_096ul, inventory.Memory.TotalPhysicalBytes);
        Assert.Empty(inventory.Gpus);
        Assert.Contains("gpu.enumeration_unavailable", inventory.Warnings);
    }

    [Fact]
    public void Collect_PreservesSuccessfulAdaptersWhenGpuEnumerationIsPartial()
    {
        SystemInfoInventory inventory = new WindowsSystemInfoInventoryProvider(CompleteSource(), FakeWindowsGpuAdapterSource.Incomplete([HardwareGpu()])).Collect();

        Assert.Single(inventory.Gpus);
        Assert.Contains("gpu.enumeration_incomplete", inventory.Warnings);
        Assert.DoesNotContain("gpu.enumeration_unavailable", inventory.Warnings);
    }

    [Fact]
    public void Collect_ReturnsEmptyGpusWithoutWarningWhenEnumerationSucceedsWithZeroAdapters()
    {
        SystemInfoInventory inventory = new WindowsSystemInfoInventoryProvider(CompleteSource(), new FakeWindowsGpuAdapterSource([])).Collect();

        Assert.Empty(inventory.Gpus);
        Assert.DoesNotContain("gpu.enumeration_unavailable", inventory.Warnings);
        Assert.DoesNotContain("gpu.enumeration_incomplete", inventory.Warnings);
    }

    private static FakeWindowsSystemInfoSource CompleteSource() => new()
    {
        Architecture = 9,
        LogicalProcessorCount = 8,
        ProcessorDisplayName = "Test CPU",
        InstalledMemoryKilobytes = 2,
        TotalPhysicalMemoryBytes = 4_096
    };

    private static WindowsGpuAdapter HardwareGpu() => new("  Test GPU  ", 0x10DE, 0x1, 0x1234ABCD, 7, 0x0000000100000002, false, 123, 456);

    private static WindowsGpuAdapter AnotherHardwareGpu() => new("Other GPU", 0x1002, 0x2, 0x00000001, 1, 0x0000000000000001, false, 789, 101);

    private static WindowsGpuAdapter SoftwareGpu() => new("Software Adapter", 0x1414, 0x8, 0, 0, 0x0000000000000003, true, 0, 64);

    private sealed class FakeWindowsGpuAdapterSource : IWindowsGpuAdapterSource
    {
        private readonly WindowsGpuAdapterEnumerationResult result;

        public FakeWindowsGpuAdapterSource(IReadOnlyList<WindowsGpuAdapter> adapters)
            : this(WindowsGpuAdapterEnumerationResult.Success(adapters))
        {
        }

        private FakeWindowsGpuAdapterSource(WindowsGpuAdapterEnumerationResult result)
        {
            this.result = result;
        }

        public static FakeWindowsGpuAdapterSource Unavailable() => new(WindowsGpuAdapterEnumerationResult.Unavailable());

        public static FakeWindowsGpuAdapterSource Incomplete(IReadOnlyList<WindowsGpuAdapter> adapters) => new(WindowsGpuAdapterEnumerationResult.Incomplete(adapters));

        public WindowsGpuAdapterEnumerationResult EnumerateAdapters() => result;
    }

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
