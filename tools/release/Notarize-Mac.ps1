param(
    [Parameter(Mandatory)] [string] $Archive,
    [Parameter(Mandatory)] [string] $OutputDirectory
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
if (-not $IsMacOS) { throw 'Developer ID signing and notarization require macOS with Xcode.' }

$required = @('MACOS_CERTIFICATE_BASE64', 'MACOS_CERTIFICATE_PASSWORD', 'MACOS_NOTARY_KEY',
    'MACOS_NOTARY_KEY_ID', 'MACOS_NOTARY_ISSUER_ID')
$missing = $required | Where-Object { [string]::IsNullOrWhiteSpace([Environment]::GetEnvironmentVariable($_)) }
if ($missing) { throw "Missing macos-release environment secrets: $($missing -join ', ')" }

$source = (Get-Item -LiteralPath $Archive).FullName
$name = [IO.Path]::GetFileName($source)
if ($name -notmatch '^PitoRealm-v\d+\.\d+\.\d+-osx-(x64|arm64)\.zip$') {
    throw 'Expected an archive for a stable macOS build.'
}
$architecture = [Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString().ToLowerInvariant()
if ($Matches[1] -ne $architecture) { throw "The macOS archive does not match this $architecture runner." }
$destination = [IO.Path]::GetFullPath($OutputDirectory)
$finalArchive = Join-Path $destination $name
if (Test-Path -LiteralPath $finalArchive) { throw "The output archive already exists: $name" }

$workspace = Join-Path ([IO.Path]::GetTempPath()) "pitorealm-notary-$([guid]::NewGuid().ToString('N'))"
$cert = Join-Path $workspace 'certificate.p12'
$key = Join-Path $workspace 'notary.p8'
$keychain = Join-Path $workspace 'signing.keychain-db'
$keychainPassword = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$keychainCreated = $false
$originalKeychains = @(security list-keychains -d user | ForEach-Object { $_.Trim().Trim('"') })
$entitlements = Join-Path $PSScriptRoot 'Mac.entitlements'
New-Item -ItemType Directory -Path $workspace, $destination | Out-Null

try {
    chmod 700 $workspace
    [IO.File]::WriteAllBytes($cert, [Convert]::FromBase64String($env:MACOS_CERTIFICATE_BASE64))
    Remove-Item Env:MACOS_CERTIFICATE_BASE64
    [IO.File]::WriteAllText($key, $env:MACOS_NOTARY_KEY.Trim() + "`n")
    Remove-Item Env:MACOS_NOTARY_KEY
    chmod 600 $cert $key

    security create-keychain -p $keychainPassword $keychain
    $keychainCreated = $true
    security set-keychain-settings -lut 3600 $keychain
    security unlock-keychain -p $keychainPassword $keychain
    security list-keychains -d user -s $keychain @originalKeychains
    security import $cert -k $keychain -f pkcs12 -P $env:MACOS_CERTIFICATE_PASSWORD -T /usr/bin/codesign
    Remove-Item Env:MACOS_CERTIFICATE_PASSWORD
    Remove-Item -LiteralPath $cert
    security set-key-partition-list -S 'apple-tool:,apple:' -s -k $keychainPassword $keychain | Out-Null

    # Import Apple's intermediates into this temporary keychain to build the Developer ID chain.
    $installedHashes = security find-certificate -a -Z $keychain | Out-String
    foreach ($file in @('DeveloperIDCA.cer', 'DeveloperIDG2CA.cer')) {
        $intermediate = Join-Path $workspace $file
        Invoke-WebRequest -Uri "https://www.apple.com/certificateauthority/$file" -OutFile $intermediate
        $fingerprint = (Get-FileHash -LiteralPath $intermediate -Algorithm SHA256).Hash
        if ($installedHashes -notmatch $fingerprint) {
            security import $intermediate -k $keychain | Out-Null
        }
    }

    $identities = @(security find-identity -v -p codesigning $keychain | ForEach-Object {
        if ($_ -match '^\s*\d+\)\s+([A-Fa-f0-9]{40})\s+"Developer ID Application:') { $Matches[1] }
    })
    if ($identities.Count -ne 1) {
        throw 'The .p12 must contain one valid Developer ID Application identity and its private key.'
    }
    $sign = @('--force', '--sign', $identities[0], '--keychain', $keychain, '--options', 'runtime', '--timestamp')

    $unsigned = Join-Path $workspace 'before-signing'
    ditto -x -k $source $unsigned
    $bundle = Join-Path $unsigned 'PitoRealm.app'
    $native = Join-Path $bundle 'Contents/MacOS'
    plutil -lint $entitlements
    foreach ($binary in Get-ChildItem -LiteralPath $native -File | Where-Object Name -ne 'PitoRealm') {
        codesign @sign $binary.FullName
    }
    codesign @sign --entitlements $entitlements $bundle
    codesign --verify --strict --deep --verbose=2 $bundle

    $submission = Join-Path $workspace 'submission.zip'
    ditto -c -k --keepParent $bundle $submission
    $auth = @('--key', $key, '--key-id', $env:MACOS_NOTARY_KEY_ID, '--issuer', $env:MACOS_NOTARY_ISSUER_ID)
    try {
        $PSNativeCommandUseErrorActionPreference = $false
        $result = xcrun notarytool submit $submission @auth --wait --timeout 35m --output-format json
        $submitExit = $LASTEXITCODE
    }
    finally {
        $PSNativeCommandUseErrorActionPreference = $true
    }
    if (-not $result) { throw "Apple notarytool returned no submission result (exit $submitExit)." }

    $response = ($result -join "`n") | ConvertFrom-Json
    if ($response.id -and $response.status -ne 'In Progress') {
        $notaryLog = xcrun notarytool log $response.id @auth | Out-String
        $issues = ($notaryLog | ConvertFrom-Json).issues
        foreach ($issue in $issues) {
            Write-Warning "$($issue.severity) $($issue.path) $($issue.message)"
        }
    }
    if ($submitExit -ne 0 -or $response.status -ne 'Accepted') {
        throw "Apple did not accept submission $($response.id). Status: $($response.status)"
    }
    Write-Output "Apple accepted notarization submission $($response.id)."
    xcrun stapler staple $bundle

    $stapled = Join-Path $workspace $name
    ditto -c -k --keepParent $bundle $stapled
    $fresh = Join-Path $workspace 'verify-distribution'
    ditto -x -k $stapled $fresh
    $installed = Join-Path $fresh 'PitoRealm.app'
    codesign --verify --strict --deep --verbose=2 $installed
    xcrun stapler validate $installed
    spctl --assess --type execute --verbose=4 $installed
    & (Join-Path $installed 'Contents/MacOS/PitoRealm') --smoke-test --db (Join-Path $workspace 'smoke.db')

    Copy-Item -LiteralPath $stapled -Destination $finalArchive
    $hash = (Get-FileHash -LiteralPath $finalArchive -Algorithm SHA256).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText("$finalArchive.sha256", "$hash  $name`n")
}
finally {
    try {
        if ($keychainCreated) {
            try { security list-keychains -d user -s @originalKeychains }
            finally { security delete-keychain $keychain }
        }
    }
    finally {
        foreach ($secret in $required) { Remove-Item -LiteralPath "Env:$secret" -ErrorAction SilentlyContinue }
        Remove-Item -LiteralPath $workspace -Recurse -Force
    }
}
