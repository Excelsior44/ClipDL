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
        new("v1.0.0", "2026-10-28",
        [
            "Added single-media video downloads and MP3, M4A, and best-available audio output.",
            "Added a configurable download folder and History with Open File, Open Folder, and removal actions.",
            "Added tool health checks, manual YT-DLP updates, and access to ClipDL's local folder.",
            "Added Documentation & FAQ, Patch Notes, and About, with clearer navigation and version information.",
            "Added a single-EXE packaging prototype with bundled tools and persistent local Settings and History."
        ],
        [
            "Fixed inconsistent transfer details and retained valid size and speed information during downloads.",
            "Fixed cancelled downloads remaining visible and improved cleanup of owned temporary files after cancellation or window close.",
            "Fixed unnecessary MKV selection for MP4-compatible media while preserving fallback for other stream combinations."
        ])
    ];

    public string VersionText => $"Version {typeof(HelpViewModel).Assembly.GetName().Version?.ToString(3) ?? "1.0.0"}";
    public string StorageDescription => ClipDL.Services.ApplicationPaths.StorageDescription;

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
