param(
    [Parameter(Mandatory)] [string] $Bundle,
    [Parameter(Mandatory)] [string] $Logo,
    [Parameter(Mandatory)] [string] $Version
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$contents = Join-Path $Bundle 'Contents'
$bin = Join-Path $contents 'MacOS'
$resources = Join-Path $contents 'Resources'
$icons = Join-Path (Split-Path -Parent $Bundle) 'PitoRealm.iconset'
New-Item -ItemType Directory -Path $resources, $icons | Out-Null
foreach ($size in @(16, 32, 128, 256, 512)) {
    sips -z $size $size $Logo --out (Join-Path $icons "icon_${size}x${size}.png") | Out-Null
    $retina = 2 * $size
    sips -z $retina $retina $Logo --out (Join-Path $icons "icon_${size}x${size}@2x.png") | Out-Null
}
iconutil -c icns $icons -o (Join-Path $resources 'PitoRealm.icns')
$numericVersion = $Version.Split('-')[0]
$plist = @"
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleExecutable</key><string>PitoRealm</string>
    <key>CFBundleIdentifier</key><string>com.pitopotato.pitorealm</string>
    <key>CFBundleName</key><string>PitoRealm</string>
    <key>CFBundleIconFile</key><string>PitoRealm.icns</string>
    <key>CFBundlePackageType</key><string>APPL</string>
    <key>CFBundleVersion</key><string>$numericVersion</string>
    <key>CFBundleShortVersionString</key><string>$numericVersion</string>
    <key>LSMinimumSystemVersion</key><string>14.0</string>
    <key>NSHighResolutionCapable</key><true/>
</dict>
</plist>
"@
[IO.File]::WriteAllText((Join-Path $contents 'Info.plist'), $plist)
plutil -lint (Join-Path $contents 'Info.plist')
chmod +x (Join-Path $bin 'PitoRealm')

# Use an ad hoc signature for the preview and seal the nested native code first.
Get-ChildItem -LiteralPath $bin -Recurse -Filter '*.dylib' | ForEach-Object {
    codesign --force --sign - $_.FullName
}
codesign --force --sign - $Bundle
codesign --verify --deep --strict $Bundle
