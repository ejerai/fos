# Third-Party Notices

FOS uses the following components under their own licenses.

| Component | Used for | License |
|---|---|---|
| .NET 10, WPF, Windows Forms (Microsoft) | Runtime and UI | MIT |
| SkiaSharp (Mono / Microsoft) | Image decode, resize and encode | MIT (bundles Skia and native codecs under permissive licenses) |
| PDFsharp 6.2.4 (empira) | Re-encoding images inside PDFs, merging and splitting | MIT, pinned to exactly 6.2.4 |
| System.Security.Cryptography.Pkcs 10.0.13 (Microsoft) | Transitive dependency of PDFsharp, pinned to a patched version | MIT |
| Inter typeface (The Inter Project Authors) | User interface font, embedded in the app | SIL Open Font License 1.1, see `FOS.App/Assets/Fonts/Inter-LICENSE.txt` |

## Not bundled, used only if installed on the PC

| Program | Used for | Note |
|---|---|---|
| Microsoft Word | Word to PDF and PDF to Word | Called through COM; not distributed with FOS |
| LibreOffice | Word to PDF fallback when Word is missing | Started as a separate process; not distributed with FOS |
| FFmpeg | Video container conversion (MP4 to MKV and back) and a more exact video compression | Started as a separate process; not distributed with FOS. License depends on the build the user installs (LGPL or GPL) |

## License note on PDFsharp

PDFsharp 6.2.4 is MIT. Versions from 6.5.0 onward are licensed AGPL-3.0, so FOS pins
`[6.2.4]` in `FOS.Core.csproj` and must not upgrade without a license review.
