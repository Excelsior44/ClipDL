using System.Diagnostics;
using System.Globalization;
using System.Text;
using ClipDL.Models;

namespace ClipDL.Services;

public sealed class MediaDownloadService
{
    private const string ProgressPrefix = "CLIPDL_PROGRESS|";
    private const string ProcessingPrefix = "CLIPDL_PROCESSING|";
    private const string FinalPathPrefix = "CLIPDL_FINAL_PATH:";
    private const string TemporaryDirectoryName = ".clipdl-temporary";

    private readonly string _ytDlpPath;
    private readonly string _ffmpegPath;
    private readonly string _toolsDirectory;

    public MediaDownloadService(ToolPaths paths)
    {
        _ytDlpPath = paths.YtDlp;
        _ffmpegPath = paths.Ffmpeg;
        _toolsDirectory = paths.ToolsDirectory;
    }

    public DownloadDiagnostics? LastDiagnostics { get; private set; }

    public async Task<DownloadResult> DownloadAsync(
        DownloadRequest request,
        IProgress<DownloadProgress> progress,
        CancellationToken cancellationToken,
        CancellationToken explicitCancellationToken = default)
    {
        EnsureRequiredTools();
        progress.Report(new DownloadProgress(DownloadState.Preparing));

        var temporaryFiles = TemporaryFileScope.Create(request.DestinationDirectory);
        var startInfo = CreateStartInfo(request, temporaryFiles.DirectoryPath);
        using var process = new Process { StartInfo = startInfo };
        var errors = new List<string>();
        var telemetry = new ProgressTelemetry();
        string? rawMarkerLine = null;
        string? reportedPath = null;
        string? normalizedPath = null;

        void ReportProcessing()
        {
            telemetry.Reset();
            progress.Report(new DownloadProgress(DownloadState.Processing));
        }

        bool TryReportProgress(string line)
        {
            if (line.StartsWith(ProgressPrefix, StringComparison.Ordinal))
            {
                temporaryFiles.TrackProgressPath(line);
                progress.Report(telemetry.Parse(line));
            }
            else if (line.StartsWith(ProcessingPrefix, StringComparison.Ordinal)) ReportProcessing();
            else return false;
            return true;
        }

        try
        {
            if (!process.Start())
            {
                throw new MediaDownloadException("ClipDL could not start YT-DLP.");
            }

            var stdoutTask = ConsumeLinesAsync(
                process.StandardOutput,
                line =>
                {
                    if (TryReportProgress(line)) return;
                    if (line.StartsWith(FinalPathPrefix, StringComparison.Ordinal))
                    {
                        rawMarkerLine = line;
                        reportedPath = line[FinalPathPrefix.Length..].Trim();
                    }
                },
                cancellationToken);

            var stderrTask = ConsumeLinesAsync(
                process.StandardError,
                line =>
                {
                    if (TryReportProgress(line)) return;

                    errors.Add(line);
                    if (line.Contains("[Merger]", StringComparison.OrdinalIgnoreCase) ||
                        line.Contains("[ffmpeg]", StringComparison.OrdinalIgnoreCase) ||
                        line.Contains("Post-process", StringComparison.OrdinalIgnoreCase))
                    {
                        ReportProcessing();
                    }
                },
                cancellationToken);

            try
            {
                await process.WaitForExitAsync(cancellationToken);
                await Task.WhenAll(stdoutTask, stderrTask);
            }
            catch (OperationCanceledException)
            {
                TryTerminate(process);
                await WaitForReadersAfterCancellationAsync(stdoutTask, stderrTask);
                if (explicitCancellationToken.IsCancellationRequested)
                {
                    await temporaryFiles.DeleteFilesCreatedByThisOperationAsync(reportedPath);
                }
                LastDiagnostics = new DownloadDiagnostics(_ytDlpPath, process.HasExited ? process.ExitCode : null,
                    string.Join(Environment.NewLine, errors), rawMarkerLine, reportedPath, null,
                    request.DestinationDirectory, true, null);
                throw;
            }

            var standardError = string.Join(Environment.NewLine, errors);
            if (process.ExitCode != 0)
            {
                LastDiagnostics = new DownloadDiagnostics(
                    _ytDlpPath, process.ExitCode, standardError, rawMarkerLine, reportedPath, null,
                    request.DestinationDirectory, false, null);
                throw new MediaDownloadException(ToFriendlyError(standardError));
            }

            normalizedPath = NormalizeFinalPath(reportedPath, request.DestinationDirectory);
            LastDiagnostics = new DownloadDiagnostics(
                _ytDlpPath, process.ExitCode, standardError, rawMarkerLine, reportedPath, normalizedPath,
                request.DestinationDirectory, false, null);

            if (normalizedPath is null || !File.Exists(normalizedPath))
            {
                throw new MediaDownloadException("YT-DLP finished, but ClipDL could not locate the completed file.");
            }

            progress.Report(new DownloadProgress(DownloadState.Completed, 100));
            return new DownloadResult(normalizedPath);
        }
        catch (MediaDownloadException)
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
            LastDiagnostics = new DownloadDiagnostics(
                _ytDlpPath, process.HasExited ? process.ExitCode : null,
                string.Join(Environment.NewLine, errors), rawMarkerLine, reportedPath, normalizedPath,
                request.DestinationDirectory, false, exception.ToString());
            throw new MediaDownloadException(
                "ClipDL could not start or communicate with YT-DLP. Check the portable tools and try again.", exception);
        }
        finally
        {
            temporaryFiles.DeleteTemporaryRootIfCreatedAndEmpty();
        }
    }

    public void OpenDownloadsFolder(string destinationDirectory)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = destinationDirectory,
            UseShellExecute = true,
        });
    }

    private ProcessStartInfo CreateStartInfo(DownloadRequest request, string temporaryDirectory)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = _ytDlpPath,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        startInfo.ArgumentList.Add("--no-playlist");
        startInfo.ArgumentList.Add("--progress");
        startInfo.ArgumentList.Add("--newline");
        startInfo.ArgumentList.Add("--windows-filenames");
        startInfo.ArgumentList.Add("--encoding");
        startInfo.ArgumentList.Add("utf-8");
        startInfo.ArgumentList.Add("--no-overwrites");
        startInfo.ArgumentList.Add("--ffmpeg-location");
        startInfo.ArgumentList.Add(_toolsDirectory);
        startInfo.ArgumentList.Add("--paths");
        startInfo.ArgumentList.Add("home:" + request.DestinationDirectory);
        startInfo.ArgumentList.Add("--paths");
        startInfo.ArgumentList.Add("temp:" + temporaryDirectory);
        AddMediaArguments(startInfo, request);
        startInfo.ArgumentList.Add("--output");
        startInfo.ArgumentList.Add("%(title).180B [%(id)s].%(ext)s");
        startInfo.ArgumentList.Add("--progress-template");
        startInfo.ArgumentList.Add("download:" + ProgressPrefix +
            "%(progress.status)s|%(info.format_id)s|%(progress.downloaded_bytes)s|%(progress.total_bytes)s|" +
            "%(progress.total_bytes_estimate)s|%(progress.speed)s|%(progress.eta)s|%(progress.filename)s");
        startInfo.ArgumentList.Add("--progress-template");
        startInfo.ArgumentList.Add("postprocess:" + ProcessingPrefix + "%(progress.status)s");
        startInfo.ArgumentList.Add("--print");
        startInfo.ArgumentList.Add("after_move:" + FinalPathPrefix + "%(filepath)s");
        startInfo.ArgumentList.Add(request.Url);
        return startInfo;
    }

    private static void AddMediaArguments(ProcessStartInfo startInfo, DownloadRequest request)
    {
        startInfo.ArgumentList.Add("--format");
        if (request.MediaType == DownloadMediaType.Video)
        {
            startInfo.ArgumentList.Add(BuildVideoFormatSelector(request.MaximumVideoHeight));
            startInfo.ArgumentList.Add("--merge-output-format");
            startInfo.ArgumentList.Add("mp4/mkv");
            return;
        }

        startInfo.ArgumentList.Add("bestaudio/best");
        startInfo.ArgumentList.Add("--extract-audio");
        startInfo.ArgumentList.Add("--audio-format");
        startInfo.ArgumentList.Add(request.AudioFormat switch
        {
            AudioOutputFormat.Mp3 => "mp3",
            AudioOutputFormat.M4A => "m4a",
            _ => "best",
        });
        if (request.AudioFormat == AudioOutputFormat.Mp3)
        {
            startInfo.ArgumentList.Add("--audio-quality");
            startInfo.ArgumentList.Add("0");
        }
    }

    private void EnsureRequiredTools()
    {
        if (!File.Exists(_ytDlpPath))
        {
            throw new MediaDownloadException("YT-DLP is missing from ClipDL's components folder.");
        }
        if (!File.Exists(_ffmpegPath))
        {
            throw new MediaDownloadException("FFMPEG is missing from ClipDL's components folder. It is required to merge video and audio.");
        }
    }

    private static string BuildVideoFormatSelector(int? maximumHeight) => maximumHeight is int height
        ? $"b[height={height}][ext=mp4]/" +
          $"bv*[height<={height}][vcodec^=avc1][ext=mp4]+ba[acodec^=mp4a][ext=m4a]/" +
          $"bv*[height<={height}]+ba/b[height<={height}]/b"
        : "bv*[vcodec^=avc1][ext=mp4]+ba[acodec^=mp4a][ext=m4a]/bv*+ba/b";

    private static string? NormalizeFinalPath(string? reportedPath, string destinationDirectory)
    {
        if (string.IsNullOrWhiteSpace(reportedPath)) return null;
        try
        {
            var path = reportedPath.Trim();
            if (path.Length >= 2 && path[0] == '"' && path[^1] == '"')
            {
                path = path[1..^1];
            }
            if (!Path.IsPathFullyQualified(path))
            {
                path = Path.Combine(destinationDirectory, path);
            }
            var fullPath = Path.GetFullPath(path);
            var destination = Path.GetFullPath(destinationDirectory);
            var relative = Path.GetRelativePath(destination, fullPath);
            if (Path.IsPathRooted(relative) || relative.Equals("..", StringComparison.Ordinal) ||
                relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)) return null;
            return fullPath;
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            Debug.WriteLine(exception);
            return null;
        }
    }

    private static long? ParseLong(string[] values, int index) =>
        index < values.Length && long.TryParse(values[index], NumberStyles.Any, CultureInfo.InvariantCulture, out var value)
            ? value : null;

    private static int? ParseInt(string[] values, int index) =>
        index < values.Length && int.TryParse(values[index], NumberStyles.Any, CultureInfo.InvariantCulture, out var value)
            ? value : null;

    private static double? ParseDouble(string[] values, int index) =>
        index < values.Length && double.TryParse(values[index], NumberStyles.Any, CultureInfo.InvariantCulture, out var value)
            ? value : null;

    private sealed class ProgressTelemetry
    {
        private readonly object _sync = new();
        private string? _transferId;
        private long? _lastDownloadedBytes;
        private long? _exactTotalBytes;
        private long? _estimatedTotalBytes;
        private double? _bytesPerSecond;

        public DownloadProgress Parse(string line)
        {
            var values = line[ProgressPrefix.Length..].Split('|');
            var transferId = ParseText(values, 1);
            var downloaded = ParseLong(values, 2);
            var exactTotal = Positive(ParseLong(values, 3));
            var estimatedTotal = Positive(ParseLong(values, 4));
            var speed = Positive(ParseDouble(values, 5));
            var eta = ParseInt(values, 6);

            lock (_sync)
            {
                var transferChanged =
                    (_transferId is not null && transferId is not null &&
                     !string.Equals(_transferId, transferId, StringComparison.Ordinal)) ||
                    (_lastDownloadedBytes is long previous && downloaded is long current && current < previous);

                if (transferChanged)
                {
                    ResetCore();
                }

                _transferId = transferId ?? _transferId;
                _lastDownloadedBytes = downloaded ?? _lastDownloadedBytes;
                _exactTotalBytes = exactTotal ?? _exactTotalBytes;
                _estimatedTotalBytes = estimatedTotal ?? _estimatedTotalBytes;
                _bytesPerSecond = speed ?? _bytesPerSecond;

                var total = _exactTotalBytes ?? _estimatedTotalBytes;
                double? percentage = downloaded is long currentBytes && total is > 0
                    ? Math.Clamp(currentBytes * 100d / total.Value, 0, 100)
                    : null;

                return new DownloadProgress(
                    DownloadState.Downloading,
                    percentage,
                    downloaded,
                    total,
                    _bytesPerSecond,
                    eta);
            }
        }

        public void Reset()
        {
            lock (_sync)
            {
                ResetCore();
            }
        }

        private void ResetCore()
        {
            _transferId = null;
            _lastDownloadedBytes = null;
            _exactTotalBytes = null;
            _estimatedTotalBytes = null;
            _bytesPerSecond = null;
        }

        private static string? ParseText(string[] values, int index)
        {
            if (index >= values.Length || string.IsNullOrWhiteSpace(values[index]) ||
                values[index].Equals("NA", StringComparison.OrdinalIgnoreCase) ||
                values[index].Equals("None", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return values[index];
        }

        private static long? Positive(long? value) => value is > 0 ? value : null;
        private static double? Positive(double? value) => value is > 0 ? value : null;
    }

    private static async Task ConsumeLinesAsync(
        StreamReader reader,
        Action<string> consume,
        CancellationToken cancellationToken)
    {
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            consume(line);
        }
    }

    private static void TryTerminate(Process process)
    {
        try
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception) { }
    }

    private static async Task WaitForReadersAfterCancellationAsync(params Task[] readers)
    {
        try { await Task.WhenAll(readers).WaitAsync(TimeSpan.FromSeconds(2)); }
        catch (Exception) { }
    }

    private sealed class TemporaryFileScope
    {
        private readonly object _sync = new();
        private readonly string _destinationDirectory;
        private readonly HashSet<string> _destinationFilesPresentBeforeDownload;
        private readonly HashSet<string> _filesPresentBeforeDownload;
        private readonly HashSet<string> _directoriesPresentBeforeDownload;
        private readonly HashSet<string> _reportedTransferPaths = new(StringComparer.OrdinalIgnoreCase);
        private readonly bool _directoryExisted;

        private TemporaryFileScope(string destinationDirectory, string directoryPath,
            HashSet<string> destinationFilesPresentBeforeDownload, HashSet<string> filesPresentBeforeDownload,
            HashSet<string> directoriesPresentBeforeDownload, bool directoryExisted)
        {
            _destinationDirectory = destinationDirectory;
            DirectoryPath = directoryPath;
            _destinationFilesPresentBeforeDownload = destinationFilesPresentBeforeDownload;
            _filesPresentBeforeDownload = filesPresentBeforeDownload;
            _directoriesPresentBeforeDownload = directoriesPresentBeforeDownload;
            _directoryExisted = directoryExisted;
        }

        public string DirectoryPath { get; }

        public static TemporaryFileScope Create(string destinationDirectory)
        {
            var destination = Path.GetFullPath(destinationDirectory);
            var directoryPath = Path.GetFullPath(Path.Combine(destination, TemporaryDirectoryName));
            var relative = Path.GetRelativePath(destination, directoryPath);
            if (Path.IsPathRooted(relative) || relative.Equals("..", StringComparison.Ordinal) ||
                relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                throw new MediaDownloadException("ClipDL could not prepare its temporary download folder.");
            }

            var directoryExisted = Directory.Exists(directoryPath);
            var destinationFiles = Directory.EnumerateFiles(destination, "*", SearchOption.TopDirectoryOnly)
                .Select(Path.GetFullPath)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var existingFiles = directoryExisted
                ? Directory.EnumerateFiles(directoryPath, "*", SearchOption.AllDirectories)
                    .Select(Path.GetFullPath)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase)
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var existingDirectories = directoryExisted
                ? Directory.EnumerateDirectories(directoryPath, "*", SearchOption.AllDirectories)
                    .Select(Path.GetFullPath)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase)
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Directory.CreateDirectory(directoryPath);
            return new TemporaryFileScope(destination, directoryPath, destinationFiles, existingFiles,
                existingDirectories, directoryExisted);
        }

        public void TrackProgressPath(string progressLine)
        {
            try
            {
                var values = progressLine[ProgressPrefix.Length..].Split('|');
                if (values.Length <= 7 || string.IsNullOrWhiteSpace(values[7]) ||
                    values[7].Equals("NA", StringComparison.OrdinalIgnoreCase)) return;

                var path = values[7].Trim().Trim('"');
                if (!Path.IsPathFullyQualified(path)) path = Path.Combine(_destinationDirectory, path);
                var fullPath = Path.GetFullPath(path);
                if (!IsInside(fullPath, _destinationDirectory) && !IsInside(fullPath, DirectoryPath)) return;
                lock (_sync) _reportedTransferPaths.Add(CanonicalArtifactPath(fullPath));
            }
            catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
            {
                Debug.WriteLine($"ClipDL could not track a YT-DLP transfer path: {exception.Message}");
            }
        }

        public async Task DeleteFilesCreatedByThisOperationAsync(string? reportedFinalPath)
        {
            for (var attempt = 1; attempt <= 3; attempt++)
            {
                DeleteOwnedFilesOnce(reportedFinalPath);
                if (!HasOwnedFilesRemaining(reportedFinalPath)) return;
                if (attempt < 3) await Task.Delay(100);
            }
        }

        private void DeleteOwnedFilesOnce(string? reportedFinalPath)
        {
            try
            {
                if (Directory.Exists(DirectoryPath))
                {
                    foreach (var file in Directory.EnumerateFiles(DirectoryPath, "*", SearchOption.AllDirectories))
                    {
                        var fullPath = Path.GetFullPath(file);
                        if (!_filesPresentBeforeDownload.Contains(fullPath) && IsInside(fullPath, DirectoryPath))
                            TryDeleteFile(fullPath);
                    }

                    foreach (var directory in Directory.EnumerateDirectories(DirectoryPath, "*", SearchOption.AllDirectories)
                                 .OrderByDescending(path => path.Length))
                    {
                        var fullPath = Path.GetFullPath(directory);
                        if (!_directoriesPresentBeforeDownload.Contains(fullPath) && IsInside(fullPath, DirectoryPath))
                            TryDeleteEmptyDirectory(fullPath);
                    }
                }

                var finalPath = NormalizeFinalPath(reportedFinalPath, _destinationDirectory);
                foreach (var file in Directory.EnumerateFiles(_destinationDirectory, "*", SearchOption.TopDirectoryOnly))
                {
                    var fullPath = Path.GetFullPath(file);
                    if (!_destinationFilesPresentBeforeDownload.Contains(fullPath) &&
                        !string.Equals(fullPath, finalPath, StringComparison.OrdinalIgnoreCase) &&
                        IsTrackedArtifact(fullPath)) TryDeleteFile(fullPath);
                }

                DeleteTemporaryRootIfCreatedAndEmpty();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"ClipDL could not clean its cancelled-download files: {exception}");
            }
        }

        private bool HasOwnedFilesRemaining(string? reportedFinalPath)
        {
            try
            {
                if (Directory.Exists(DirectoryPath) &&
                    Directory.EnumerateFiles(DirectoryPath, "*", SearchOption.AllDirectories)
                        .Select(Path.GetFullPath).Any(path => !_filesPresentBeforeDownload.Contains(path))) return true;

                var finalPath = NormalizeFinalPath(reportedFinalPath, _destinationDirectory);
                return Directory.EnumerateFiles(_destinationDirectory, "*", SearchOption.TopDirectoryOnly)
                    .Select(Path.GetFullPath)
                    .Any(path => !_destinationFilesPresentBeforeDownload.Contains(path) &&
                                 !string.Equals(path, finalPath, StringComparison.OrdinalIgnoreCase) &&
                                 IsTrackedArtifact(path));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"ClipDL could not verify cancelled-download cleanup: {exception.Message}");
                return false;
            }
        }

        public void DeleteTemporaryRootIfCreatedAndEmpty()
        {
            if (!_directoryExisted) TryDeleteEmptyDirectory(DirectoryPath);
        }

        private bool IsTrackedArtifact(string path)
        {
            var canonicalPath = CanonicalArtifactPath(path);
            lock (_sync) return _reportedTransferPaths.Contains(canonicalPath);
        }

        private static string CanonicalArtifactPath(string path)
        {
            var value = Path.GetFullPath(path);
            while (value.EndsWith(".part", StringComparison.OrdinalIgnoreCase) ||
                   value.EndsWith(".ytdl", StringComparison.OrdinalIgnoreCase))
                value = Path.ChangeExtension(value, null);
            return value;
        }

        private static bool IsInside(string path, string directory)
        {
            var relative = Path.GetRelativePath(directory, path);
            return !Path.IsPathRooted(relative) && !relative.Equals("..", StringComparison.Ordinal) &&
                   !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
        }

        private static void TryDeleteFile(string path)
        {
            try { File.Delete(path); }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"ClipDL could not delete cancelled-download artifact '{path}': {exception.Message}");
            }
        }

        private static void TryDeleteEmptyDirectory(string path)
        {
            try
            {
                if (!Directory.EnumerateFileSystemEntries(path).Any()) Directory.Delete(path);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"ClipDL could not remove temporary directory '{path}': {exception.Message}");
            }
        }
    }

    private static string ToFriendlyError(string error)
    {
        var value = error.ToLowerInvariant();
        if (YtDlpErrors.GetCommonMessage(value) is { } commonMessage) return commonMessage;
        if (value.Contains("requested format") || value.Contains("format is not available"))
            return "The selected quality is not available. Analyze the link again or choose another quality.";
        if (value.Contains("ffmpeg") || value.Contains("merg"))
            return "FFMPEG could not finish processing the downloaded media.";
        if (value.Contains("network") || value.Contains("timed out") || value.Contains("unable to download") ||
            value.Contains("connection") || value.Contains("http error"))
            return "The download could not reach the media site. Check your connection and try again.";
        return "ClipDL couldn't complete this media download.";
    }
}

public sealed class MediaDownloadException : Exception
{
    public MediaDownloadException(string message) : base(message) { }
    public MediaDownloadException(string message, Exception innerException) : base(message, innerException) { }
}

public sealed record DownloadDiagnostics(
    string ExecutablePath,
    int? ExitCode,
    string StandardError,
    string? RawFinalPathMarker,
    string? ReportedFinalPath,
    string? NormalizedFinalPath,
    string DestinationDirectory,
    bool WasCancelled,
    string? ProcessException);
