using System.Runtime.InteropServices;
using System.Text.Json;
using ClipDL.Models;

namespace ClipDL.Services;

public sealed class SettingsService
{
    private readonly string _settingsPath = Path.Combine(ApplicationPaths.DataDirectory, "ClipDL.settings.json");
    private readonly SemaphoreSlim _saveLock = new(1, 1);

    public AppSettings Current { get; private set; }
    public string? LastLoadError { get; private set; }

    public SettingsService()
    {
        Current = Load();
    }

    public async Task SaveAsync(CancellationToken cancellationToken = default)
    {
        await _saveLock.WaitAsync(cancellationToken);
        try { await PortableJson.WriteAtomicAsync(_settingsPath, Current, cancellationToken); }
        finally { _saveLock.Release(); }
    }

    public async Task UpdateDownloadDirectoryAsync(string directory, CancellationToken cancellationToken = default)
    {
        var normalized = Path.GetFullPath(directory);
        var previous = Current.DownloadDirectory;
        Current.DownloadDirectory = normalized;
        try { await SaveAsync(cancellationToken); }
        catch { Current.DownloadDirectory = previous; throw; }
    }

    public async Task UpdateOpenFolderAfterDownloadAsync(bool value, CancellationToken cancellationToken = default)
    {
        var previous = Current.OpenFolderAfterDownload;
        Current.OpenFolderAfterDownload = value;
        try { await SaveAsync(cancellationToken); }
        catch { Current.OpenFolderAfterDownload = previous; throw; }
    }

    public bool TryValidateDownloadDirectory(string directory, out string? error)
    {
        error = null;
        try
        {
            if (string.IsNullOrWhiteSpace(directory) || !Path.IsPathFullyQualified(directory) || !Directory.Exists(directory))
            {
                error = "The download folder is unavailable. Choose another folder in Settings.";
                return false;
            }

            var probePath = Path.Combine(directory, $".clipdl-write-{Guid.NewGuid():N}.tmp");
            try
            {
                using var probe = new FileStream(
                    probePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1,
                    FileOptions.DeleteOnClose | FileOptions.WriteThrough);
            }
            finally
            {
                if (File.Exists(probePath)) File.Delete(probePath);
            }
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            LastLoadError = exception.ToString();
            error = "The download folder is unavailable or cannot be written to. Choose another folder in Settings.";
            return false;
        }
    }

    private AppSettings Load()
    {
        var defaults = CreateDefaults();
        if (!File.Exists(_settingsPath)) return defaults;

        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_settingsPath), PortableJson.Options);
            if (settings is null || !TryValidateConfiguredPath(settings.DownloadDirectory))
            {
                LastLoadError = "The stored download directory was invalid or unavailable.";
                return defaults;
            }
            return settings;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            LastLoadError = exception.ToString();
            return defaults;
        }
    }

    private static AppSettings CreateDefaults() => new()
    {
        DownloadDirectory = WindowsKnownFolders.GetDownloadsPath(),
        OpenFolderAfterDownload = false,
    };

    private static bool TryValidateConfiguredPath(string? path)
    {
        try { return !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path) && Directory.Exists(path); }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException) { return false; }
    }
}

internal static class WindowsKnownFolders
{
    private static readonly Guid DownloadsFolderId = new("374DE290-123F-4565-9164-39C4925E467B");

    public static string GetDownloadsPath()
    {
        if (OperatingSystem.IsWindows() && SHGetKnownFolderPath(DownloadsFolderId, 0, nint.Zero, out var pathPointer) == 0)
        {
            try
            {
                var path = Marshal.PtrToStringUni(pathPointer);
                if (!string.IsNullOrWhiteSpace(path)) return path;
            }
            finally
            {
                Marshal.FreeCoTaskMem(pathPointer);
            }
        }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    }

    [DllImport("shell32.dll")]
    private static extern int SHGetKnownFolderPath(
        [MarshalAs(UnmanagedType.LPStruct)] Guid rfid,
        uint flags,
        nint token,
        out nint path);
}
