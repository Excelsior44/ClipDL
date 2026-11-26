# ClipDL — Agent Instructions

Windows media downloader built with C# / .NET 10, Avalonia 12, and
CommunityToolkit.Mvvm. Windows 11 x64 is the primary target.

## Hard rules

- Keep changes within the request. Prefer focused services/view models and existing
  patterns; add dependencies or abstractions only for a concrete need.
- Preserve the fixed 1100 × 720 dark window, blue accents, and Download / History /
  Settings / Help navigation. Reuse ClipDL/Themes/DesignTokens.axaml.
- Use the shared YT-DLP workflow for extraction/downloads and FFMPEG/FFPROBE for
  processing. No DRM circumvention or arbitrary user-supplied command arguments.
- Preserve operation coordination, safe final paths, and successful-download
  History. Cancelled operations must not enter History. Cleanup must stay limited
  to files owned by the operation.
- Keep UI work on the dispatcher thread and blocking work off it. Use safe process
  arguments, cancellation, hidden child windows, and process disposal.

## Repository layout

- ClipDL/: app project, source, assets, third-party notices, and developer tools.
- docs/PROJECT_SPEC.md: current scope and behavior.
- docs/LICENSE_AUDIT.md: dependency licensing findings and remaining release work.
- Packaging/: single-EXE publishing script and instructions.
- .agents/skills/: focused workflows listed below.
- README.md: developer setup and repository-level commands.

## Commands

Run from the repository root:

```powershell
dotnet restore ClipDL.slnx
dotnet build ClipDL.slnx
dotnet run --project ClipDL/ClipDL.csproj
```

Republish only when requested:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Packaging/Publish-SingleExe.ps1
```

The packaged EXE stays at bin/SingleExe/ClipDL.exe. If a running development
instance locks build output, use a temporary output directory; do not stop the
user's instance. Remove temporary validation output after checking it.

## Runtime paths

Use ApplicationPaths/ToolPaths instead of hardcoding paths.

- Packaged tools: %LOCALAPPDATA%\ClipDL\Components; preserve user-updated tools.
- Packaged Settings/History: %LOCALAPPDATA%\ClipDL\Data.
- Licenses: %LOCALAPPDATA%\ClipDL\Licenses, including development runs.
- Native libraries: .NET extraction cache, normally %TEMP%\.net.
- Development tools/data: beside the built executable; source tools live in
  ClipDL/Tools/ and are not committed.

Do not introduce an installer or machine-wide configuration.

## Agent skills

Use the relevant project skill when its workflow applies:

- .agents/skills/csharp-async/SKILL.md: asynchronous media/process work and cancellation.
- .agents/skills/avalonia-ui/SKILL.md: AXAML, bindings, and MVVM UI changes.
- .agents/skills/powershell-windows/SKILL.md: build/publish scripts and Windows file operations.

## Validation and documentation

- Build code/UI changes and resolve introduced warnings/errors. Documentation-only
  edits do not require a build.
- No permanent test suite exists. Add one only when requested; do not create empty
  test projects, CI scaffolding, or temporary validation code in source folders.
- Keep documentation consistent with intentional behavior and path changes.
- Update SESSION_LOG.md only for major milestones or explicit requests; preserve
  earlier entries unless asked to rewrite them. This file remains local-only.
- Keep generated binaries, credentials, app data, and machine-specific settings
  out of source control. Commit or push only when requested.
