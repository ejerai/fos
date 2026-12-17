# builds a self-contained FOS
param([string]$Version = "1.0.0")

$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root "publish\FOS-$Version"
$zip = Join-Path $root "publish\FOS-$Version-win-x64.zip"

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
if (Test-Path $zip) { Remove-Item $zip -Force }

dotnet publish "$root\FOS.App\FOS.App.csproj" -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true -p:Version=$Version -o $out
if ($LASTEXITCODE -ne 0) { throw "publish failed" }

Copy-Item "$root\LICENSE", "$root\THIRD-PARTY-NOTICES.md" $out
Compress-Archive -Path "$out\*" -DestinationPath $zip
(Get-FileHash $zip -Algorithm SHA256).Hash | Out-File "$zip.sha256" -Encoding ascii

Write-Host "Done: $zip"