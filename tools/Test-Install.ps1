<#
.SYNOPSIS
    Installs the packed package the way a user would, and compiles the help patches that came
    out of it. Verifies the one thing dev-loop testing cannot.

.DESCRIPTION
    Everything else in this repository tests the package as it sits in the working tree:
    `--package-repositories dist;deps;<sibling>\dist` hands vvvv every folder we happen to
    have. A user has none of that. They install one package and expect its dependencies to
    arrive with it, and its help patches to open without red nodes.

    Between those two situations sits an assumption that was reasoned about for weeks and
    never measured: **a `<dependency>` in the nuspec means the dependency is installed too.**
    Specifically `VL.NetTopologySuite`, which the help patches need because they create
    geometry, and which nothing in the working-tree setup proves is reachable.

    So this script:

      1. resolves VL.Mapsui from dist\feed (plus the sibling feed and nuget.org) into a
         throwaway folder, with NuGet doing the dependency graph -- the same resolution a
         user's install performs;
      2. reports whether each expected dependency actually landed;
      3. compiles every help patch **from inside the installed package**, with that folder as
         the only package repository.

    A red node in vvvv is an unresolved node, and an unresolved node fails the compile. So a
    clean run here is the strongest evidence available short of publishing -- and publishing
    is irreversible, which is why this exists.

    Nothing is installed into vvvv's own `%LOCALAPPDATA%\vvvv\gamma\nugets\`: that folder is
    shared by everything vvvv loads and outlived an uninstall by five months once already.

.PARAMETER OutputDirectory
    Where to install. Defaults to a temp folder. Keep it to inspect what landed.

.PARAMETER Version
    Which version to install. Defaults to the version in the nuspec.

.PARAMETER Published
    The install-back check after a release: THIS package too comes from nuget.org, with no local
    feed at all. Implies -FromNuGetOrg, and the package itself must carry nuget.org's signature.
    Use with -Version for the published version, e.g. after the working version was bumped:
        .\tools\Test-Install.ps1 -Published -Version 0.0.1-alpha

.PARAMETER FromNuGetOrg
    Resolve every dependency from nuget.org itself: no sibling feed, and neither the global
    packages folder nor the HTTP cache is read. Without it, a dependency already cached from a
    LOCAL build of the same version passes silently - measured 2026-09-26, when
    VL.NetTopologySuite 0.0.1-alpha "came along" from %USERPROFILE%\.nuget\packages, whose
    .nupkg.metadata named the sibling's dist\feed, a day after the real one reached nuget.org.
    With it, each VL.* dependency must carry .signature.p7s, the repository signature nuget.org
    adds to every package it serves and a local pack never has.

.EXAMPLE
    .\pack.ps1 ; .\tools\Test-Install.ps1
#>
param(
    [string]$OutputDirectory,
    [string]$Version,
    [switch]$FromNuGetOrg,
    [switch]$Published,
    # The sibling checkout of VL.NetTopologySuite, by default the folder vl-nettopologysuite next to
    # this repository (clone both into one parent folder).
    [string]$NtsRepo = ''
)
if ($Published) { $FromNuGetOrg = $true }

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$RepoRoot = Split-Path $PSScriptRoot -Parent
$Vvvvc    = & (Join-Path $PSScriptRoot 'Find-Vvvv.ps1') -Compiler
$Vvvv     = Split-Path $Vvvvc -Parent
$NuGet    = & (Join-Path $PSScriptRoot 'Find-Vvvv.ps1') -NuGet   # 8.0 ships none
if (-not $NtsRepo) { $NtsRepo = Join-Path (Split-Path $RepoRoot -Parent) 'vl-nettopologysuite' }
$SiblingFeed = Join-Path $NtsRepo 'dist\feed'

foreach ($tool in @($NuGet, $Vvvvc)) {
    if (-not (Test-Path $tool)) { Write-Host "not found: $tool" -ForegroundColor Red; exit 1 }
}

