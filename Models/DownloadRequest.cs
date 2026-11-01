namespace ClipDL.Models;

public enum DownloadMediaType
{
    Video,
    Audio,
}

public enum AudioOutputFormat
{
    BestAvailable,
    Mp3,
    M4A,
}

public sealed record DownloadRequest(
    string Url,
    DownloadMediaType MediaType,
    string DestinationDirectory,
    int? MaximumVideoHeight = null,
    AudioOutputFormat AudioFormat = AudioOutputFormat.BestAvailable);

public sealed record DownloadOption<T>(string Label, T Value) where T : struct, Enum;
