# ClipDL — Agent Instructions

## Project
ClipDL is a small Windows desktop application for downloading media from supported social-media URLs for personal use.

## Technology
- C# / .NET 10
- Avalonia 12
- MVVM
- Windows 11 x64 is the primary target
- CommunityToolkit.Mvvm
- YT-DLP for extraction/downloads; FFMPEG/FFPROBE for media processing and inspection

## Development Principles
- Keep the application simple and maintainable.
- Do not over-engineer or introduce abstractions without a concrete need.
- Prefer small, focused services and view models.
- Keep UI logic out of code-behind where practical.
- Reuse styles and design tokens instead of duplicating visual values.
- Do not add dependencies unless they provide a clear benefit.
- Keep changes within the requested scope and preserve unrelated work.
- See `PROJECT_SPEC.md` for current behavior and `README.md` for build/setup instructions.

## UI Rules
Preserve the dark interface, rounded surfaces, clear hierarchy, generous spacing,
and restrained blue accent. Reuse `Themes/DesignTokens.axaml` and existing styles.

The window is fixed at 1100 × 720, centered on startup, with minimize and close.
Do not add resizing, maximize, or fullscreen behavior.

Sidebar navigation: Download, History, Settings, Help.

## Downloader Rules
- Keep extraction/download logic in the shared YT-DLP workflow.
- Do not create separate platform-specific downloader implementations unless there is a demonstrated need.
- Do not implement DRM circumvention.
- Never execute arbitrary user-provided command-line arguments.
- Use direct process invocation with `ArgumentList`, hidden windows, cancellation,
  and process disposal; keep blocking work off the UI thread.
- Preserve operation coordination, final-path validation, and successful-download
  History behavior. Cancelled downloads must not enter History.
- Keep cancellation/shutdown cleanup limited to files owned by the operation;
  never broaden deletion to unrelated destination files.

## Portability
The single-EXE packaging prototype uses `Packaging/Publish-SingleExe.ps1`.
- Packaged tools: `%LOCALAPPDATA%\ClipDL\Components`.
- Packaged Settings/History: `%LOCALAPPDATA%\ClipDL\Data`.
- Native libraries use the .NET extraction cache, normally `%TEMP%\.net`.
- Development builds use `Tools/` and data beside their executable.

Use `ApplicationPaths`/`ToolPaths` rather than hardcoding storage paths. Preserve
user-updated tools. Do not introduce an installer or machine-wide configuration.
Republishing is separate from normal builds; do it only when requested.

## Quality
- Build code/UI changes with `dotnet build` and resolve introduced warnings/errors.
  Documentation-only changes do not require a build.
- Run relevant checks; no permanent automated test suite currently exists.
  Do not create a test suite unless requested. Remove temporary validation artifacts.
- Do not stop a running user instance just to replace locked build output.
- Keep project documentation consistent with intentional behavior changes.
- Update `SESSION_LOG.md` only for major milestones or when explicitly requested,
  not minor fixes. Do not rewrite previous entries unless asked.
- Keep binaries, generated builds, credentials, local data, and machine-specific
  configuration out of source control.
