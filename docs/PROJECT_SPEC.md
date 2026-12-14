# ClipDL — Current Project Specification

## Purpose and status

ClipDL is a Windows desktop application for downloading single public media
links for personal use. It provides a graphical interface to YT-DLP, with
FFMPEG/FFPROBE for media processing and inspection.

The application is functional. A self-contained single-EXE packaging prototype
exists; public binary release preparation and clean-machine validation remain
incomplete. The current development version is 1.1.

## Technology and interface

- C# / .NET 10, Avalonia 12, and CommunityToolkit.Mvvm.
- Windows 11 x64 is the primary target.
- MVVM with services for media operations, persistence, and tool maintenance.
- Fixed 1100 × 720 window, centered on startup, with minimize and close controls;
  no resizing, maximize, or fullscreen mode.
- Dark interface with rounded surfaces, blue accents, shared styles, and vector
  navigation icons. There is no user-selectable theme setting.
- Sidebar destinations: Download, History, Settings, and Help.

## Download

1. Enter or paste an HTTP/HTTPS media URL and select Analyze.
2. Preview the thumbnail, title, creator, platform, and available metadata.
3. Choose Video and a quality, or Audio and an output format.
4. Download to the destination configured in Settings.

Inspection is asynchronous and cancellable. Missing thumbnails or optional
metadata have fallbacks. The preview container label describes analyzed media,
not a guaranteed final output extension.

YT-DLP provides the shared extraction and download workflow. YouTube,
X / Twitter, Instagram, and TikTok are compatibility targets; other supported
single-media links are handled on a best-effort basis. Availability depends on
the website and YT-DLP version. End-to-end TikTok validation is not confirmed.

### Output and progress

- One active download at a time.
- Video selection prefers MP4-compatible options, with MKV fallback for other
  stream combinations. Video is not lossily transcoded merely to force MP4.
- Audio choices: MP3 (high-quality VBR), M4A, and best-available source audio.
- YT-DLP invokes FFMPEG for merging, remuxing, or audio processing when needed.
- The Downloads card shows state, percentage, progress bar, transfer details,
  and Cancel; completed downloads provide Open Folder.
- Transfer details retain the structure `Downloaded / Total • Speed`, using
  placeholders when information is unavailable. Separate stream transfers can
  have different totals; telemetry resets when the transfer changes.
- Completion uses the final path reported by YT-DLP, checks it is inside the
  selected destination, and verifies the output file exists.

### Cancellation and temporary files

- Temporary media is directed to `.clipdl-temporary` inside the destination.
- Cancel requests termination of the download process tree and cleanup of
  files tracked as belonging to that operation, preserving pre-existing files.
- After the cancellation pipeline returns, the active card is cleared and
  transfer state resets to the normal Downloads empty state.
- Cancelled downloads are not added to History.
- Closing the application requests cancellation and awaits the active download
  task, including its cancellation cleanup, before closing.
- Cleanup is best effort; ordinary failures or abrupt termination can leave
  temporary files. A temporary directory created by the operation is removed
  when empty.

## History

- Successful downloads persist newest first, recording the actual output path,
  filename, completion time, media type, and selected quality/audio option.
- Open File, Open Folder, Remove, and Clear History actions are available.
- Removing History records does not delete media files.
- Missing output files are handled without automatically removing their records.
- Settings and History use JSON persistence with atomic writes and fallback
  handling for missing or invalid saved data.

## Settings and tool maintenance

- Configurable download directory; the default is the Windows Downloads folder.
- Destination existence and write access are checked before downloading.
- Optional Open folder after download setting.
- On-demand YT-DLP, FFMPEG, and FFPROBE version/health checks with Ready,
  Missing, and Unavailable states.
- Explicit latest-stable YT-DLP update checks and user-initiated updates through
  its executable updater. Refresh clears the previous update-check result.
- Shared coordination prevents inspection/downloads and YT-DLP replacement
  from running concurrently.
- Informational Deno JavaScript Runtime detection; ClipDL does not install or
  bundle it. Its absence can limit available YouTube formats.
- Open Folder opens `%LOCALAPPDATA%\ClipDL` when that directory exists.
- No automatic updates or FFMPEG/FFPROBE updater.

## Help

Offline Documentation & FAQ, Patch Notes, and About pages are accessible from
the Help overview. Patch notes are grouped by version, with a date and Features
and Bugfixes sections. About displays the application version and storage
information. There is no feedback or support-request workflow.

## Distribution and storage

`Packaging/Publish-SingleExe.ps1` produces `bin/SingleExe/ClipDL.exe` for Windows
x64. The package includes .NET, Avalonia components, and the three media tools;
users do not separately install the runtime or obtain those tools.

| Files | Development build | Single-EXE package |
| --- | --- | --- |
| Media tools | `Tools/` beside the built executable | `%LOCALAPPDATA%\ClipDL\Components` |
| Settings and History | Beside the built executable | `%LOCALAPPDATA%\ClipDL\Data` |
| Native UI libraries | Normal build output | Standard .NET extraction cache, normally `%TEMP%\.net` |
| Downloaded media | Configured destination | Configured destination |

Packaged tools are extracted when missing or empty and reused afterward.
Existing nonempty tools, including user-updated YT-DLP, are preserved across
launches and package changes. Development data is not automatically migrated.
Deleting the EXE does not remove Local AppData files or the runtime cache.

Developers supply `yt-dlp.exe`, `ffmpeg.exe`, and `ffprobe.exe` in the project's
`ClipDL/Tools/` folder; those binaries and generated output are excluded from source
control. Building requires the .NET 10 SDK, without Visual Studio/C++ Build
Tools. See [README.md](../README.md), [Tools/README.md](../ClipDL/Tools/README.md), and
[Packaging/README.md](../Packaging/README.md) for setup and publishing commands.

## Current limitations

- Single public-media downloads only; no playlists, queues, scheduling, or authentication.
- No DRM circumvention.
