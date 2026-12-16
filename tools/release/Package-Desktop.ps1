param(
    [Parameter(Mandatory)] [ValidateSet('win-x64', 'win-arm64', 'osx-x64', 'osx-arm64', 'linux-x64', 'linux-arm64')]
    [string] $Runtime,
    [Parameter(Mandatory)] [string] $OutputDirectory
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$portable = Join-Path $repo 'src/PitoRealm.Portable/PitoRealm.Portable.csproj'
$windows = $Runtime.StartsWith('win-')
$mac = $Runtime.StartsWith('osx-')

if (($windows -and -not $IsWindows) -or ($mac -and -not $IsMacOS) -or
    ($Runtime.StartsWith('linux-') -and -not $IsLinux)) {
    throw 'Run this script on the package target operating system so it can launch the built app.'
}

$nativeArchitecture = [Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString().ToLowerInvariant()
if ($Runtime.Split('-')[-1] -ne $nativeArchitecture) {
    throw "The $Runtime package needs a native runner. This runner is $nativeArchitecture."
}

$version = (dotnet msbuild $portable -nologo -getProperty:Version).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$') {
    throw "Unexpected desktop version: $version"
}
$tag = "v$version"
if ($env:GITHUB_REF_TYPE -eq 'tag' -and $env:GITHUB_REF_NAME -ne $tag) {
    throw "The tag $env:GITHUB_REF_NAME does not match the desktop version $tag."
}
$stem = "PitoRealm-$tag-$Runtime"
$destination = [IO.Path]::GetFullPath($OutputDirectory)
$workspace = Join-Path ([IO.Path]::GetTempPath()) "pitorealm-package-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $destination, $workspace | Out-Null
$package = Join-Path $workspace $stem
$project = if ($windows) { Join-Path $repo 'src/PitoRealm.Desktop/PitoRealm.Desktop.csproj' } else { $portable }
$bundle = Join-Path $package 'PitoRealm.app'
$publish = if ($mac) { Join-Path $bundle 'Contents/MacOS' } else { $package }
$publishOptions = if ($mac) { @('-p:PublishSingleFile=true', '-p:DebugType=None') } else { @() }
dotnet publish $project -c Release -r $Runtime --self-contained true "-p:Version=$version" -o $publish @publishOptions

$smokeSave = Join-Path $workspace 'smoke.db'
if ($mac) {
    & (Join-Path $PSScriptRoot 'Package-Mac.ps1') -Bundle $bundle -Logo (Join-Path $repo 'docs/images/logo.png') -Version $version
    $archive = Join-Path $destination "$stem.zip"
    ditto -c -k --keepParent $bundle $archive
}
elseif ($windows) {
    $archive = Join-Path $destination "$stem.zip"
    Compress-Archive -Path (Join-Path $package '*') -DestinationPath $archive
}
else {
    chmod +x (Join-Path $publish 'PitoRealm')
    $archive = Join-Path $destination "$stem.tar.gz"
    tar -czf $archive -C $workspace $stem
}

# Launch from a fresh extraction so the smoke test covers what users download.
$extract = Join-Path $workspace 'extract'
New-Item -ItemType Directory -Path $extract | Out-Null
if ($windows) {
    Expand-Archive -LiteralPath $archive -DestinationPath $extract
    $env:PITOREALM_HOME = Join-Path $workspace 'test-home'
    $preview = Join-Path $workspace 'preview.png'
    $app = Join-Path $extract 'PitoRealm.Desktop.exe'
    $process = Start-Process -FilePath $app -ArgumentList @('--preview', ('"' + $preview + '"')) -WindowStyle Hidden -PassThru
    if (-not $process.WaitForExit(60000)) {
        $process.Kill()
        throw 'The Windows desktop preview did not exit.'
    }
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $preview) -or (Get-Item $preview).Length -eq 0) {
        throw 'The Windows desktop did not generate a preview.'
    }
}
elseif ($mac) {
    ditto -x -k $archive $extract
    $app = Join-Path $extract 'PitoRealm.app/Contents/MacOS/PitoRealm'
    & $app --smoke-test --db $smokeSave
}
else {
    tar -xzf $archive -C $extract
    $app = Join-Path $extract "$stem/PitoRealm"
    xvfb-run -a $app --smoke-test --db $smokeSave
}

$hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText("$archive.sha256", "$hash  $([IO.Path]::GetFileName($archive))`n")
Write-Output "Verified $archive"
