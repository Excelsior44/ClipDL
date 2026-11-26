# Single-EXE prototype

From the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Packaging/Publish-SingleExe.ps1
```

The developer needs the .NET 10 SDK and the three tool executables in ClipDL/Tools/.
No Visual Studio, C++ Build Tools, Native AOT, or installer is used.

Output: **bin/SingleExe/ClipDL.exe**. Only that executable needs to be moved to
test this package. The publishing profile is scoped to this script; normal
`dotnet run --project ClipDL/ClipDL.csproj` uses development paths and data beside
the executable in `ClipDL/bin/Debug/net10.0/`.

## Runtime locations

- .NET and native UI libraries: the standard .NET bundle extraction location,
  normally **%TEMP%\.net** on Windows. An existing DOTNET_BUNDLE_EXTRACT_BASE_DIR
  environment setting takes precedence.
- Media tools: **%LOCALAPPDATA%\ClipDL\Components**. They are embedded in the EXE,
  extracted atomically on first launch, and reused on subsequent launches.
  Missing or empty tools are restored from the bundle. Existing tools are
  preserved, including a manually updated YT-DLP. Tools are not downloaded
  automatically. A different app release currently does not replace existing
  nonempty tools automatically; FFMPEG/FFPROBE version management remains deferred.
- Settings and History: **%LOCALAPPDATA%\ClipDL\Data**. Existing data beside a
  development executable is left untouched and is not automatically imported.
- Media downloads: the folder selected in Settings, normally Windows Downloads.

Deleting the downloaded EXE leaves the Local AppData directory and any .NET
extraction cache behind. After closing all ClipDL instances, the user can delete
**%LOCALAPPDATA%\ClipDL** to remove its saved data and helpers. Deleting History
does not delete downloaded media.

The startup preparation lock serializes extraction across simultaneous launches.
No changes to the Windows registry, machine-wide runtime installation, or
administrator privileges are required to run the packaged app.

## Distribution status

This is a packaging prototype, not a cleared public release. Complete the
licenses, third-party notices, and corresponding-source arrangements for the
exact bundled binaries before redistribution. Do not include developers'
settings, History, test output, or build intermediates in a public download.

Collected license texts are embedded as initial copies, prepared in
`%LOCALAPPDATA%\ClipDL\Licenses`, and accessible through Open Licenses Folder in Help → About. YT-DLP
updates refresh its documents in that same directory. The
collection is not yet complete; see [LICENSE_AUDIT.md](../docs/LICENSE_AUDIT.md) and
[ThirdParty/README.md](../ClipDL/ThirdParty/README.md) for provenance and outstanding
source/notice requirements. Republishing includes these resources without
adding files beside ClipDL.exe.