$feed = Join-Path $RepoRoot 'dist\feed'
if (-not $Published -and -not (Get-ChildItem $feed -Filter *.nupkg -ErrorAction SilentlyContinue)) {
    Write-Host "no nupkg in dist\feed - run .\pack.ps1 first" -ForegroundColor Red
    exit 1
}

$nuspec = Get-ChildItem $RepoRoot -Filter *.nuspec -File | Select-Object -First 1
[xml]$nuspecXml = Get-Content $nuspec.FullName -Raw
$packageId = $nuspecXml.package.metadata.id
if (-not $Version) { $Version = $nuspecXml.package.metadata.version }

# What the nuspec promises will come along. Checked by name, because that is the promise.
# XPath rather than property access: dependencies may be wrapped in <group> elements, and
# property access silently walks only one level.
$ns = New-Object Xml.XmlNamespaceManager($nuspecXml.NameTable)
$ns.AddNamespace('n', $nuspecXml.DocumentElement.NamespaceURI)
$expected = @($nuspecXml.SelectNodes('//n:dependency', $ns) | ForEach-Object { $_.id })
if ($expected.Count -eq 0) {
    Write-Host "the nuspec declares no dependencies - nothing to verify" -ForegroundColor DarkYellow
}

# A temp folder of our own is deleted at the end, pass or fail: each help patch compiles into a
# self-contained program (~390 MB), and kept runs filled %TEMP% with 12 GB a run (2026-12-09).
# Pass -OutputDirectory to keep what landed.
$ownTemp = -not $OutputDirectory
if ($ownTemp) {
    $OutputDirectory = Join-Path ([IO.Path]::GetTempPath()) "vl-mapsui-install-$PID"
}
function Exit-Install([int]$code) {
    if ($ownTemp -and (Test-Path $OutputDirectory)) { cmd /c rd /s /q "`"$OutputDirectory`"" }
    exit $code
}
New-Item -ItemType Directory $OutputDirectory -Force | Out-Null

Write-Host "installing $packageId $Version -> $OutputDirectory`n"

if ($FromNuGetOrg -and (Test-Path $OutputDirectory) -and (Get-ChildItem $OutputDirectory)) {
    Write-Host "-FromNuGetOrg needs an empty OutputDirectory: packages already there are reused" -ForegroundColor Red
    exit 1
}
$useSibling = (Test-Path $SiblingFeed) -and -not $FromNuGetOrg

# [string[]], or a one-element result unrolls to a string and += concatenates the paths
[string[]]$sources = if ($Published) { @() } else { @($feed) }
if ($useSibling) { $sources += $SiblingFeed }
$sources += 'https://api.nuget.org/v3/index.json'

$cacheFlags = if ($FromNuGetOrg) { @('-NoHttpCache', '-DirectDownload') } else { @() }
$log = & $NuGet install $packageId -Version $Version -PreRelease @cacheFlags `
    -Source ($sources -join ';') -OutputDirectory $OutputDirectory -NonInteractive 2>&1

if ($LASTEXITCODE -ne 0) {
    $log | Select-Object -Last 15 | ForEach-Object { Write-Host "   $_" -ForegroundColor Red }
    Write-Host "`nFAIL - the package does not even install." -ForegroundColor Red
    Exit-Install 1
}

# ---- 1. did the promised dependencies arrive? ------------------------------------------------
$landed = @(Get-ChildItem $OutputDirectory -Directory | ForEach-Object { $_.Name })
$missing = @()

foreach ($dependency in $expected) {
    if ($landed | Where-Object { $_ -like "$dependency.*" }) {
        Write-Host ("  ok    {0} came along" -f $dependency) -ForegroundColor DarkGray
    }
    else {
        $missing += $dependency
        Write-Host ("  FAIL  {0} did NOT install - a patch needing it opens with red nodes" -f $dependency) -ForegroundColor Red
    }
}
Write-Host ("        ({0} packages in total)`n" -f $landed.Count)

# ---- 1b. with -FromNuGetOrg: prove where our own dependencies came from ----------------------
if ($FromNuGetOrg) {
    $ours = @($expected | Where-Object { $_ -like 'VL.*' })
    if ($Published) { $ours = @($packageId) + $ours }
    foreach ($dependency in $ours) {
        $folder = Get-ChildItem $OutputDirectory -Directory | Where-Object { $_.Name -like "$dependency.*" } | Select-Object -First 1
        if (-not $folder) { continue }
        $nupkg = Get-ChildItem $folder.FullName -Filter *.nupkg | Select-Object -First 1
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zip = [IO.Compression.ZipFile]::OpenRead($nupkg.FullName)
        $signed = [bool]($zip.Entries | Where-Object { $_.FullName -eq '.signature.p7s' })
        $zip.Dispose()
        if ($signed) {
            Write-Host ("  ok    {0} carries nuget.org's repository signature - it came from nuget.org" -f $folder.Name) -ForegroundColor DarkGray
        } else {
            $missing += $dependency
            Write-Host ("  FAIL  {0} has no .signature.p7s - it came from a local build, not nuget.org" -f $folder.Name) -ForegroundColor Red
        }
    }
    Write-Host ""
}

# ---- 2. compile the help patches that shipped inside the package -----------------------------
$installed = Get-ChildItem $OutputDirectory -Directory | Where-Object { $_.Name -like "$packageId.*" } | Select-Object -First 1
$helpPatches = @(Get-ChildItem (Join-Path $installed.FullName 'help') -Filter *.vl -ErrorAction SilentlyContinue)

if ($helpPatches.Count -eq 0) {
    Write-Host "FAIL - the installed package contains no help patches." -ForegroundColor Red
    Exit-Install 1
}

# vvvvc needs the package FOLDER repository and, separately, a NuGet source for restore -
# see tools\Compile-HelpPatches.ps1 for why both are required.
$compileRoot = Join-Path $OutputDirectory '_compile'
New-Item -ItemType Directory $compileRoot -Force | Out-Null
@"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
$(if (-not $Published) { "    <add key=`"feed`" value=`"$feed`" />" })
$(if ($useSibling) { "    <add key=`"sibling`" value=`"$SiblingFeed`" />" })
  </packageSources>
</configuration>
"@ | Set-Content (Join-Path $compileRoot 'NuGet.config') -Encoding utf8

Write-Host "compiling $($helpPatches.Count) help patch(es) from the INSTALLED package`n"

$failed = @()
foreach ($patch in $helpPatches) {
    $dir = Join-Path $compileRoot ($patch.BaseName -replace '[^\w]', '_')
    $out = & $Vvvvc $patch.FullName --output-directory $dir --package-repositories $OutputDirectory 2>&1

    if ($LASTEXITCODE -eq 0) { Write-Host ("  ok    {0}" -f $patch.Name) -ForegroundColor DarkGray; continue }

    $failed += $patch.Name
    Write-Host ("  FAIL  {0}" -f $patch.Name) -ForegroundColor Red
    $out | Select-String -Pattern 'error|Not found|Missing|ambiguous' -CaseSensitive:$false |
        Select-Object -First 3 | ForEach-Object { Write-Host "          $(($_ -replace '\s+', ' ').Trim())" -ForegroundColor Red }
}

Write-Host ''
if ($missing.Count -gt 0 -or $failed.Count -gt 0) {
    if ($missing.Count) { Write-Host "FAIL - missing dependencies: $($missing -join ', ')" -ForegroundColor Red }
    if ($failed.Count)  { Write-Host "FAIL - $($failed.Count) installed help patch(es) do not compile: $($failed -join ', ')" -ForegroundColor Red }
    Exit-Install 1
}

Write-Host "PASS - the package installs with its dependencies and every shipped help patch compiles from it." -ForegroundColor Green
Write-Host "  This is resolution and node existence. It does not prove the patches RUN - that still needs a"
Write-Host "  GUI round - and it does not prove nuget.org behaves like a local feed."
Exit-Install 0
