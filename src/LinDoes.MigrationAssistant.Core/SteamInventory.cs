using System.Runtime.Versioning;
using Microsoft.Win32;

namespace LinDoes.MigrationAssistant.Core;

public sealed record SteamInventory(
    string Source,
    SteamClientInventory Client,
    IReadOnlyList<SteamLibraryInventory> Libraries,
    IReadOnlyList<string> Warnings);

public sealed record SteamClientInventory(
    bool Detected,
    string? InstallDriveLetter);

public sealed record SteamLibraryInventory(
    int LibraryIndex,
    bool IsPrimary,
    string? DriveLetter,
    IReadOnlyList<SteamAppInventory> Apps);

public sealed record SteamAppInventory(
    uint AppId,
    string? Name,
    ulong? SizeOnDiskBytes,
    bool? ContentPresent);

public interface ISteamInventoryProvider
{
    SteamInventory Collect();
}

public interface ISteamInstallationSource
{
    string? GetInstallPath();
}

[SupportedOSPlatform("windows")]
public sealed class RegistrySteamInstallationSource : ISteamInstallationSource
{
    public string? GetInstallPath()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows Steam inventory requires Windows registry access.");
        }

        return ReadInstallPath(Registry.CurrentUser, @"Software\Valve\Steam")
            ?? ReadInstallPath(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam")
            ?? ReadInstallPath(Registry.LocalMachine, @"SOFTWARE\Valve\Steam");
    }

    private static string? ReadInstallPath(RegistryKey root, string subKeyName)
    {
        using RegistryKey? key = root.OpenSubKey(subKeyName, writable: false);
        return NormalizeRegistryString(key?.GetValue("SteamPath") as string)
            ?? NormalizeRegistryString(key?.GetValue("InstallPath") as string);
    }

    private static string? NormalizeRegistryString(string? value)
    {
        string? trimmed = value?.Trim();
        return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
    }
}
