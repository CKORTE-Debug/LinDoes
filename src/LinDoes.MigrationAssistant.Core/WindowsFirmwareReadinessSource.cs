using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace LinDoes.MigrationAssistant.Core;

internal enum WindowsFirmwareType : uint
{
    Unknown = 0,
    Bios = 1,
    Uefi = 2
}

internal interface IWindowsFirmwareReadinessSource
{
    bool TryGetFirmwareType(out WindowsFirmwareType firmwareType);

    bool TryGetSecureBootEnabled(out bool enabled);
}

internal sealed class NativeWindowsFirmwareReadinessSource : IWindowsFirmwareReadinessSource
{
    public bool TryGetFirmwareType(out WindowsFirmwareType firmwareType)
    {
        firmwareType = WindowsFirmwareType.Unknown;
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        try
        {
            return GetFirmwareType(out firmwareType);
        }
        catch (Win32Exception)
        {
            return false;
        }
    }

    public bool TryGetSecureBootEnabled(out bool enabled)
    {
        enabled = false;
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        try
        {
            using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State", writable: false);
            object? value = key?.GetValue("UEFISecureBootEnabled");
            return TryNormalizeSecureBootRegistryValue(value, out enabled);
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (System.Security.SecurityException)
        {
            return false;
        }
    }

    internal static bool TryNormalizeSecureBootRegistryValue(object? value, out bool enabled)
    {
        enabled = false;
        if (value is not int intValue)
        {
            return false;
        }

        if (intValue == 0)
        {
            return true;
        }

        if (intValue == 1)
        {
            enabled = true;
            return true;
        }

        return false;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetFirmwareType(out WindowsFirmwareType firmwareType);
}

