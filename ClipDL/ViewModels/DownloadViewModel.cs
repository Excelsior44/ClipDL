using Avalonia.Media.Imaging;
using ClipDL.Models;
using ClipDL.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClipDL.ViewModels;

public partial class DownloadViewModel : ViewModelBase
{
    public IReadOnlyList<DownloadOption<DownloadMediaType>> MediaTypeOptions { get; } =
    [new("Video", DownloadMediaType.Video), new("Audio", DownloadMediaType.Audio)];

    public IReadOnlyList<DownloadOption<AudioOutputFormat>> AudioFormatOptions { get; } =
    [new("MP3", AudioOutputFormat.Mp3), new("M4A", AudioOutputFormat.M4A),
     new("Best available", AudioOutputFormat.BestAvailable)];

    private readonly YtDlpService _ytDlpService;
    private readonly ThumbnailService _thumbnailService = new();
    private readonly MediaDownloadService _downloadService;
    private readonly OperationCoordinator _operationCoordinator;
    private readonly SettingsService _settingsService;
    private readonly HistoryService _historyService;
    private string? _lastDownloadDirectory;
    private CancellationTokenSource? _explicitDownloadCancellation;

    public DownloadViewModel(SettingsService settingsService, HistoryService historyService, ToolPaths toolPaths,
        OperationCoordinator operationCoordinator)
    {
        _settingsService = settingsService;
        _historyService = historyService;
        _ytDlpService = new YtDlpService(toolPaths);
        _downloadService = new MediaDownloadService(toolPaths);
        _operationCoordinator = operationCoordinator;
        _operationCoordinator.StateChanged += (_, _) =>
        {
            InspectCommand.NotifyCanExecuteChanged();
            DownloadCommand.NotifyCanExecuteChanged();
        };
        SelectedMediaType = MediaTypeOptions[0];
        SelectedAudioFormat = AudioFormatOptions[0];
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUrl))]
    public partial string Url { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMedia))]
    [NotifyPropertyChangedFor(nameof(HasCardsToClear))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    [NotifyPropertyChangedFor(nameof(DurationText))]
    [NotifyPropertyChangedFor(nameof(ResolutionText))]
    [NotifyPropertyChangedFor(nameof(SourceContainerText))]
    [NotifyPropertyChangedFor(nameof(ShowNoAudioWarning))]
    public partial MediaInfo? Media { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasThumbnail))]
    public partial Bitmap? Thumbnail { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial bool IsInspecting { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    public partial string? ErrorMessage { get; private set; }

    [ObservableProperty] public partial MediaFormat? SelectedQuality { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVideoMode))]
    [NotifyPropertyChangedFor(nameof(IsAudioMode))]
    [NotifyPropertyChangedFor(nameof(ShowNoAudioWarning))]
    public partial DownloadOption<DownloadMediaType> SelectedMediaType { get; set; }

    [ObservableProperty] public partial DownloadOption<AudioOutputFormat> SelectedAudioFormat { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBusy))]
    [NotifyPropertyChangedFor(nameof(IsProgressIndeterminate))]
    public partial bool IsDownloadActive { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDownloadActivity))]
    [NotifyPropertyChangedFor(nameof(HasCardsToClear))]
    [NotifyPropertyChangedFor(nameof(IsProgressIndeterminate))]
    [NotifyPropertyChangedFor(nameof(CanOpenFolder))]
    public partial DownloadState? CurrentDownloadState { get; private set; }

    [ObservableProperty] public partial double DownloadPercentage { get; private set; }
    [ObservableProperty] public partial string DownloadDetails { get; private set; } = string.Empty;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDownloadError))]
    public partial string? DownloadError { get; private set; }
    [ObservableProperty] public partial string? CompletedFileName { get; private set; }
    [ObservableProperty] public partial string DownloadQualityLabel { get; private set; } = string.Empty;
    [ObservableProperty] public partial string DownloadMediaTypeLabel { get; private set; } = string.Empty;

    public bool HasMedia => Media is not null;
    public bool HasUrl => !string.IsNullOrWhiteSpace(Url);
    public bool HasThumbnail => Thumbnail is not null;
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool IsEmpty => !IsInspecting && (Media is null || HasError);
    public bool IsBusy => IsInspecting || IsDownloadActive;
    public bool HasDownloadActivity => CurrentDownloadState is not null;
    public bool HasCardsToClear => HasMedia || HasDownloadActivity;
    public bool CanOpenFolder => CurrentDownloadState == DownloadState.Completed;
    public bool HasDownloadError => !string.IsNullOrWhiteSpace(DownloadError);
    public bool IsVideoMode => SelectedMediaType.Value == DownloadMediaType.Video;
    public bool IsAudioMode => SelectedMediaType.Value == DownloadMediaType.Audio;
    public bool ShowNoAudioWarning => IsAudioMode && Media?.HasAudio == false;
    public bool IsProgressIndeterminate => IsDownloadActive &&
        (CurrentDownloadState is DownloadState.Preparing or DownloadState.Processing || DownloadPercentage <= 0);
    private bool CanInspect => !IsBusy && !_operationCoordinator.IsUpdateActive;
    private bool CanClearCards => (HasUrl || HasError || HasCardsToClear) && !IsBusy;

    partial void OnUrlChanged(string value) => ClearCardsCommand.NotifyCanExecuteChanged();
    partial void OnErrorMessageChanged(string? value) => ClearCardsCommand.NotifyCanExecuteChanged();
    private bool CanDownload => Media is not null && !IsDownloadActive && !_operationCoordinator.IsUpdateActive &&
        (IsVideoMode ? SelectedQuality is not null : Media.HasAudio && SelectedAudioFormat is not null);

    [RelayCommand]
    private void ClearUrl() => Url = string.Empty;

    [RelayCommand]
    private void DismissError() => ErrorMessage = null;

    [RelayCommand(CanExecute = nameof(CanClearCards))]
    private void ClearCards()
    {
        if (!CanClearCards) return;
        Url = string.Empty;
        ResetCards();
    }

    private void ResetCards()
    {
        Media = null;
        SelectedQuality = null;
        var thumbnail = Thumbnail;
        Thumbnail = null;
        thumbnail?.Dispose();
        ErrorMessage = null;
        ResetDownloadActivity();
    }

    public string DurationText
    {
        get
        {
            if (Media?.DurationSeconds is not double duration) return "Duration unavailable";
            var value = TimeSpan.FromSeconds(duration);
            return value.TotalHours >= 1 ? value.ToString(@"h\:mm\:ss") : value.ToString(@"m\:ss");
        }
    }

    public string ResolutionText => Media?.Width is int width && Media.Height is int height
        ? $"{width} × {height}"
        : Media?.Height is int knownHeight ? $"{knownHeight}p" : "Resolution varies";

    public string SourceContainerText => string.IsNullOrWhiteSpace(Media?.Extension)
        ? "Format varies"
        : Media.Extension;

    partial void OnMediaChanged(MediaInfo? value)
    {
        DownloadCommand.NotifyCanExecuteChanged();
        ClearCardsCommand.NotifyCanExecuteChanged();
    }

    partial void OnCurrentDownloadStateChanged(DownloadState? value) => ClearCardsCommand.NotifyCanExecuteChanged();

    partial void OnSelectedQualityChanged(MediaFormat? value) => DownloadCommand.NotifyCanExecuteChanged();

    partial void OnSelectedMediaTypeChanged(DownloadOption<DownloadMediaType> value) => DownloadCommand.NotifyCanExecuteChanged();

    partial void OnSelectedAudioFormatChanged(DownloadOption<AudioOutputFormat> value) => DownloadCommand.NotifyCanExecuteChanged();

    partial void OnIsDownloadActiveChanged(bool value)
    {
        InspectCommand.NotifyCanExecuteChanged();
        DownloadCommand.NotifyCanExecuteChanged();
        ClearCardsCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsInspectingChanged(bool value)
    {
        OnPropertyChanged(nameof(IsBusy));
        InspectCommand.NotifyCanExecuteChanged();
        ClearCardsCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanInspect), IncludeCancelCommand = true)]
    private async Task InspectAsync(CancellationToken cancellationToken)
    {
        if (IsBusy) return;
        ErrorMessage = null;
        using var operation = _operationCoordinator.TryBeginMediaOperation();
        if (operation is null)
        {
            ErrorMessage = "Wait for the YT-DLP update to finish before analyzing media.";
            return;
        }
        ResetCards();
        if (!Uri.TryCreate(Url.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            ErrorMessage = "Enter a valid HTTP/HTTPS media URL.";
            return;
        }

        IsInspecting = true;

        try
        {
            Media = await _ytDlpService.InspectAsync(uri.AbsoluteUri, cancellationToken);
            SelectedQuality = Media.Formats.FirstOrDefault();
            Thumbnail = await _thumbnailService.TryLoadAsync(Media.ThumbnailUrl, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            ErrorMessage = "Inspection cancelled.";
        }
        catch (YtDlpException exception)
        {
            ErrorMessage = exception.Message;
        }
        finally
        {
            IsInspecting = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanDownload), IncludeCancelCommand = true)]
    private async Task DownloadAsync(CancellationToken cancellationToken)
    {
        if (Media is null || (IsVideoMode && SelectedQuality is null)) return;
        var wasCancelled = false;
        using var operation = _operationCoordinator.TryBeginMediaOperation();
        if (operation is null)
        {
            DownloadError = "Wait for the YT-DLP update to finish before downloading media.";
            return;
        }
        if (IsAudioMode && !Media.HasAudio)
        {
            DownloadError = "This media does not contain a usable audio stream.";
            return;
        }

        var downloadUrl = Media.WebpageUrl ?? Url;
        var destinationDirectory = _settingsService.Current.DownloadDirectory;
        var openFolderAfterDownload = _settingsService.Current.OpenFolderAfterDownload;
        if (!_settingsService.TryValidateDownloadDirectory(destinationDirectory, out var directoryError))
        {
            DownloadError = directoryError;
            DownloadDetails = "Download folder unavailable";
            CurrentDownloadState = DownloadState.Failed;
            return;
        }

        _lastDownloadDirectory = destinationDirectory;
        var mediaType = SelectedMediaType.Value;
        DownloadMediaTypeLabel = SelectedMediaType.Label;
        DownloadQualityLabel = mediaType == DownloadMediaType.Video
            ? SelectedQuality!.Label
            : SelectedAudioFormat.Label;
        DownloadError = null;
        CompletedFileName = null;
        DownloadPercentage = 0;
        DownloadDetails = "Getting ready…";
        CurrentDownloadState = DownloadState.Preparing;
        IsDownloadActive = true;

        using var explicitCancellation = new CancellationTokenSource();
        using var linkedCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken, explicitCancellation.Token);
        _explicitDownloadCancellation = explicitCancellation;
        var progress = new Progress<DownloadProgress>(UpdateDownloadProgress);
        try
        {
            var request = new DownloadRequest(
                downloadUrl,
                mediaType,
                destinationDirectory,
                mediaType == DownloadMediaType.Video ? SelectedQuality?.Height : null,
                SelectedAudioFormat.Value);
            var result = await _downloadService.DownloadAsync(
                request, progress, linkedCancellation.Token, explicitCancellation.Token);
            DownloadPercentage = 100;
            CurrentDownloadState = DownloadState.Completed;
            CompletedFileName = result.OutputPath is null ? null : Path.GetFileName(result.OutputPath);
            DownloadDetails = CompletedFileName is null ? "Download complete" : CompletedFileName;

            if (result.OutputPath is not null)
            {
                try
                {
                    await _historyService.AddAsync(new HistoryEntry
                    {
                        Title = Media.Title,
                        Creator = Media.Creator ?? "Unknown creator",
                        Platform = Media.Platform,
                        WebpageUrl = downloadUrl,
                        QualityLabel = DownloadQualityLabel,
                        FileName = Path.GetFileName(result.OutputPath),
                        OutputPath = result.OutputPath,
                        CompletedAtUtc = DateTimeOffset.UtcNow,
                        ThumbnailUrl = Media.ThumbnailUrl,
                        MediaId = Media.Id,
                        MediaType = mediaType,
                    });
                }
                catch (Exception)
                {
                    DownloadError = "The download completed, but ClipDL could not save it to History.";
                }
            }

            if (openFolderAfterDownload)
            {
                try { _downloadService.OpenDownloadsFolder(destinationDirectory); }
                catch (Exception) { DownloadError = "The download completed, but ClipDL could not open its folder."; }
            }
        }
        catch (OperationCanceledException)
        {
            wasCancelled = true;
            CurrentDownloadState = DownloadState.Cancelled;
            DownloadDetails = "Download cancelled";
        }
        catch (MediaDownloadException exception)
        {
            CurrentDownloadState = DownloadState.Failed;
            DownloadError = exception.Message;
            DownloadDetails = "Download failed";
        }
        finally
        {
            if (ReferenceEquals(_explicitDownloadCancellation, explicitCancellation))
            {
                _explicitDownloadCancellation = null;
            }
            IsDownloadActive = false;
            if (wasCancelled)
            {
                ResetDownloadActivity();
            }
            OnPropertyChanged(nameof(IsProgressIndeterminate));
        }
    }

    [RelayCommand]
    private void CancelDownloadExplicitly() => _explicitDownloadCancellation?.Cancel();

    private void ResetDownloadActivity()
    {
        CurrentDownloadState = null;
        DownloadPercentage = 0;
        DownloadDetails = string.Empty;
        DownloadError = null;
        CompletedFileName = null;
        DownloadQualityLabel = string.Empty;
        DownloadMediaTypeLabel = string.Empty;
        _lastDownloadDirectory = null;
    }

    [RelayCommand]
    private void OpenDownloadsFolder()
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(_lastDownloadDirectory))
            {
                _downloadService.OpenDownloadsFolder(_lastDownloadDirectory);
            }
        }
        catch (Exception)
        {
            DownloadError = "ClipDL could not open the Downloads folder.";
        }
    }

    private void UpdateDownloadProgress(DownloadProgress progress)
    {
        if (!IsDownloadActive)
        {
            return;
        }

        CurrentDownloadState = progress.State;
        if (progress.Percentage is double percentage)
        {
            DownloadPercentage = percentage;
        }

        DownloadDetails = progress.State switch
        {
            DownloadState.Preparing => "Preparing download…",
            DownloadState.Processing => "Processing and merging media…",
            DownloadState.Downloading => BuildProgressDetails(progress),
            _ => DownloadDetails,
        };
        OnPropertyChanged(nameof(IsProgressIndeterminate));
    }

    private static string BuildProgressDetails(DownloadProgress progress)
    {
        var downloaded = progress.DownloadedBytes is long downloadedBytes
            ? FormatBytes(downloadedBytes, preserveSizeDecimal: true)
            : "—";
        var total = progress.TotalBytes is long totalBytes
            ? FormatBytes(totalBytes, preserveSizeDecimal: true)
            : "—";
        var speed = progress.BytesPerSecond is double bytesPerSecond and > 0
            ? $"{FormatBytes((long)bytesPerSecond)}/s"
            : "—";

        return $"{downloaded} / {total}  ·  {speed}";
    }

    private static string FormatBytes(long bytes, bool preserveSizeDecimal = false)
    {
        string[] units = ["B", "KB", "MB", "GB"];
        var value = (double)bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        var format = unit switch
        {
            0 => "0",
            3 when value == Math.Truncate(value) => "0.0",
            3 => "0.##",
            _ when preserveSizeDecimal => "0.0",
            _ when value >= 100 => "0",
            _ => "0.#",
        };
        return $"{value.ToString(format, System.Globalization.CultureInfo.InvariantCulture)} {units[unit]}";
    }
}
