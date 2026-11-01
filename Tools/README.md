# ClipDL tools

Development builds expect `yt-dlp.exe`, `ffmpeg.exe`, and `ffprobe.exe` in this folder.

These binaries are not committed to the source repository. Developers should:

1. Obtain the Windows x64 `yt-dlp.exe` from the
   [official YT-DLP releases](https://github.com/yt-dlp/yt-dlp/releases).
2. Follow the Windows build links on the
   [official FFMPEG download page](https://ffmpeg.org/download.html) and obtain
   `ffmpeg.exe` and `ffprobe.exe` from the same build.
3. Extract and copy those three executables directly into this folder. Do not
   leave them inside another nested bin/ or Tools/ directory.

```text
Tools/
├── README.md
├── yt-dlp.exe
├── ffmpeg.exe
└── ffprobe.exe
```

The .NET build copies them into the development output folder. The UI can
start without them, but media analysis requires YT-DLP and downloading also
requires FFMPEG. The packaging script requires all three.

The single-EXE packaging script embeds these tools and prepares them under
%LOCALAPPDATA%\ClipDL\Components on first launch. Development paths remain relative
to the executable. Settings can check tool health and perform an explicit,
user-initiated stable YT-DLP update. Tools are not downloaded automatically.

Deno is detected if available on PATH but is not bundled or installed by ClipDL.
Some YouTube formats may be unavailable without a supported JavaScript runtime.

Keep the licenses and provenance for any chosen tool builds. Before distributing
an EXE that embeds them, complete the applicable notices and corresponding-source
requirements; excluding tool binaries from Git does not remove those obligations.
