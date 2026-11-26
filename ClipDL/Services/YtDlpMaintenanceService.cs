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
        (string Version, string License, string Notices)? prepared = null;
        var updaterStarted = false;
        var noticesSaved = false;
        try
        {
            var release = await CheckForUpdateAsync("installed", cancellationToken);
            if (release.Error is not null) return new(false, null, release.Error);
            var version = release.LatestVersion!;
            if (!System.Text.RegularExpressions.Regex.IsMatch(version, @"^\d{4}\.\d{2}\.\d{2}$"))
                return new(false, null, "The stable release version could not be verified.");
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            var source = $"https://raw.githubusercontent.com/yt-dlp/yt-dlp/{version}/";
            var license = await client.GetStringAsync(source + "LICENSE", cancellationToken);
            var notices = await client.GetStringAsync(source + "THIRD_PARTY_LICENSES.txt", cancellationToken);
            if (!license.Contains("Unlicense", StringComparison.OrdinalIgnoreCase) ||
                !notices.Contains("THIRD-PARTY LICENSES", StringComparison.OrdinalIgnoreCase))
                return new(false, null, "The release's license documents could not be verified. YT-DLP was not updated.");
            prepared = (version, license, notices);
            LicenseFiles.EnsureAvailable();
            // Check storage before allowing the executable updater to run.
            var probe = Path.Combine(ApplicationPaths.LicensesDirectory, Guid.NewGuid().ToString("N") + ".tmp");
            try { await File.WriteAllTextAsync(probe, string.Empty, cancellationToken); }
            finally { if (File.Exists(probe)) File.Delete(probe); }

            updaterStarted = true;
            var result = await ToolHealthService.RunAsync(paths.YtDlp, ["--update-to", $"stable@{version}"],
                TimeSpan.FromMinutes(3), cancellationToken);
            LastDiagnostics = $"Exit={result.ExitCode}{Environment.NewLine}{result.StandardOutput}{Environment.NewLine}{result.StandardError}";
            if (result.ExitCode != 0) return new(false, null, MapUpdateError(result.StandardError));
            var info = (await healthService.RefreshAsync(CancellationToken.None)).YtDlp;
            if (!info.IsUsable || info.Version != version)
                return new(false, info.Version, "ClipDL could not verify the expected YT-DLP version after updating. Its license documents were not replaced.");
            // Finish local notice writes even if cancellation arrives after replacement.
            LicenseFiles.Write("YT-DLP-LICENSE.txt", license);
            LicenseFiles.Write("YT-DLP-THIRD-PARTY-LICENSES.txt", notices);
            LicenseFiles.Write("YT-DLP-VERSION.txt", $"YT-DLP {version}{Environment.NewLine}License documents: {source}{Environment.NewLine}");
            noticesSaved = true;
            return new(true, info.Version, null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException exception)
        {
            LastDiagnostics = exception.ToString();
            return new(false, null, "The YT-DLP update timed out. Refresh tool health to check the installed version.");
        }
        catch (UnauthorizedAccessException exception)
        {
            LastDiagnostics = exception.ToString();
            return new(false, null, "ClipDL could not write the YT-DLP executable or its license documents. Check permissions and refresh tool health.");
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            LastDiagnostics = exception.ToString();
            return new(false, null, "The YT-DLP update or its license preparation did not complete. Refresh tool health to check the installed version.");
        }
        finally
        {
            // The updater may have replaced itself just before cancellation/failure.
            if (updaterStarted && !noticesSaved && prepared is { } documents)
            {
                try
                {
                    var installed = await ToolHealthService.RunAsync(paths.YtDlp, ["--version"],
                        TimeSpan.FromSeconds(8), CancellationToken.None);
                    if (installed.ExitCode == 0 && installed.StandardOutput.Trim() == documents.Version)
                    {
                        LicenseFiles.Write("YT-DLP-LICENSE.txt", documents.License);
                        LicenseFiles.Write("YT-DLP-THIRD-PARTY-LICENSES.txt", documents.Notices);
                        LicenseFiles.Write("YT-DLP-VERSION.txt", $"YT-DLP {documents.Version}{Environment.NewLine}");
                    }
                }
                catch (Exception exception)
                {
                    LastDiagnostics += $"{Environment.NewLine}License reconciliation failed: {exception}";
                    Debug.WriteLine(exception);
                }
            }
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
