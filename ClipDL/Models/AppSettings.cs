namespace ClipDL.Models;

public sealed class AppSettings
{
    public string DownloadDirectory { get; set; } = string.Empty;
    public bool OpenFolderAfterDownload { get; set; }
}
