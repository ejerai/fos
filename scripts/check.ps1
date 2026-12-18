# checks the FOS project: structure, duplicates, project files, wiring, git, and optionally build + tests
param([switch]$Build)

$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$script:fail = 0
$script:warn = 0

function Ok($m)   { Write-Host "  OK    $m" -ForegroundColor Green }
function Warn($m) { $script:warn++; Write-Host "  WARN  $m" -ForegroundColor Yellow }
function Fail($m) { $script:fail++; Write-Host "  FAIL  $m" -ForegroundColor Red }
function Head($m) { Write-Host ""; Write-Host "== $m" -ForegroundColor Cyan }

function Rel($path) { $path.Substring($root.Length + 1) }

# source files without build output
$files = Get-ChildItem -Path $root -Recurse -File -Include *.cs,*.xaml,*.csproj |
    Where-Object { $_.FullName -notmatch '[\\/](bin|obj|\.git|publish|node_modules)[\\/]' }
$cs = @($files | Where-Object { $_.Extension -eq ".cs" })

# ---------------------------------------------------------------- structure
Head "Structure"
foreach ($proj in "FOS.Core", "FOS.App", "FOS.Tests") {
    if (-not (Test-Path "$root/$proj")) { Fail "$proj folder is missing"; continue }
    Write-Host "  $proj" -ForegroundColor White
    $inProject = @($files | Where-Object { (Rel $_.FullName).StartsWith($proj) })
    $inProject | Group-Object { Split-Path (Rel $_.FullName) -Parent } | Sort-Object Name | ForEach-Object {
        Write-Host ("    {0,-38} {1} files" -f $_.Name, $_.Count)
    }
}

# ------------------------------------------------------ duplicate files/types
Head "Duplicate files and classes"
$dupFiles = @($files | Where-Object { $_.Extension -ne ".csproj" } | Group-Object Name | Where-Object { $_.Count -gt 1 })
if ($dupFiles.Count -gt 0) {
    foreach ($g in $dupFiles) {
        Fail ("{0} exists {1} times: {2}" -f $g.Name, $g.Count, (($g.Group | ForEach-Object { Rel $_.FullName }) -join "  |  "))
    }
} else { Ok "no file name appears twice" }

$types = @()
foreach ($f in $cs) {
    foreach ($line in (Get-Content $f.FullName)) {
        if ($line -match '^(public |internal )?((sealed|static|abstract|partial|readonly) )*(class|record|enum|struct|interface) (\w+)') {
            $types += [pscustomobject]@{ Name = $Matches[5]; File = (Rel $f.FullName) }
        }
    }
}
$dupTypes = @($types | Group-Object Name | Where-Object { $_.Count -gt 1 })
if ($dupTypes.Count -gt 0) {
    foreach ($g in $dupTypes) {
        Fail ("type '{0}' is declared in {1} files: {2}" -f $g.Name, $g.Count, (($g.Group | ForEach-Object { $_.File }) -join "  |  "))
    }
} else { Ok ("no type is declared twice ({0} types checked)" -f $types.Count) }

# ------------------------------------------------------------ project files
Head "Project files"
$coreProj = "$root/FOS.Core/FOS.Core.csproj"
$appProj = "$root/FOS.App/FOS.App.csproj"

if (Test-Path $coreProj) {
    $core = Get-Content $coreProj -Raw
    if ($core -match 'fos\.ico|ApplicationIcon') { Fail "FOS.Core.csproj mentions the icon (it belongs in FOS.App.csproj)" } else { Ok "the icon is not in FOS.Core.csproj" }
    if ($core -match 'Include="PDFsharp"\s+Version="\[6\.2\.4\]"') { Ok "PDFsharp is pinned to [6.2.4]" } else { Fail "PDFsharp is not pinned to exactly [6.2.4] (6.5.0 and later are AGPL)" }
    if ($core -match 'Cryptography\.Pkcs"\s+Version="10\.') { Ok "System.Security.Cryptography.Pkcs is pinned to a patched 10.x" } else { Warn "Pkcs is not pinned to 10.0.13 or later (security warning NU1902/NU1903)" }
    if ($core -match 'InternalsVisibleTo Include="FOS\.Tests"') { Ok "tests can see internal classes" } else { Fail "FOS.Core.csproj lacks InternalsVisibleTo for FOS.Tests" }
} else { Fail "FOS.Core.csproj not found" }

