namespace ClipDL.Services;

public sealed class ToolPaths
{
    public string ToolsDirectory { get; } = ApplicationPaths.ToolsDirectory;
    public string YtDlp { get; }
    public string Ffmpeg { get; }
    public string Ffprobe { get; }

    public ToolPaths()
    {
        YtDlp = Path.Combine(ToolsDirectory, "yt-dlp.exe");
        Ffmpeg = Path.Combine(ToolsDirectory, "ffmpeg.exe");
        Ffprobe = Path.Combine(ToolsDirectory, "ffprobe.exe");
    }
}
