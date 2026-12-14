using System.Globalization;
using System.Text.Json.Serialization;

namespace ClipDL.Models;

public sealed class HistoryEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Title { get; init; }
    public string Creator { get; init; } = "Unknown creator";
    public string Platform { get; init; } = "Unknown platform";
    public required string WebpageUrl { get; init; }
    public required string QualityLabel { get; init; }
    public required string FileName { get; init; }
    public required string OutputPath { get; init; }
    public DateTimeOffset CompletedAtUtc { get; init; }
    public string? ThumbnailUrl { get; init; }
    public string? MediaId { get; init; }
    public DownloadMediaType MediaType { get; init; } = DownloadMediaType.Video;

    [JsonIgnore] public bool FileExists => File.Exists(OutputPath);
    [JsonIgnore] public string CompletedAtDisplay => CompletedAtUtc.ToLocalTime().ToString("dd-MMM-yyyy h:mm tt", CultureInfo.InvariantCulture);
    [JsonIgnore] public string TypeAndFormat => $"{MediaType} · {QualityLabel}";
}
