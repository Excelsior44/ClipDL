using ClipDL.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ClipDL.Models;
using System.Diagnostics;

namespace ClipDL.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    private readonly SettingsService _settingsService;
    private readonly ToolHealthService _toolHealthService;
    private readonly YtDlpMaintenanceService _maintenanceService;
    private readonly OperationCoordinator _operationCoordinator;
    private Func<Task<string?>>? _pickFolder;
    private bool _isInitializing = true;
    private bool _hasLoadedTools;

    [ObservableProperty] public partial string DownloadDirectory { get; private set; }
    [ObservableProperty] public partial bool OpenFolderAfterDownload { get; set; }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? ErrorMessage { get; private set; }
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    [ObservableProperty] public partial ToolInfo YtDlpInfo { get; private set; }
    [ObservableProperty] public partial ToolInfo FfmpegInfo { get; private set; }
    [ObservableProperty] public partial ToolInfo FfprobeInfo { get; private set; }
    [ObservableProperty] public partial string JavaScriptRuntime { get; private set; } = "Not checked";
    [ObservableProperty] public partial string JavaScriptRuntimeDetail { get; private set; } = "Open Settings to check Runtime availability.";
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshToolsCommand))]
    [NotifyCanExecuteChangedFor(nameof(CheckForUpdatesCommand))]
    [NotifyCanExecuteChangedFor(nameof(UpdateYtDlpCommand))]
    public partial bool IsToolActionActive { get; private set; }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasToolMessage))]
    public partial string? ToolMessage { get; private set; }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasToolError))]
    public partial string? ToolError { get; private set; }
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UpdateYtDlpCommand))]
    public partial bool IsUpdateAvailable { get; private set; }
    [ObservableProperty] public partial string? LatestYtDlpVersion { get; private set; }
    [ObservableProperty] public partial bool IsYtDlpUpToDate { get; private set; }
    public bool HasToolMessage => !string.IsNullOrWhiteSpace(ToolMessage);
    public bool HasToolError => !string.IsNullOrWhiteSpace(ToolError);
    private bool CanRunToolAction => !IsToolActionActive;
    private bool CanUpdateYtDlp => IsUpdateAvailable && !IsToolActionActive && !_operationCoordinator.IsMediaOperationActive;

    public SettingsViewModel(SettingsService settingsService, ToolPaths paths, ToolHealthService toolHealthService,
        YtDlpMaintenanceService maintenanceService, OperationCoordinator operationCoordinator)
    {
        _settingsService = settingsService;
        _toolHealthService = toolHealthService;
        _maintenanceService = maintenanceService;
        _operationCoordinator = operationCoordinator;
        _operationCoordinator.StateChanged += (_, _) => UpdateYtDlpCommand.NotifyCanExecuteChanged();
        DownloadDirectory = settingsService.Current.DownloadDirectory;
        OpenFolderAfterDownload = settingsService.Current.OpenFolderAfterDownload;
        YtDlpInfo = new("YT-DLP", paths.YtDlp, ToolStatus.Checking);
        FfmpegInfo = new("FFMPEG", paths.Ffmpeg, ToolStatus.Checking);
        FfprobeInfo = new("FFPROBE", paths.Ffprobe, ToolStatus.Checking);
        _isInitializing = false;
    }

    public async Task EnsureLoadedAsync()
    {
        if (_hasLoadedTools) return;
        _hasLoadedTools = true;
        await RefreshToolsAsync();
    }

    [RelayCommand(CanExecute = nameof(CanRunToolAction), IncludeCancelCommand = true)]
    private async Task RefreshToolsAsync(CancellationToken cancellationToken = default)
    {
        IsToolActionActive = true;
        IsYtDlpUpToDate = false;
        IsUpdateAvailable = false;
        LatestYtDlpVersion = null;
        ToolError = null;
        ToolMessage = null;
        try
        {
            var health = await _toolHealthService.RefreshAsync(cancellationToken);
            YtDlpInfo = health.YtDlp;
            FfmpegInfo = health.Ffmpeg;
            FfprobeInfo = health.Ffprobe;
            JavaScriptRuntime = health.JavaScriptRuntime;
            JavaScriptRuntimeDetail = health.HasJavaScriptRuntime
                ? "Supported Runtime detected."
                : "No supported JavaScript Runtime detected. Some YouTube formats may be unavailable.";
        }
        catch (OperationCanceledException) { ToolMessage = "Tool check cancelled."; }
        finally { IsToolActionActive = false; }
    }

    [RelayCommand(CanExecute = nameof(CanRunToolAction), IncludeCancelCommand = true)]
    private async Task CheckForUpdatesAsync(CancellationToken cancellationToken)
    {
        IsToolActionActive = true;
        IsYtDlpUpToDate = false;
        ToolError = null;
        ToolMessage = "Checking the official stable release…";
        try
        {
            var result = await _maintenanceService.CheckForUpdateAsync(YtDlpInfo.Version, cancellationToken);
            IsUpdateAvailable = result.IsUpdateAvailable;
            LatestYtDlpVersion = result.LatestVersion;
            ToolError = result.Error;
            IsYtDlpUpToDate = result.Error is null && !result.IsUpdateAvailable;
            ToolMessage = result.Error is not null ? null : result.IsUpdateAvailable
                ? $"Update available: {result.LatestVersion}"
                : null;
        }
        catch (OperationCanceledException) { ToolMessage = "Update check cancelled."; }
        finally { IsToolActionActive = false; }
    }

    [RelayCommand(CanExecute = nameof(CanUpdateYtDlp), IncludeCancelCommand = true)]
    private async Task UpdateYtDlpAsync(CancellationToken cancellationToken)
    {
        using var operation = _operationCoordinator.TryBeginUpdate();
        if (operation is null)
        {
            ToolError = "Finish or cancel the current media operation before updating YT-DLP.";
            return;
        }
        IsToolActionActive = true;
        IsYtDlpUpToDate = false;
        ToolError = null;
        ToolMessage = "Installing the official stable YT-DLP update…";
        try
        {
            var result = await _maintenanceService.UpdateAsync(cancellationToken);
            ToolError = result.Error;
            IsUpdateAvailable = !result.Succeeded;
            if (result.Succeeded)
            {
                await RefreshToolsAsync(cancellationToken);
                ToolMessage = $"YT-DLP updated to {result.Version}.";
            }
            else ToolMessage = null;
        }
        catch (OperationCanceledException) { ToolMessage = "Update cancelled."; }
        finally { IsToolActionActive = false; }
    }

    public void AttachFolderPicker(Func<Task<string?>> picker) => _pickFolder = picker;

    [RelayCommand]
    private void OpenLocalFolder()
    {
        try
        {
            var folder = ApplicationPaths.LocalRoot;
            if (!Directory.Exists(folder))
            {
                ToolError = "ClipDL's local folder is not available yet. Run the single-EXE version to prepare it.";
                return;
            }
            Process.Start(new ProcessStartInfo { FileName = folder, UseShellExecute = true });
            ToolError = null;
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            ToolError = "ClipDL could not open its local folder.";
        }
    }

    [RelayCommand]
    private async Task BrowseAsync()
    {
        if (_pickFolder is null) return;
        var selected = await _pickFolder();
        if (string.IsNullOrWhiteSpace(selected)) return;

        if (!_settingsService.TryValidateDownloadDirectory(selected, out var error))
        {
            ErrorMessage = error;
            return;
        }

        try
        {
            await _settingsService.UpdateDownloadDirectoryAsync(selected);
            DownloadDirectory = _settingsService.Current.DownloadDirectory;
            ErrorMessage = null;
        }
        catch (Exception)
        {
            ErrorMessage = "ClipDL could not save the selected download folder.";
        }
    }

    partial void OnOpenFolderAfterDownloadChanged(bool value)
    {
        if (!_isInitializing) _ = SaveOpenFolderSettingAsync(value);
    }

    private async Task SaveOpenFolderSettingAsync(bool value)
    {
        try
        {
            await _settingsService.UpdateOpenFolderAfterDownloadAsync(value);
            ErrorMessage = null;
        }
        catch (Exception)
        {
            ErrorMessage = "ClipDL could not save this setting.";
        }
    }
}
