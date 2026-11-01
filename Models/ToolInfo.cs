namespace ClipDL.Models;

public sealed record ToolInfo(string Name, string Path, ToolStatus Status, string? Version = null, string? Detail = null)
{
    public bool Exists => File.Exists(Path);
    public bool IsUsable => Status == ToolStatus.Ready;
    public string StatusText => Status switch
    {
        ToolStatus.Checking => "Checking",
        ToolStatus.Ready => "Ready",
        ToolStatus.Missing => "Missing",
        _ => "Unavailable",
    };
    public string VersionText => Version ?? Detail ?? "Version unavailable";
    public string ShortVersionText => Version is { } version &&
        System.Version.TryParse(version.Split('-', 2)[0], out var release)
            ? release.ToString()
            : VersionText;
}

public enum ToolStatus { Checking, Ready, Missing, Unavailable }

public sealed record ToolHealthSnapshot(ToolInfo YtDlp, ToolInfo Ffmpeg, ToolInfo Ffprobe, string JavaScriptRuntime, bool HasJavaScriptRuntime);
