# builds two packages: a full one that runs anywhere and a lite one that needs the .NET 10 Desktop Runtime
param([string]$Version = "1.0.0")

$root = Split-Path -Parent $PSScriptRoot
$publish = Join-Path $root "publish"
New-Item -ItemType Directory -Force $publish | Out-Null

function Build($name, $selfContained) {
    $out = Join-Path $publish $name
    $zip = Join-Path $publish "$name.zip"

    if (Test-Path $out) { Remove-Item $out -Recurse -Force }
    if (Test-Path $zip) { Remove-Item $zip -Force }

    $options = @(
        "publish", "$root\FOS.App\FOS.App.csproj", "-c", "Release", "-r", "win-x64",
        "--self-contained", $selfContained, "-p:PublishSingleFile=true", "-p:Version=$Version", "-o", $out
    )

    if ($selfContained -eq "true") {
        $options += @("-p:IncludeNativeLibrariesForSelfExtract=true", "-p:EnableCompressionInSingleFile=true")
    }

    dotnet @options
    if ($LASTEXITCODE -ne 0) { throw "publish failed ($name)" }

    Copy-Item "$root\LICENSE", "$root\THIRD-PARTY-NOTICES.md" $out
    Compress-Archive -Path "$out\*" -DestinationPath $zip
    (Get-FileHash $zip -Algorithm SHA256).Hash | Out-File "$zip.sha256" -Encoding ascii

    $mb = [math]::Round((Get-Item $zip).Length / 1MB, 1)
    Write-Host "Done: $zip ($mb MB)"
}

Build "FOS-$Version-win-x64" "true"
Build "FOS-$Version-win-x64-lite" "false"
