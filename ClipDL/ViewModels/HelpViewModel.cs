using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ClipDL.Models;

namespace ClipDL.ViewModels;

public partial class HelpViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOverview))]
    [NotifyPropertyChangedFor(nameof(Title))]
    [NotifyPropertyChangedFor(nameof(Description))]
    [NotifyPropertyChangedFor(nameof(IsDocumentation))]
    [NotifyPropertyChangedFor(nameof(IsPatchNotes))]
    [NotifyPropertyChangedFor(nameof(IsAbout))]
    public partial string? Topic { get; private set; }

    public bool IsOverview => Topic is null;
    public bool IsDocumentation => Topic == "Documentation";
    public bool IsPatchNotes => Topic == "Patch Notes";
    public bool IsAbout => Topic == "About";
    public string Title => IsDocumentation ? "Documentation & FAQ" : Topic ?? "Help";
    public string Description => IsOverview
        ? "Learn how to use ClipDL, see recent changes, and find app information."
        : IsDocumentation ? "Get started with ClipDL and find answers to common questions."
        : IsPatchNotes ? "Changes included in this version of ClipDL."
        : "Guidance and information for your installed copy of ClipDL.";

    public IReadOnlyList<PatchNotesEntry> PatchNotes { get; } =
    [
        new("Version 1.1", "14-Dec-2026",
        [
            "Add a Clear button next to Analyze to reset the URL, media preview, and download activity without deleting saved files or history.",
            "Add a Dismiss button to media analysis error messages."
        ],
        [
            "Align format, quality, and download controls with the bottom of the media thumbnail, including wrapped titles.",
            "Make the Downloads empty state adapt to error messages while keeping the default media preview visible.",
            "Unify date formatting across History and Patch Notes, with time shown only in History.",
            "Improve error message wording and correct typos.",
            "Clear the previous media preview and download activity when Analyze is clicked to prevent stale cards from being squeezed by error messages."
        ]),
        new("Version 1.0", "28-Oct-2026",
        [
            "Analyze public single-media links from YT-DLP-supported sites, with a thumbnail preview and available media details.",
            "Download videos with selectable quality, preferring MP4-compatible options with MKV as the final merge fallback.",
            "Extract audio as MP3, M4A, or the best available source format.",
            "Follow live download progress, transferred size, total size, speed, and processing status.",
            "Cancel active downloads with cleanup of operation-owned temporary files; closing the app waits for active-download cancellation and cleanup.",
            "Choose a download folder and optionally open it automatically after a successful download.",
            "Keep a history of completed downloads with Open File, Open Folder, Remove, and Clear History actions.",
            "Check YT-DLP, FFMPEG, and FFPROBE health, detect a supported JavaScript runtime, and manually check for and install stable YT-DLP updates.",
            "Read Documentation & FAQ, Patch Notes, and About, and open the third-party licenses folder.",
            "Run a self-contained single EXE without installation, with bundled media tools and persistent local settings and history."
        ],
        [])
    ];

    public string VersionText => $"Version {typeof(HelpViewModel).Assembly.GetName().Version?.ToString(2) ?? "1.1"}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLicenseFolderError))]
    public partial string? LicenseFolderError { get; private set; }

    public bool HasLicenseFolderError => !string.IsNullOrWhiteSpace(LicenseFolderError);

    [RelayCommand]
    private void OpenLicensesFolder()
    {
        LicenseFolderError = null;
        try
        {
            ClipDL.Services.LicenseFiles.EnsureAvailable();
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = ClipDL.Services.ApplicationPaths.LicensesDirectory,
                UseShellExecute = true,
            });
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
                                        System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            System.Diagnostics.Debug.WriteLine(exception);
            LicenseFolderError = "ClipDL could not open the Licenses folder. Check that your Local AppData folder is accessible.";
        }
    }

    [RelayCommand]
    private void OpenTopic(string topic)
    {
        Topic = topic;
        LicenseFolderError = null;
    }

    [RelayCommand]
    private void Back() => Topic = null;
}
