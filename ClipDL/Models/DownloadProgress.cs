namespace ClipDL.Models;

public enum DownloadState
{
    Preparing,
    Downloading,
    Processing,
    Completed,
    Cancelled,
    Failed,
}

public sealed record DownloadProgress(
    DownloadState State,
    double? Percentage = null,
    long? DownloadedBytes = null,
    long? TotalBytes = null,
    double? BytesPerSecond = null,
    int? EtaSeconds = null);
