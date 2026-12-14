namespace ClipDL.Models;

public sealed record PatchNotesEntry(
    string Version, string Date, IReadOnlyList<string> Features, IReadOnlyList<string> Bugfixes,
    string? ReleaseTitle = null)
{
    public bool HasReleaseTitle => !string.IsNullOrWhiteSpace(ReleaseTitle);
    public bool HasBugfixes => Bugfixes.Count > 0;
}
