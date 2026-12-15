# Dependency license audit

Reviewed 2026-11-02 against the application project (now `ClipDL/ClipDL.csproj`),
the existing Release/win-x64 restore graph, cached NuGet metadata, and the
executables in `ClipDL/Tools/`.
This is an engineering inventory, not legal clearance or a complete notice bundle.
No tool binaries were updated or single EXE republished during this work.

## Findings

Native notices update, 2026-12-15: the identical THIRD-PARTY-NOTICES.txt files
from SkiaSharp.NativeAssets.Win32 3.119.4 and HarfBuzzSharp.NativeAssets.Win32
8.3.1.3 are retained verbatim as one shared notice in `ClipDL/ThirdParty/`.
The existing resource wildcard embeds it, and startup prepares the missing file
in the central Licenses folder. This closes that notice omission; it does not
resolve the remaining source-distribution or native-component review work.

Avalonia update, 2026-12-15: Avalonia packages, including Fonts.Inter, now resolve
to 12.2.1, and MicroCom.Runtime resolves to 0.11.7. Avalonia and MicroCom license
texts match the retained notices when compared with their versioned upstream
sources. SkiaSharp, HarfBuzzSharp, and ANGLE versions remain unchanged.

Bundled YT-DLP update, 2026-12-15: the source tool is now 2026.12.12.
Its executable SHA-256 matches the official release asset digest:
`4ECF269CF8D492DF9A1E5C8B52658A2B531BB18CB7739045229707FA3D8C76B6`.
Both YT-DLP notice files were refreshed from that exact tag. The original
inventory and fingerprints below describe the earlier audit; corresponding-source
and distribution gaps remain unresolved.

| Component | Observed version | License / distribution finding |
| --- | --- | --- |
| ClipDL source | 1.0.0 | GPL-3.0-only, as declared in the root README and LICENSE. |
| YT-DLP Windows executable | 2026.08.19 | Core source is Unlicense, but upstream identifies the PyInstaller executable as GPLv3-or-later because of bundled components. Preserve its third-party licenses and arrange corresponding-source access. |
| FFMPEG and FFPROBE | 9.0.1-essentials_build-www.gyan.dev | Both executables report GPLv3-or-later. Build flags include `--enable-gpl`, `--enable-version3`, and static libraries, including x264/x265. Do not describe these builds as merely LGPL. |
| Avalonia packages | 12.1.2 | MIT in package metadata; retain copyright and license notices. |
| CommunityToolkit.Mvvm | 8.4.2 | MIT in package metadata. |
| MicroCom.Runtime | 0.11.6 | MIT in package metadata. |
| SkiaSharp and Windows native assets | 3.119.4 | MIT package metadata does not replace the license/notice inventory of embedded native Skia and its dependencies. |
| HarfBuzzSharp and Windows native assets | 8.3.1.3 | MIT package metadata; also preserve applicable native HarfBuzz/dependency notices. |
| Avalonia ANGLE Windows native assets | 2.1.27548.20260419 | Package LICENSE contains BSD-style three-clause terms; native third-party notices must also be inventoried. |
| Inter font, via Avalonia.Fonts.Inter | package 12.1.2 | Wrapper metadata says MIT; the font itself is SIL Open Font License 1.1. Preserve the font's copyright/license separately. |
| .NET Windows runtime | cached pack 10.0.11 | MIT plus the runtime pack's THIRD-PARTY-NOTICES.TXT. Reconfirm the runtime selected for each release. |
| AvaloniaUI.DiagnosticsSupport | 2.2.3 | No license declaration found in cached nuspec. Release restore resolves empty runtime assets because the project excludes it outside Debug; do not assume it is MIT or redistribute Debug builds without reviewing its terms. |

The restore graph also contains build-only and non-Windows assets. Presence in
that graph is not proof that an asset ships in the Windows EXE. Final release
assets must be inventoried again after publishing.

## Current distribution gaps

The tool archive still contains only the three executables. Collected license
texts in `ClipDL/ThirdParty/` and ClipDL's LICENSE are embedded as initial copies,
prepared in `%LOCALAPPDATA%\ClipDL\Licenses`, and accessible through Open Licenses Folder in Help → About.
The YT-DLP updater retrieves the target release's notices before replacement and
saves them in that central folder after verifying the installed version. This collection is
incomplete and does not yet establish corresponding-source compliance.
The root GPL license covers ClipDL's own licensing declaration; it is not a
replacement for the dependencies' original copyright notices and licenses.

Before distributing a packaged EXE:

1. Collect version-matched copyright notices and full license texts for managed
   packages, native libraries, the Inter font, .NET, and all bundled tool components.
2. For YT-DLP, retain the release's THIRD_PARTY_LICENSES.txt and identify exact
   bundled dependency versions and the corresponding source/build materials.
3. FFMPEG/FFPROBE were matched by SHA-256 to Gyan's original 9.0.1 essentials ZIP.
   Its LICENSE and README were recovered; the README identifies source revision
   `bf1b838f2a`. Exact dependency sources and complete build materials remain
   unresolved. The archive was inspected temporarily and removed afterward.
4. Provide GPL corresponding source through a valid distribution method. For
   downloads, GPLv3 section 6(d) permits equivalent source access through a network
   server, including another server with clear directions and required availability.
   A generic upstream homepage is not a complete source-access arrangement.
5. Make required notices/license texts available with the single-EXE distribution,
   for example embedded and accessible through Help. This need not mean extra
   files beside the downloaded EXE; source archives can be separate downloads.
6. Verify the final package contents and source links. Recheck whenever bundled
   tools, NuGet packages, native libraries, or runtime versions change.

No obvious top-level license conflict was identified with ClipDL's GPLv3 choice.
That does not establish compliance of every statically bundled component, codec
patent clearance, or permission to download any particular media.

## Tool fingerprints

SHA-256 of the files inspected (local fingerprints, not an upstream signature check):

```text
yt-dlp.exe  66674953FE251B89F4D08C5F0E35E0728679BD67AB3D7D05C0562AF101DD3E7A
ffmpeg.exe  72A489ECCD008C2EC2C0A5856C5C75BC3D8BBFA90166C4566865C246445E6AA3
ffprobe.exe 19202B23C0043F15AD1B7BCE2344F406FD52BD6EFD8F995CE02E7392A1CEC52F
```

## References

- [YT-DLP versioned licensing explanation](https://github.com/yt-dlp/yt-dlp/blob/2026.08.19/README.md#licensing)
- [YT-DLP versioned third-party licenses](https://github.com/yt-dlp/yt-dlp/blob/2026.08.19/THIRD_PARTY_LICENSES.txt)
- [FFMPEG legal information](https://ffmpeg.org/legal.html) (its LGPL linking checklist is not a tailored checklist for these GPL executables)
- [Gyan Windows build provider](https://www.gyan.dev/ffmpeg/builds/)
- [Avalonia license](https://github.com/AvaloniaUI/Avalonia/blob/12.1.2/licence.md)
- [Inter font license](https://github.com/rsms/inter/blob/master/LICENSE.txt)
- [.NET runtime license](https://github.com/dotnet/runtime/blob/v10.0.11/LICENSE.TXT)
- [GPLv3 terms, including section 6](https://www.gnu.org/licenses/gpl-3.0.html)
