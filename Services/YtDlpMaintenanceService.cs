using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;

namespace ClipDL.Services;

public sealed class YtDlpMaintenanceService(ToolPaths paths, ToolHealthService healthService)
{
    private static readonly Uri LatestStableRelease = new("https://api.github.com/repos/yt-dlp/yt-dlp/releases/latest");
    public string? LastDiagnostics { get; private set; }

    public async Task<UpdateCheckResult> CheckForUpdateAsync(string? currentVersion, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(currentVersion))
            return new(false, null, "A usable YT-DLP installation is required before checking for updates.");

        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ClipDL", "1.0"));
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            using var response = await client.GetAsync(LatestStableRelease, cancellationToken);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var tag = document.RootElement.TryGetProperty("tag_name", out var value) ? value.GetString()?.TrimStart('v') : null;
            if (string.IsNullOrWhiteSpace(tag)) throw new JsonException("Stable release tag was missing.");
            LastDiagnostics = $"Current={currentVersion}; Latest={tag}; HTTP={(int)response.StatusCode}";
            return new(!string.Equals(currentVersion.TrimStart('v'), tag, StringComparison.OrdinalIgnoreCase), tag, null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (TaskCanceledException exception)
        {
            LastDiagnostics = exception.ToString();
            return new(false, null, "The update check timed out. Try again later.");
        }
        catch (HttpRequestException exception)
        {
            LastDiagnostics = exception.ToString();
            return new(false, null, "ClipDL could not reach the official YT-DLP release service.");
        }
        catch (Exception exception)
        {
            LastDiagnostics = exception.ToString();
            return new(false, null, "ClipDL could not read the latest stable release information.");
        }
    }

    public async Task<UpdateInstallResult> UpdateAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(paths.YtDlp)) return new(false, null, "YT-DLP is missing from ClipDL's components folder.");
        try
        {
            var result = await ToolHealthService.RunAsync(paths.YtDlp, ["--update-to", "stable@latest"],
                TimeSpan.FromMinutes(3), cancellationToken);
            LastDiagnostics = $"Exit={result.ExitCode}{Environment.NewLine}{result.StandardOutput}{Environment.NewLine}{result.StandardError}";
            if (result.ExitCode != 0) return new(false, null, MapUpdateError(result.StandardError));
            var info = (await healthService.RefreshAsync(cancellationToken)).YtDlp;
            return info.IsUsable
                ? new(true, info.Version, null)
                : new(false, null, "YT-DLP updated, but ClipDL could not verify the executable afterward.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException exception)
        {
            LastDiagnostics = exception.ToString();
            return new(false, null, "The YT-DLP update timed out. The existing executable was left in place.");
        }
        catch (UnauthorizedAccessException exception)
        {
            LastDiagnostics = exception.ToString();
            return new(false, null, "ClipDL cannot update YT-DLP because its components folder is read-only.");
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            LastDiagnostics = exception.ToString();
            return new(false, null, "ClipDL could not start the YT-DLP updater. The existing executable was left in place.");
        }
    }

    private static string MapUpdateError(string error)
    {
        var value = error.ToLowerInvariant();
        if (value.Contains("permission") || value.Contains("access is denied") || value.Contains("being used"))
            return "ClipDL could not replace YT-DLP. Check that its components folder is writable and the file is not locked.";
        if (value.Contains("timed out")) return "The YT-DLP update timed out. Try again later.";
        if (value.Contains("http") || value.Contains("network") || value.Contains("unable to download"))
            return "The YT-DLP updater could not reach the official stable release.";
        return "YT-DLP could not install the stable update. The existing executable remains available.";
    }
}

public sealed record UpdateCheckResult(bool IsUpdateAvailable, string? LatestVersion, string? Error);
public sealed record UpdateInstallResult(bool Succeeded, string? Version, string? Error);
