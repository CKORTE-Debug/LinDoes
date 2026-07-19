using System.Globalization;
using System.Management;

namespace LinDoes.MigrationAssistant.Core;

internal sealed record WindowsReadinessDisk(uint? DiskNumber, ulong? SizeBytes, ushort? PartitionStyle, bool? IsBoot, bool? IsSystem, bool? IsOffline, bool? IsReadOnly, IReadOnlyList<WindowsReadinessPartition> Partitions);
internal sealed record WindowsReadinessPartition(uint PartitionNumber, ulong OffsetBytes, ulong SizeBytes, string? DriveLetter, bool? IsBoot, bool? IsSystem, string? GptType, uint? MbrType);
internal sealed record WindowsStorageReadinessResult(IReadOnlyList<WindowsReadinessDisk> Disks, bool LayoutUnavailable, bool LayoutIncomplete)
{
    public static WindowsStorageReadinessResult Success(IReadOnlyList<WindowsReadinessDisk> disks) => new(disks, false, false);
    public static WindowsStorageReadinessResult Unavailable() => new(Array.Empty<WindowsReadinessDisk>(), true, false);
    public static WindowsStorageReadinessResult Incomplete(IReadOnlyList<WindowsReadinessDisk> disks) => new(disks, false, true);
}

internal sealed record WindowsPartitionReadinessResult(IReadOnlyList<WindowsReadinessPartition> Partitions, bool LayoutIncomplete);

internal interface IWindowsStorageReadinessSource
{
    WindowsStorageReadinessResult Collect();
}

internal sealed class CimWindowsStorageReadinessSource : IWindowsStorageReadinessSource
{
    public WindowsStorageReadinessResult Collect()
    {
        if (!OperatingSystem.IsWindows())
        {
            return WindowsStorageReadinessResult.Unavailable();
        }

        List<WindowsReadinessDisk> disks = [];
        bool incomplete = false;

        try
        {
            using ManagementObjectSearcher diskSearcher = new(@"root\Microsoft\Windows\Storage", "SELECT Number, Size, PartitionStyle, IsBoot, IsSystem, IsOffline, IsReadOnly FROM MSFT_Disk");
            using ManagementObjectCollection diskObjects = diskSearcher.Get();
            foreach (ManagementObject disk in diskObjects.Cast<ManagementObject>())
            {
                try
                {
                    uint? number = TryReadDiskNumber(disk, ref incomplete);
                    WindowsPartitionReadinessResult partitions = number is null
                        ? new WindowsPartitionReadinessResult(Array.Empty<WindowsReadinessPartition>(), true)
                        : QueryPartitions(number.Value);
                    disks.Add(new WindowsReadinessDisk(
                        number,
                        ToNullableUInt64(disk["Size"]),
                        ToNullableUInt16(disk["PartitionStyle"]),
                        ToNullableBoolean(disk["IsBoot"]),
                        ToNullableBoolean(disk["IsSystem"]),
                        ToNullableBoolean(disk["IsOffline"]),
                        ToNullableBoolean(disk["IsReadOnly"]),
                        partitions.Partitions));
                    incomplete |= partitions.LayoutIncomplete;
                }
                catch (ManagementException)
                {
                    incomplete = true;
                }
                catch (InvalidCastException)
                {
                    incomplete = true;
                }
                catch (FormatException)
                {
                    incomplete = true;
                }
                catch (OverflowException)
                {
                    incomplete = true;
                }
                finally
                {
                    disk.Dispose();
                }
            }

            return CreateStorageResult(disks, incomplete);
        }
        catch (ManagementException)
        {
            return CreateStorageResult(disks, incomplete: true);
        }
        catch (UnauthorizedAccessException)
        {
            return CreateStorageResult(disks, incomplete: true);
        }
    }

    private static uint? TryReadDiskNumber(ManagementObject disk, ref bool incomplete)
    {
        try
        {
            return ToNullableUInt32(disk["Number"]);
        }
        catch (ManagementException)
        {
            incomplete = true;
            return null;
        }
        catch (InvalidCastException)
        {
            incomplete = true;
            return null;
        }
        catch (FormatException)
        {
            incomplete = true;
            return null;
        }
        catch (OverflowException)
        {
            incomplete = true;
            return null;
        }
    }

    internal static WindowsStorageReadinessResult CreateStorageResult(IReadOnlyList<WindowsReadinessDisk> disks, bool incomplete)
    {
        if (disks.Count == 0)
        {
            return incomplete ? WindowsStorageReadinessResult.Unavailable() : WindowsStorageReadinessResult.Success(disks);
        }

        return incomplete ? WindowsStorageReadinessResult.Incomplete(disks) : WindowsStorageReadinessResult.Success(disks);
    }

    private static WindowsPartitionReadinessResult QueryPartitions(uint diskNumber)
    {
        string query = string.Create(CultureInfo.InvariantCulture, $"SELECT PartitionNumber, Offset, Size, DriveLetter, IsBoot, IsSystem, GptType, MbrType FROM MSFT_Partition WHERE DiskNumber = {diskNumber}");
        List<WindowsReadinessPartition> partitions = [];
        bool incomplete = false;

        try
        {
            using ManagementObjectSearcher partitionSearcher = new(@"root\Microsoft\Windows\Storage", query);
            using ManagementObjectCollection partitionObjects = partitionSearcher.Get();
            foreach (ManagementObject partition in partitionObjects.Cast<ManagementObject>())
            {
                try
                {
                    partitions.Add(new WindowsReadinessPartition(
                        Convert.ToUInt32(partition["PartitionNumber"], CultureInfo.InvariantCulture),
                        Convert.ToUInt64(partition["Offset"], CultureInfo.InvariantCulture),
                        Convert.ToUInt64(partition["Size"], CultureInfo.InvariantCulture),
                        partition["DriveLetter"]?.ToString(),
                        ToNullableBoolean(partition["IsBoot"]),
                        ToNullableBoolean(partition["IsSystem"]),
                        partition["GptType"]?.ToString(),
                        ToNullableUInt32(partition["MbrType"])));
                }
                catch (ManagementException)
                {
                    incomplete = true;
                }
                catch (InvalidCastException)
                {
                    incomplete = true;
                }
                catch (FormatException)
                {
                    incomplete = true;
                }
                catch (OverflowException)
                {
                    incomplete = true;
                }
                finally
                {
                    partition.Dispose();
                }
            }
        }
        catch (ManagementException)
        {
            incomplete = true;
        }
        catch (UnauthorizedAccessException)
        {
            incomplete = true;
        }

        return new WindowsPartitionReadinessResult(partitions, incomplete);
    }

    private static bool? ToNullableBoolean(object? value) => value is null ? null : Convert.ToBoolean(value, CultureInfo.InvariantCulture);
    private static ulong? ToNullableUInt64(object? value) => value is null ? null : Convert.ToUInt64(value, CultureInfo.InvariantCulture);
    private static uint? ToNullableUInt32(object? value) => value is null ? null : Convert.ToUInt32(value, CultureInfo.InvariantCulture);
    private static ushort? ToNullableUInt16(object? value) => value is null ? null : Convert.ToUInt16(value, CultureInfo.InvariantCulture);
}


