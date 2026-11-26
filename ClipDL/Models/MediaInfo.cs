namespace ClipDL.Models;

public sealed class MediaInfo
{
    public string? Id { get; init; }
    public required string Title { get; init; }
    public string? Creator { get; init; }
    public string Platform { get; init; } = "Unknown platform";
    public double? DurationSeconds { get; init; }
    public string? ThumbnailUrl { get; init; }
    public string? WebpageUrl { get; init; }
    public int? Width { get; init; }
    public int? Height { get; init; }
    public string? Extension { get; init; }
    public bool HasAudio { get; init; }
    public IReadOnlyList<MediaFormat> Formats { get; init; } = [];
}
