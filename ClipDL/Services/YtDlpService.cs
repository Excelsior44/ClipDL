using System.Diagnostics;
using System.Text.Json;
using ClipDL.Models;

namespace ClipDL.Services;

public sealed class YtDlpService
{
    private readonly string _executablePath;
    public YtDlpDiagnostics? LastDiagnostics { get; private set; }

    public YtDlpService(ToolPaths paths)
    {
        _executablePath = paths.YtDlp;
    }

    public async Task<MediaInfo> InspectAsync(string url, CancellationToken cancellationToken)
    {
        LastDiagnostics = new YtDlpDiagnostics(_executablePath, null, string.Empty, true, null);
        if (!File.Exists(_executablePath))
        {
            throw new YtDlpException("YT-DLP is missing from ClipDL's components folder.");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = _executablePath,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        startInfo.ArgumentList.Add("--dump-single-json");
        startInfo.ArgumentList.Add("--no-playlist");
        startInfo.ArgumentList.Add("--skip-download");
        startInfo.ArgumentList.Add(url);

        using var process = new Process { StartInfo = startInfo };
        try
        {
            if (!process.Start())
            {
                throw new YtDlpException("ClipDL could not start YT-DLP.");
            }

            var standardOutput = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var standardError = process.StandardError.ReadToEndAsync(cancellationToken);

            try
            {
                await process.WaitForExitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
                throw;
            }

            var json = await standardOutput;
            var error = await standardError;
            LastDiagnostics = new YtDlpDiagnostics(
                _executablePath, process.ExitCode, error, string.IsNullOrWhiteSpace(json), null);
            if (process.ExitCode != 0)
            {
                throw new YtDlpException(ToFriendlyError(error));
            }

            if (string.IsNullOrWhiteSpace(json))
            {
                throw new YtDlpException("YT-DLP completed without returning media information.");
            }

            try
            {
                return ParseMediaInfo(json);
            }
            catch (YtDlpException exception)
            {
                LastDiagnostics = LastDiagnostics with { JsonParsingException = exception.InnerException?.ToString() ?? exception.ToString() };
                throw;
            }
        }
        catch (YtDlpException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            LastDiagnostics = LastDiagnostics with { ProcessException = exception.ToString() };
            throw new YtDlpException(
                "ClipDL could not start or communicate with YT-DLP. Check the executable and try again.", exception);
        }
    }

    internal static MediaInfo ParseMediaInfo(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (IsMultiEntryResult(root))
            {
                throw new YtDlpException(
                    "This link contains multiple media items. ClipDL currently supports single-media downloads only.");
            }

            var title = GetString(root, "title");
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new JsonException("Missing title.");
            }

            var formats = ParseFormats(root);
            return new MediaInfo
            {
                Id = GetString(root, "id"),
                Title = title,
                Creator = GetString(root, "uploader") ?? GetString(root, "channel") ?? GetString(root, "creator"),
                Platform = NormalizePlatformName(
                    GetString(root, "extractor_key") ?? GetString(root, "extractor")),
                DurationSeconds = GetDouble(root, "duration"),
                ThumbnailUrl = GetThumbnailUrl(root),
                WebpageUrl = GetString(root, "webpage_url"),
                Width = GetInt(root, "width"),
                Height = GetInt(root, "height"),
                Extension = GetString(root, "ext")?.ToUpperInvariant(),
                HasAudio = HasUsableAudio(root),
                Formats = formats,
            };
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException)
        {
            Debug.WriteLine(exception);
            throw new YtDlpException("YT-DLP returned media information ClipDL could not read.", exception);
        }
    }

    private static bool IsMultiEntryResult(JsonElement root)
    {
        if (GetString(root, "_type") is "playlist" or "multi_video") return true;
        return root.ValueKind == JsonValueKind.Object &&
               root.TryGetProperty("entries", out var entries) &&
               entries.ValueKind == JsonValueKind.Array && entries.GetArrayLength() > 1;
    }

    private static string NormalizePlatformName(string? extractor)
    {
        if (string.IsNullOrWhiteSpace(extractor)) return "Other";
        var value = extractor.Trim();
        if (value.StartsWith("youtube", StringComparison.OrdinalIgnoreCase)) return "YouTube";
        if (value.StartsWith("twitter", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("x.com", StringComparison.OrdinalIgnoreCase)) return "X / Twitter";
        if (value.StartsWith("tiktok", StringComparison.OrdinalIgnoreCase)) return "TikTok";
        if (value.StartsWith("instagram", StringComparison.OrdinalIgnoreCase)) return "Instagram";
        if (value.Equals("generic", StringComparison.OrdinalIgnoreCase)) return "Other";

        var separator = value.IndexOf(':');
        return separator > 0 ? value[..separator] : value;
    }

    private static string? GetThumbnailUrl(JsonElement root)
    {
        if (GetString(root, "thumbnail") is { } thumbnail) return thumbnail;
        if (!root.TryGetProperty("thumbnails", out var thumbnails) || thumbnails.ValueKind != JsonValueKind.Array)
            return null;

        return thumbnails.EnumerateArray()
            .Where(item => item.ValueKind == JsonValueKind.Object)
            .Select(item => GetString(item, "url"))
            .LastOrDefault(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                                  (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps));
    }

    private static IReadOnlyList<MediaFormat> ParseFormats(JsonElement root)
    {
        var result = new List<MediaFormat> { new("Best available", null) };
        if (!root.TryGetProperty("formats", out var formats) || formats.ValueKind != JsonValueKind.Array)
        {
            return result;
        }

        var qualities = formats.EnumerateArray()
            .Where(format => format.ValueKind == JsonValueKind.Object)
            .Select(format => new
            {
                Height = GetInt(format, "height"),
                VideoCodec = GetString(format, "vcodec"),
            })
            .Where(format => format.Height is > 0 && format.VideoCodec != "none")
            .GroupBy(format => format.Height!.Value)
            .OrderByDescending(group => group.Key);

        foreach (var quality in qualities)
        {
            result.Add(new MediaFormat($"{quality.Key}p", quality.Key));
        }

        return result;
    }

    private static bool HasUsableAudio(JsonElement root)
    {
        if (GetString(root, "acodec") is { } codec && codec != "none") return true;
        if (!root.TryGetProperty("formats", out var formats) || formats.ValueKind != JsonValueKind.Array) return false;
        return formats.EnumerateArray().Any(format =>
            format.ValueKind == JsonValueKind.Object &&
            GetString(format, "acodec") is { } audioCodec && audioCodec != "none");
    }

    private static string ToFriendlyError(string error)
    {
        var value = error.ToLowerInvariant();
        if (YtDlpErrors.GetCommonMessage(value) is { } commonMessage) return commonMessage;
        if (value.Contains("network") || value.Contains("timed out") || value.Contains("unable to download")) return "ClipDL could not reach the media site. Check your connection and try again.";
        return "ClipDL couldn't process this media. The site extractor may be unavailable.";
    }

    private static string? GetString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;

    private static int? GetInt(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object &&
        element.TryGetProperty(name, out var property) &&
        property.ValueKind == JsonValueKind.Number &&
        property.TryGetInt32(out var value) ? value : null;

    private static double? GetDouble(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object &&
        element.TryGetProperty(name, out var property) &&
        property.ValueKind == JsonValueKind.Number &&
        property.TryGetDouble(out var value) ? value : null;
}

public sealed class YtDlpException : Exception
{
    public YtDlpException(string message) : base(message) { }
    public YtDlpException(string message, Exception innerException) : base(message, innerException) { }
}

public sealed record YtDlpDiagnostics(
    string ExecutablePath,
    int? ExitCode,
    string StandardError,
    bool StandardOutputWasEmpty,
    string? JsonParsingException,
    string? ProcessException = null);
