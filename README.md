# ClipDL

**Media. Made. Simple.**

ClipDL is a Windows desktop application for downloading single media links for
personal use. It uses YT-DLP for extraction and downloading, and FFMPEG for
merging and audio processing.

**Status:** working development application with a single-EXE packaging prototype.
Public binary release preparation and clean-machine validation are still pending.

## Features

- Analyze a public media link and preview its available metadata and quality choices.
- Download video, or extract MP3, M4A, or best-available source audio.
- Prefer MP4-compatible options with MKV fallback for other stream combinations.
- See download progress, transferred size, total size, speed, and processing state.
- Cancel active downloads with cleanup of files owned by that operation.
- Choose a download folder and optionally open it after a successful download.
- Browse successful-download History with Open File, Open Folder, Remove, and Clear actions.
- Check tool health and manually check for or install a stable YT-DLP update.
- Read Documentation & FAQ, Patch Notes, and About inside the Help page.

The interface uses Avalonia and MVVM, with a fixed 1100 × 720 window.
Windows 11 x64 is the primary target.

## Supported Media

The shared YT-DLP workflow targets YouTube, X / Twitter, Instagram, and TikTok,
with best-effort support for other YT-DLP-supported single-media links.
Availability depends on the website, network access, and installed YT-DLP version.
End-to-end TikTok validation has not yet been confirmed in the development environment.

Playlists, queues, batches, parallel downloads, authentication/cookies, and DRM
circumvention are not implemented. The analyzed container badge is metadata,
not a guarantee of the final output extension.

## Developer Setup

Requirements:

- Windows 11 x64.
- The [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).
- The three Windows tool executables listed in [ClipDL/Tools/README.md](ClipDL/Tools/README.md).

VS Code or another editor is sufficient. Visual Studio and C++ Build Tools are
not required for the current build and packaging workflow.

Tool binaries are intentionally excluded from Git. Before running download
features or publishing the single EXE, prepare:

```text
ClipDL/Tools/
├── README.md
├── yt-dlp.exe
├── ffmpeg.exe
└── ffprobe.exe
```

From the repository root:

```powershell
dotnet restore
dotnet build
dotnet run --project ClipDL/ClipDL.csproj
```

Close a running development instance before rebuilding its executable.
The UI can open without the media tools, but affected operations will report
missing components.

## Continuous Integration

GitHub Actions runs Windows Debug and Release builds on pushes to `main` and pull
requests targeting `main`. Restore audits direct and transitive NuGet dependencies; any
reported vulnerability, audit warning, or compiler warning fails validation.
The workflow can also be started manually from the Actions tab.

Dependabot checks NuGet packages and GitHub Actions weekly on Mondays at 09:00
Europe/Sofia and opens update PRs. Related Avalonia packages are grouped together.
Updates are not merged automatically. Bundled YT-DLP/FFMPEG/FFPROBE executables
are outside these checks.

These checks do not run media downloads, publish the single EXE, or replace UI
testing. There is no automated test suite or formatting gate yet. After the
workflow is merged into `main`, configure its status check as required before
merging PRs if supported by the repository's plan and settings.

## Build the Single-EXE Prototype

With the development tools present in ClipDL/Tools/, run from the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Packaging/Publish-SingleExe.ps1
```

Output: **bin/SingleExe/ClipDL.exe**.

The prototype includes the .NET runtime, Avalonia components, YT-DLP, FFMPEG,
and FFPROBE. A user of that package does not separately install .NET or download
the media tools. Republish after code changes to update the packaged EXE.

See [Packaging/README.md](Packaging/README.md) for packaging behavior and release
limitations. Generated executables belong in GitHub Releases when ready for
distribution, not in the source repository.

## Storage and Removal

| Files | Development build | Single-EXE package |
| --- | --- | --- |
| Media tools | `Tools/` beside the built executable | `%LOCALAPPDATA%\ClipDL\Components` |
| Settings and History | Beside the built executable | `%LOCALAPPDATA%\ClipDL\Data` |
| Licenses and notices | `%LOCALAPPDATA%\ClipDL\Licenses` | `%LOCALAPPDATA%\ClipDL\Licenses` |
| Extracted native libraries | Normal build output | Normally `%TEMP%\.net`, managed by .NET |
| Downloaded media | Folder selected in Settings | Folder selected in Settings |

The packaged app prepares missing or empty tools on launch and reuses existing
copies, including a manually updated YT-DLP. It does not automatically import
development Settings/History or replace existing nonempty tools with those from
a later app package.

Deleting the packaged EXE does not delete saved data, tools, or the runtime
cache. After closing ClipDL, deleting `%LOCALAPPDATA%\ClipDL` removes its local
tools, Settings, and History. Downloaded media is separate; removing History
entries does not delete it.

## Validation

There is currently no permanent automated test suite. Formal performance
benchmarks and clean-machine verification without an installed .NET runtime
have not been completed.

## Project Structure

- `ClipDL/` — Application project; `Models/`, `Services/`, `ViewModels/`, `Views/`, `Themes/`, and `Assets/`.
- `ClipDL/ThirdParty/` — Embedded license texts and their provenance.
- `ClipDL/Tools/` — Developer-supplied tools and their setup instructions.
- `docs/` — Current project specification and dependency license audit.
- `Packaging/` — Single-EXE publishing script and documentation.
- `.agents/skills/` — Focused project guidance for coding agents.
- `.github/` — GitHub Actions CI Workflow and Dependabot Update configuration.
- `ClipDL.slnx` — Solution for building from the repository root.

## Licensing and Release Readiness

ClipDL's own source code is licensed under the
[GNU General Public License v3.0](LICENSE) (`GPL-3.0-only`).

The dependencies and media tools retain their respective licenses. Before
redistributing a packaged EXE, complete the license texts, copyright and
third-party notices, and corresponding-source arrangements required by the
exact bundled builds. Source publication alone does not complete binary
redistribution requirements.