if (Test-Path $appProj) {
    $app = Get-Content $appProj -Raw
    if ($app -match 'net10\.0-windows10\.0\.19041\.0') { Ok "FOS.App targets net10.0-windows10.0.19041.0" } else { Warn "FOS.App TargetFramework is not net10.0-windows10.0.19041.0 (video compression needs it)" }
    if ($app -match 'ApplicationIcon') { Ok "FOS.App.csproj sets the application icon" } else { Fail "FOS.App.csproj has no ApplicationIcon" }
    if ($app -match 'Resource Include="Assets\\fos\.ico"') { Ok "fos.ico is embedded as a Resource" } else { Fail "FOS.App.csproj has no Resource for Assets\fos.ico" }
    if ($app -match 'Assets\\Fonts') { Ok "fonts are embedded as Resource" } else { Warn "FOS.App.csproj does not embed Assets\Fonts" }
} else { Fail "FOS.App.csproj not found" }

foreach ($a in "FOS.App/Assets/fos.ico", "FOS.App/Assets/Fonts/Inter-Regular.ttf", "FOS.App/Assets/Fonts/Inter-Bold.ttf") {
    if (Test-Path "$root/$a") { Ok $a } else { Fail "missing file: $a" }
}
if (-not (Test-Path "$root/FOS.App/Assets/Fonts/Inter-LICENSE.txt")) { Warn "Inter-LICENSE.txt is missing next to the fonts (the OFL license must travel with them)" }
foreach ($d in "LICENSE", "THIRD-PARTY-NOTICES.md", "README.md") {
    if (Test-Path "$root/$d") { Ok $d } else { Warn "missing $d" }
}

