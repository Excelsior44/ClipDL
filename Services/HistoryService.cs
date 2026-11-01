using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text.Json;
using ClipDL.Models;

namespace ClipDL.Services;

public sealed class HistoryService
{
    private readonly string _historyPath = Path.Combine(ApplicationPaths.DataDirectory, "ClipDL.history.json");
    private readonly SemaphoreSlim _saveLock = new(1, 1);

    public ObservableCollection<HistoryEntry> Entries { get; }
    public string? LastLoadError { get; private set; }

    public HistoryService()
    {
        Entries = new ObservableCollection<HistoryEntry>(Load().OrderByDescending(entry => entry.CompletedAtUtc));
    }

    public async Task AddAsync(HistoryEntry entry)
    {
        Entries.Insert(0, entry);
        try
        {
            await SaveAsync();
        }
        catch
        {
            Entries.Remove(entry);
            throw;
        }
    }

    public async Task RemoveAsync(HistoryEntry entry)
    {
        var index = Entries.IndexOf(entry);
        if (index < 0) return;
        Entries.RemoveAt(index);
        try
        {
            await SaveAsync();
        }
        catch
        {
            Entries.Insert(index, entry);
            throw;
        }
    }

    public async Task ClearAsync()
    {
        var previous = Entries.ToList();
        Entries.Clear();
        try
        {
            await SaveAsync();
        }
        catch
        {
            foreach (var entry in previous) Entries.Add(entry);
            throw;
        }
    }

    public static bool TryOpenFile(HistoryEntry entry)
    {
        if (!File.Exists(entry.OutputPath)) return false;
        Process.Start(new ProcessStartInfo { FileName = entry.OutputPath, UseShellExecute = true });
        return true;
    }

    public static bool TryOpenContainingFolder(HistoryEntry entry)
    {
        var directory = Path.GetDirectoryName(entry.OutputPath);
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory)) return false;
        Process.Start(new ProcessStartInfo { FileName = directory, UseShellExecute = true });
        return true;
    }

    private async Task SaveAsync()
    {
        await _saveLock.WaitAsync();
        try { await PortableJson.WriteAtomicAsync(_historyPath, Entries.ToList()); }
        finally { _saveLock.Release(); }
    }

    private IReadOnlyList<HistoryEntry> Load()
    {
        if (!File.Exists(_historyPath)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<HistoryEntry>>(File.ReadAllText(_historyPath), PortableJson.Options) ?? [];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            LastLoadError = exception.ToString();
            return [];
        }
    }
}
