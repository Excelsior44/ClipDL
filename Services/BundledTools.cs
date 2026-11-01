using System.Diagnostics;
using System.IO.Compression;

namespace ClipDL.Services;

// Only packaged builds contain the archive. Development builds continue to use Tools/.
internal static class BundledTools
{
    private static readonly string[] ToolNames = ["yt-dlp.exe", "ffmpeg.exe", "ffprobe.exe"];

    public static void EnsureAvailable()
    {
        if (!ApplicationPaths.IsPackaged) return;

        var directory = ApplicationPaths.ToolsDirectory;
        Directory.CreateDirectory(directory);
        using var startupLock = AcquireLock(Path.Combine(directory, ".prepare.lock"));
        using var resource = typeof(BundledTools).Assembly.GetManifestResourceStream("ClipDL.BundledTools.zip")
            ?? throw new IOException("The ClipDL package is missing its bundled media tools.");
        using var archive = new ZipArchive(resource, ZipArchiveMode.Read);

        foreach (var name in ToolNames)
        {
            var target = Path.Combine(directory, name);
            // Keep manually updated tools across app restarts; restore missing/empty files.
            if (File.Exists(target) && new FileInfo(target).Length > 0) continue;

            var entry = archive.GetEntry(name)
                ?? throw new IOException($"The ClipDL package is missing {name}.");
            if (entry.Length == 0) throw new IOException($"The bundled {name} is empty.");
            var temporary = Path.Combine(directory, $".{name}.{Guid.NewGuid():N}.tmp");
            try
            {
                using (var input = entry.Open())
                using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    input.CopyTo(output);
                    output.Flush(flushToDisk: true);
                }
                if (new FileInfo(temporary).Length != entry.Length)
                    throw new IOException($"ClipDL could not fully extract {name}.");
                File.Move(temporary, target, overwrite: true);
            }
            finally
            {
                try { if (File.Exists(temporary)) File.Delete(temporary); }
                catch (IOException exception) { Debug.WriteLine(exception); }
                catch (UnauthorizedAccessException exception) { Debug.WriteLine(exception); }
            }
        }
    }

    private static FileStream AcquireLock(string path)
    {
        var timer = Stopwatch.StartNew();
        while (true)
        {
            try { return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) when (timer.Elapsed < TimeSpan.FromSeconds(30))
            {
                Thread.Sleep(100);
            }
        }
    }
}
