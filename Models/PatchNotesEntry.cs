namespace ClipDL.Models;

public sealed record PatchNotesEntry(
    string Version, string Date, IReadOnlyList<string> Features, IReadOnlyList<string> Bugfixes);
