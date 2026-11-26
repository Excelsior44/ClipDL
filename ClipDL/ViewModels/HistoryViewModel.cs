using System.Collections.ObjectModel;
using System.Collections.Specialized;
using ClipDL.Models;
using ClipDL.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClipDL.ViewModels;

public partial class HistoryViewModel : ViewModelBase
{
    private readonly HistoryService _historyService;

    public ObservableCollection<HistoryEntry> Entries => _historyService.Entries;
    public bool HasEntries => Entries.Count > 0;
    public bool IsEmpty => !HasEntries;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActionMessage))]
    public partial string? ActionMessage { get; private set; }
    public bool HasActionMessage => !string.IsNullOrWhiteSpace(ActionMessage);

    public HistoryViewModel(HistoryService historyService)
    {
        _historyService = historyService;
        Entries.CollectionChanged += OnEntriesChanged;
    }

    [RelayCommand]
    private void OpenFile(HistoryEntry? entry)
    {
        if (entry is null) return;
        try
        {
            ActionMessage = HistoryService.TryOpenFile(entry) ? null : "This downloaded file has been moved or deleted.";
        }
        catch (Exception)
        {
            ActionMessage = "ClipDL could not open this file.";
        }
    }

    [RelayCommand]
    private void OpenFolder(HistoryEntry? entry)
    {
        if (entry is null) return;
        try
        {
            ActionMessage = HistoryService.TryOpenContainingFolder(entry) ? null : "The containing folder is no longer available.";
        }
        catch (Exception)
        {
            ActionMessage = "ClipDL could not open this folder.";
        }
    }

    [RelayCommand]
    private async Task RemoveAsync(HistoryEntry? entry)
    {
        if (entry is null) return;
        try
        {
            await _historyService.RemoveAsync(entry);
            ActionMessage = null;
        }
        catch (Exception)
        {
            ActionMessage = "ClipDL could not update history.";
        }
    }

    [RelayCommand]
    private async Task ClearAsync()
    {
        try
        {
            await _historyService.ClearAsync();
            ActionMessage = null;
        }
        catch (Exception)
        {
            ActionMessage = "ClipDL could not clear history.";
        }
    }

    private void OnEntriesChanged(object? sender, NotifyCollectionChangedEventArgs eventArgs)
    {
        OnPropertyChanged(nameof(HasEntries));
        OnPropertyChanged(nameof(IsEmpty));
    }
}
