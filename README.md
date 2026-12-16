Compress to a size limit in KB (200 KB, 500 KB, 1 MB or custom) · Word to PDF · Clean Metadata
(removes GPS and camera info from JPG/PNG without re-encoding) · Watermark for copies of identity
documents · English interface · custom tray icon and animated logo · single-instance guard ·
49 unit tests.

## How to use

1. Select one or more files in File Explorer.
2. Hold **Alt** and click the selection.
3. Pick an action from the ring. The new file appears beside the original.

Double-click the tray icon to open Settings (savings target or size limit, watermark text).

## Build and run

Requirements: Windows 10/11 and the .NET 10 SDK.

```
dotnet build
dotnet test
dotnet run --project FOS.App
```

Word to PDF and PDF to Word need Microsoft Word installed (Word to PDF can fall back to LibreOffice).

## Privacy

All processing is local. The only log is `%TEMP%\fos.log`, which records action names, item counts and
timings in milliseconds. It never stores file names, paths or contents.

## Known limitations

- PDF compression only re-encodes JPEG images (RGB or gray). PDFs without them are left untouched and FOS says so.
- PDF to Word keeps text for text-based PDFs; scanned PDFs become page images and may need manual cleanup.
- Some portal limits cannot be met when a document is mostly text; FOS then reports "limit not reached".
- Tested on: Windows 11 **[ISI: add Windows 10 only if you really tested it]**.
- Security software may ask about the low-level mouse hook. It only detects Alt + click, never logs keys, and uses no network.

## License

MIT, see `LICENSE`. Third-party components: see `THIRD-PARTY-NOTICES.md`.