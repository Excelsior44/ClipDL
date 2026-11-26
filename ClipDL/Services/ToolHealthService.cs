using System.Diagnostics;
using System.Text;
using ClipDL.Models;

namespace ClipDL.Services;

public sealed class ToolHealthService(ToolPaths paths)
{
    public async Task<ToolHealthSnapshot> RefreshAsync(CancellationToken cancellationToken = default)
    {
        var ytTask = GetInfoAsync("YT-DLP", paths.YtDlp, ["--version"], ParseYtDlpVersion, cancellationToken);
        var ffmpegTask = GetInfoAsync("FFMPEG", paths.Ffmpeg, ["-version"], ParseFfmpegVersion, cancellationToken);
        var ffprobeTask = GetInfoAsync("FFPROBE", paths.Ffprobe, ["-version"], ParseFfmpegVersion, cancellationToken);
        var runtimeTask = DetectJavaScriptRuntimeAsync(cancellationToken);
        await Task.WhenAll(ytTask, ffmpegTask, ffprobeTask, runtimeTask);
        var runtime = await runtimeTask;
        return new(await ytTask, await ffmpegTask, await ffprobeTask, runtime.Version, runtime.Detected);
    }

    private static async Task<ToolInfo> GetInfoAsync(string name, string path, string[] arguments,
        Func<string, string?> versionParser, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
            return new(name, path, ToolStatus.Missing, Detail: $"Expected at {path}");

        try
        {
            var result = await RunAsync(path, arguments, TimeSpan.FromSeconds(8), cancellationToken);
            var combined = string.Join(Environment.NewLine, result.StandardOutput, result.StandardError);
            var version = versionParser(combined);
            return result.ExitCode == 0 && !string.IsNullOrWhiteSpace(version)
                ? new(name, path, ToolStatus.Ready, version)
                : new(name, path, ToolStatus.Unavailable, Detail: "Could not read version");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(name, path, ToolStatus.Unavailable, Detail: "Version check timed out");
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"{name} health check failed: {exception}");
            return new(name, path, ToolStatus.Unavailable, Detail: "Could not start");
        }
    }

    private static async Task<(bool Detected, string Version)> DetectJavaScriptRuntimeAsync(CancellationToken cancellationToken)
    {
        try
        {
            var result = await RunAsync("deno", ["--version"], TimeSpan.FromSeconds(5), cancellationToken);
            var firstLine = FirstLine(result.StandardOutput);
            if (result.ExitCode == 0 && firstLine.StartsWith("deno ", StringComparison.OrdinalIgnoreCase))
                return (true, firstLine);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception exception) { Debug.WriteLine($"JavaScript runtime check: {exception.Message}"); }
        return (false, "Not detected");
    }

    private static string? ParseYtDlpVersion(string output) => FirstLine(output) is { Length: > 0 } line ? line : null;

    private static string? ParseFfmpegVersion(string output)
    {
        var line = FirstLine(output);
        if (string.IsNullOrWhiteSpace(line)) return null;
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 3 && parts[1].Equals("version", StringComparison.OrdinalIgnoreCase) ? parts[2] : null;
    }

    private static string FirstLine(string value) => value.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? string.Empty;

    internal static async Task<ProcessResult> RunAsync(string fileName, IReadOnlyList<string> arguments,
        TimeSpan timeout, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var argument in arguments) startInfo.ArgumentList.Add(argument);

        using var process = new Process { StartInfo = startInfo };
        if (!process.Start()) throw new InvalidOperationException($"Could not start {fileName}.");
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);
        var stdout = process.StandardOutput.ReadToEndAsync(timeoutSource.Token);
        var stderr = process.StandardError.ReadToEndAsync(timeoutSource.Token);
        try
        {
            await process.WaitForExitAsync(timeoutSource.Token);
            return new(process.ExitCode, await stdout, await stderr);
        }
        catch
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            throw;
        }
    }
}

public sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError);
