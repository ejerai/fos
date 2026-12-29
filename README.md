![build](https://github.com/ejerai/fos/actions/workflows/build.yml/badge.svg)
# FOS — A Radial Action Menu for Everyday Files on Windows
<img width="1897" height="911" alt="gdgoc-stack-semifinalist" src="https://github.com/user-attachments/assets/1d456c30-602e-4ab3-828d-ca93327f7991" />
Hold **Alt** and click a file in Windows File Explorer. A radial menu opens at the cursor with only the
actions that fit the selected files. Results are saved **beside** the original and never overwrite it.

FOS works 100% offline: no accounts, no telemetry, no AI inside the product.

## What it can do

| Selected files | Actions |
|---|---|
| Images (JPG, PNG, WebP) | Compress (by percent or to a size limit) · convert between JPG/PNG/WebP · images to one PDF · clean metadata (GPS, camera info) · watermark |
| PDF | Compress · to Word · merge several PDFs · split into pages · extract chosen pages |
| Word, PowerPoint | Compress (the images inside) · Word to PDF |
| Anything | Copy path · open folder |
| Excel (.xlsx) | Compress · To CSV |
| CSV | Compress (zip) · To PDF |
| Video | To MKV / To MP4 (needs FFmpeg for container changes) |

The menu shows up to six actions. Double-click the tray icon to open Settings: savings target or size limit
(for example 200 KB, 500 KB, 1 MB), watermark text, and start with Windows.

## Download

Get the latest `FOS-x.y.z-win-x64.zip` from the **Releases** page, unzip it and run `FOS.App.exe`.
No installation and no .NET needed.

Windows may show "Windows protected your PC" because the app is not code-signed. Choose
**More info → Run anyway**. You can verify the download with the `.sha256` file.

## Privacy

Everything runs on your PC. The only log is `%TEMP%\fos.log`, which records action names, item counts and
timings, never file names, paths or contents.

## Built with AI assistance

Most of the code was written with **Claude** (Anthropic) as a coding assistant, then built, run and tested
by me. FOS itself contains no AI and makes no network calls.

## License

MIT, see `LICENSE`. Third-party components: see `THIRD-PARTY-NOTICES.md`.

## .NET
Requirements: Windows 10 (1903+) or 11 and the .NET 10 SDK.
To make a release package: `powershell -ExecutionPolicy Bypass -File scripts\publish.ps1 -Version 1.0.0`
