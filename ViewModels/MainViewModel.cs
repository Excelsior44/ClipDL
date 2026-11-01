using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ClipDL.Services;

namespace ClipDL.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public DownloadViewModel DownloadPage { get; }
    public HistoryViewModel HistoryPage { get; }
    public SettingsViewModel SettingsPage { get; }
    public HelpViewModel HelpPage { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDownloadSelected))]
    [NotifyPropertyChangedFor(nameof(IsHistorySelected))]
    [NotifyPropertyChangedFor(nameof(IsSettingsSelected))]
    [NotifyPropertyChangedFor(nameof(IsHelpSelected))]
    public partial ViewModelBase CurrentPage { get; private set; }

    public bool IsDownloadSelected => CurrentPage == DownloadPage;
    public bool IsHistorySelected => CurrentPage == HistoryPage;
    public bool IsSettingsSelected => CurrentPage == SettingsPage;
    public bool IsHelpSelected => CurrentPage == HelpPage;

    public MainViewModel(SettingsService settingsService, HistoryService historyService, ToolPaths toolPaths,
        OperationCoordinator operationCoordinator, ToolHealthService toolHealthService)
    {
        DownloadPage = new DownloadViewModel(settingsService, historyService, toolPaths, operationCoordinator);
        HistoryPage = new HistoryViewModel(historyService);
        SettingsPage = new SettingsViewModel(settingsService, toolPaths, toolHealthService,
            new YtDlpMaintenanceService(toolPaths, toolHealthService), operationCoordinator);
        CurrentPage = DownloadPage;
    }

    [RelayCommand]
    private void ShowDownload() => CurrentPage = DownloadPage;

    [RelayCommand]
    private void ShowHistory() => CurrentPage = HistoryPage;

    [RelayCommand]
    private void ShowHelp()
    {
        HelpPage.BackCommand.Execute(null);
        CurrentPage = HelpPage;
    }

    [RelayCommand]
    private void ShowSettings()
    {
        CurrentPage = SettingsPage;
        _ = SettingsPage.EnsureLoadedAsync();
    }

    [RelayCommand]
    private void CancelActive()
    {
        if (DownloadPage.InspectCancelCommand.CanExecute(null)) DownloadPage.InspectCancelCommand.Execute(null);
        DownloadPage.CancelDownloadExplicitlyCommand.Execute(null);
        if (SettingsPage.RefreshToolsCancelCommand.CanExecute(null)) SettingsPage.RefreshToolsCancelCommand.Execute(null);
        if (SettingsPage.CheckForUpdatesCancelCommand.CanExecute(null)) SettingsPage.CheckForUpdatesCancelCommand.Execute(null);
        if (SettingsPage.UpdateYtDlpCancelCommand.CanExecute(null)) SettingsPage.UpdateYtDlpCancelCommand.Execute(null);
    }

    public async Task ShutdownAsync()
    {
        CancelActive();

        if (DownloadPage.DownloadCommand.ExecutionTask is { } activeDownload)
        {
            try { await activeDownload; }
            catch (OperationCanceledException) { }
        }
    }
}
