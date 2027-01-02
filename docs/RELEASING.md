# Releasing FOS

1. Set `<Version>` in `FOS.App/FOS.App.csproj`.
2. Run the checks:
   `powershell -ExecutionPolicy Bypass -File scripts\check.ps1 -Build`
   Expect 0 FAIL and all tests passing.
3. Commit and push to `main`. Wait for the **build** workflow to turn green.
4. Tag and push the tag:
   `git tag v1.2.0` then `git push origin v1.2.0`
5. The **release** workflow tests, builds both packages and attaches them to a GitHub Release with checksums.
6. Download the `.zip` from the release and try it once on a clean folder: Alt + click, compress an image,
   open Settings.

## Packages

| File | Size (about) | Needs |
|---|---|---|
| `FOS-x.y.z-win-x64.zip` | 70 to 90 MB | nothing, .NET is included |
| `FOS-x.y.z-win-x64-lite.zip` | 10 to 15 MB | .NET 10 Desktop Runtime (Windows offers to download it) |

Check the real sizes in the publish output, they vary with the SkiaSharp version.

## Unsigned app

Windows SmartScreen may warn about an unsigned app: More info, then Run anyway. Free options later:
signing through the SignPath Foundation (open source program) or publishing in the Microsoft Store.

## Runtime support

.NET 10 is an LTS release (supported until November 2028). Plan the move to the next LTS in 2028.