$dupPackages = 0
foreach ($p in @($files | Where-Object { $_.Extension -eq ".csproj" })) {
    $xml = Get-Content $p.FullName -Raw
    $names = @([regex]::Matches($xml, '<PackageReference\s+Include="([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
    foreach ($d in @($names | Group-Object | Where-Object { $_.Count -gt 1 })) {
        Fail ("{0} lists package '{1}' {2} times (remove the extra line)" -f $p.Name, $d.Name, $d.Count)
        $dupPackages++
    }
}
if ($dupPackages -eq 0) { Ok "no package is listed twice in a .csproj" }

# --------------------------------------------------------- misplaced files
Head "Files in the wrong place"
$expectedRoot = "App.xaml", "App.xaml.cs", "AssemblyInfo.cs", "CopyPathAction.cs", "FOS.App.csproj"
$strayApp = @(Get-ChildItem "$root/FOS.App" -File | Where-Object { $_.Name -notin $expectedRoot })
$strayCore = @(Get-ChildItem "$root/FOS.Core" -File -Filter *.cs -ErrorAction SilentlyContinue)
foreach ($f in $strayApp) { Warn ("FOS.App/{0} sits in the project root (expected in Ui, Shell or Media)" -f $f.Name) }
foreach ($f in $strayCore) { Warn ("FOS.Core/{0} sits in the project root (expected in a subfolder)" -f $f.Name) }
if ($strayApp.Count -eq 0 -and $strayCore.Count -eq 0) { Ok "every source file is in a folder" }

# ------------------------------------------------------------------- wiring
Head "Actions registered in App.xaml.cs"
if (Test-Path "$root/FOS.App/App.xaml.cs") {
    $appCs = Get-Content "$root/FOS.App/App.xaml.cs" -Raw
    $actionFiles = @($cs | Where-Object { $_.Name -like "*Action.cs" -and $_.Name -ne "IFileAction.cs" })
    foreach ($f in $actionFiles) {
        if ($appCs -match ("new " + $f.BaseName + "\(")) { Ok $f.BaseName } else { Warn ("{0} exists but is not registered in App.xaml.cs" -f $f.BaseName) }
    }
} else { Fail "FOS.App/App.xaml.cs not found" }

# ------------------------------------------------- WPF + WinForms mistakes
Head "Common WPF + WinForms mistakes (FOS.App)"
$found = 0
foreach ($f in @($cs | Where-Object { (Rel $_.FullName).StartsWith("FOS.App") })) {
    $text = Get-Content $f.FullName -Raw
    $name = Rel $f.FullName
    if (($text -match '(?<![\w.])(Path|File|Directory|FileInfo)\.\w+|new FileInfo') -and ($text -notmatch 'using System\.IO;')) {
        Warn "$name uses Path/File without 'using System.IO;'"; $found++
    }
    if ($text -match ':\s*UserControl\b') { Warn "$name : 'UserControl' is ambiguous, write System.Windows.Controls.UserControl"; $found++ }
    if ($text -match '(?<![\w.])Image\s+_\w+|new Image\b') { Warn "$name : 'Image' is ambiguous, write System.Windows.Controls.Image"; $found++ }
    if ($text -match '(?<![\w.])Color\.From') { Warn "$name : 'Color' is ambiguous, write System.Windows.Media.Color"; $found++ }
}
if ($found -eq 0) { Ok "no known ambiguity found" }

# ---------------------------------------------------------------------- git
Head "Git"
$branch = git rev-parse --abbrev-ref HEAD 2>$null
if ($branch) {
    $changes = @(git status --short 2>$null).Count
    Write-Host "  branch: $branch   |   last commit: $(git log -1 --format='%h %ad %s' --date=short 2>$null)"
    if ($changes -gt 0) { Warn "$changes file(s) changed and not committed yet" } else { Ok "everything is committed" }
    $tags = (git tag 2>$null) -join ", "
    Write-Host "  tags: $(if ($tags) { $tags } else { '(none)' })"
    if (-not (Test-Path "$root/.gitignore")) { Warn ".gitignore is missing" }
    else {
        $ignore = Get-Content "$root/.gitignore" -Raw
        if ($ignore -match '(?m)^\s*publish/?\s*$') { Ok ".gitignore covers publish/" } else { Warn ".gitignore does not list publish/" }
    }
    $big = @(git ls-files 2>$null | ForEach-Object { Get-Item -LiteralPath $_ -ErrorAction SilentlyContinue } | Where-Object { $_.Length -gt 10MB })
    if ($big.Count -gt 0) { foreach ($b in $big) { Warn ("{0} is tracked and larger than 10 MB" -f $b.Name) } } else { Ok "no tracked file is larger than 10 MB" }
} else { Warn "this folder is not a git repository" }

# -------------------------------------------------------------- build + test
function Read-Tests($text) {
    $m = [regex]::Match($text, "total: (\d+), failed: (\d+), succeeded: (\d+)")
    if ($m.Success) { return @{ Total = [int]$m.Groups[1].Value; Failed = [int]$m.Groups[2].Value } }

    $totals = [regex]::Matches($text, "Total:\s+(\d+)")
    $fails = [regex]::Matches($text, "Failed:\s+(\d+)")
    if ($totals.Count -gt 0) {
        $sum = 0; foreach ($x in $totals) { $sum += [int]$x.Groups[1].Value }
        $bad = 0; foreach ($x in $fails) { $bad += [int]$x.Groups[1].Value }
        return @{ Total = $sum; Failed = $bad }
    }
    return $null
}

if ($Build) {
    Head "Build and tests"
    $out = dotnet build -v q 2>&1 | Out-String
    $errors = @($out -split "`r?`n" | Where-Object { $_ -match ' error ' } | Select-Object -Unique)
    if ($errors.Count -gt 0) {
        Fail ("the build has {0} error(s). First ones:" -f $errors.Count)
        $errors | Select-Object -First 10 | ForEach-Object { Write-Host "        $_" -ForegroundColor DarkRed }
    } else {
        Ok "the build succeeded"
        $t = dotnet test --no-build 2>&1 | Out-String
        $exit = $LASTEXITCODE
        $r = Read-Tests $t
        if ($exit -ne 0) {
            if ($r) { Fail ("tests: {0} failed out of {1}" -f $r.Failed, $r.Total) } else { Fail "tests failed (exit code $exit)" }
        }
        elseif ($r) { Ok ("tests: {0} passed" -f $r.Total) }
        else { Ok "tests passed (exit code 0)" }
    }
}

Write-Host ""
if ($script:fail -eq 0 -and $script:warn -eq 0) {
    Write-Host "All good." -ForegroundColor Green
} else {
    $color = if ($script:fail -gt 0) { "Red" } else { "Yellow" }
    Write-Host ("Result: {0} FAIL, {1} WARN" -f $script:fail, $script:warn) -ForegroundColor $color
}