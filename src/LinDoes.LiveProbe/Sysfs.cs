namespace LinDoes.LiveProbe;

/// <summary>
/// Read-only view of the Linux pseudo file systems. Paths are relative to the file-system root
/// (for example <c>sys/bus/pci/devices</c>). Implementations must never write.
/// </summary>
public interface ISysfs
{
    bool DirectoryExists(string relativePath);

    IReadOnlyList<string> ListDirectory(string relativePath);

    string? ReadText(string relativePath);

    /// <summary>Returns the last path segment of a symbolic link target, or null when the path is not a readable link.</summary>
    string? ReadLinkName(string relativePath);
}

public sealed class FileSystemSysfs : ISysfs
{
    private readonly string root;

    public FileSystemSysfs(string root = "/")
    {
        this.root = root ?? throw new ArgumentNullException(nameof(root));
    }

    public bool DirectoryExists(string relativePath) => Directory.Exists(Full(relativePath));

    public IReadOnlyList<string> ListDirectory(string relativePath)
    {
        try
        {
            return Directory.EnumerateFileSystemEntries(Full(relativePath))
                .Select(Path.GetFileName)
                .Where(static name => !string.IsNullOrEmpty(name))
                .Select(static name => name!)
                .Order(StringComparer.Ordinal)
                .ToArray();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    public string? ReadText(string relativePath)
    {
        try
        {
            string full = Full(relativePath);
            return File.Exists(full) ? File.ReadAllText(full).Trim() : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public string? ReadLinkName(string relativePath)
    {
        try
        {
            string? target = new FileInfo(Full(relativePath)).LinkTarget;
            return string.IsNullOrEmpty(target) ? null : Path.GetFileName(target.TrimEnd('/'));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private string Full(string relativePath) => Path.Combine(root, relativePath);
}
