# Third-party license materials

Collected 2026-11-02. Original license texts are retained verbatim, including
upstream spelling/capitalization. Text files in this directory and ClipDL's root
LICENSE are embedded as initial copies. On launch, missing files are prepared in
`%LOCALAPPDATA%\ClipDL\Licenses` (also for development runs). Help → About provides
an Open Licenses Folder button to read the files in an external viewer. Local
edits are retained on restart. All notices stay in this one directory; no extra
files are needed beside the downloaded EXE.

The YT-DLP updater fetches LICENSE and THIRD_PARTY_LICENSES.txt from a specific
official stable tag before invoking the updater for that same version. After
verification it replaces only YT-DLP's documents in the central folder and writes
YT-DLP-VERSION.txt. If cancellation races with replacement, it attempts to
reconcile the notices with the installed target version. Disk or abrupt-process
failures can still interrupt this; failures do not establish license compliance.
Tools updated manually outside ClipDL do not automatically refresh their notices.

This is a partial notice collection, not a completed redistribution clearance.
See [the audit](../../docs/LICENSE_AUDIT.md) for remaining requirements.

## Provenance

| Files | Source |
| --- | --- |
| Avalonia-LICENSE.txt | [Avalonia 12.2.1](https://github.com/AvaloniaUI/Avalonia/blob/12.2.1/licence.md) |
| CommunityToolkit-LICENSE.txt | [CommunityToolkit 8.4.2](https://github.com/CommunityToolkit/dotnet/blob/v8.4.2/License.md) |
| MicroCom-LICENSE.txt | [MicroCom.Runtime 0.11.7 package repository commit](https://github.com/kekekeks/MicroCom/tree/cd2fa3c89525fbe7b46bd13f9ec8c77bd829e815) |
| SkiaSharp-LICENSE.txt | SkiaSharp 3.119.4 NuGet package |
| HarfBuzzSharp-LICENSE.txt | HarfBuzzSharp 8.3.1.3 NuGet package |
| SkiaSharp-HarfBuzzSharp-THIRD-PARTY-NOTICES.txt | Identical THIRD-PARTY-NOTICES.txt files from SkiaSharp.NativeAssets.Win32 3.119.4 and HarfBuzzSharp.NativeAssets.Win32 8.3.1.3 NuGet packages; retained once, verbatim |
| ANGLE-LICENSE.txt | Avalonia.Angle.Windows.Natives 2.1.27548.20260419 NuGet package |
| DotNet-LICENSE.txt, DotNet-THIRD-PARTY-NOTICES.txt | Microsoft.NETCore.App.Runtime.win-x64 10.0.11 NuGet package |
| Skia-LICENSE.txt | [Skia revision referenced by SkiaSharp 3.119.4](https://github.com/mono/skia/blob/7dbfc07dd33181f84e0958afb7ee805c6c769f0b/LICENSE) |
| Inter-LICENSE.txt | [Inter v4.1](https://github.com/rsms/inter/blob/v4.1/LICENSE.txt) |
| YT-DLP-LICENSE.txt, YT-DLP-THIRD-PARTY-LICENSES.txt | [YT-DLP 2026.12.12](https://github.com/yt-dlp/yt-dlp/tree/2026.12.12) |
| FFMPEG-LICENSE.txt | [Gyan 9.0.1 essentials ZIP](https://github.com/GyanD/codexffmpeg/releases/download/9.0.1/ffmpeg-9.0.1-essentials_build.zip); both executable hashes match Tools/ |

