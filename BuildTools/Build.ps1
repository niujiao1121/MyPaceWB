#requires -Version 7.2
[CmdletBinding()]
param([string]$Cache = "$PSScriptRoot/../build/cache")
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path $PSScriptRoot
$version = ([regex]::Match([IO.File]::ReadAllText("$root/Source/Plugin.cs"), 'BepInPlugin\("[^"]+", "[^"]+", "(\d+\.\d+\.\d+)"\)')).Groups[1].Value
if (!$version) { throw 'Missing plugin version' }
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$work = "$root/build/$([guid]::NewGuid().ToString('N'))"
$refs = "$work/refs"
[IO.Directory]::CreateDirectory($refs) | Out-Null
[IO.Directory]::CreateDirectory($Cache) | Out-Null
function Get-PinnedArchive($Name, $Url, $Sha) {
    $path = Join-Path $Cache "$Name.zip"
    if (!(Test-Path -LiteralPath $path)) {
        Invoke-WebRequest -Uri $Url -OutFile $path -MaximumRetryCount 2 -TimeoutSec 120
    }
    if ((Get-FileHash -LiteralPath $path).Hash -ne $Sha) { throw "Unexpected checksum for $Name" }
}
Get-PinnedArchive bepinex 'https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip' '6C57A714A892EFB4E9E1FEF63D608A3391F30EC984031C465404E4EE381A0755'
Get-PinnedArchive doorstop 'https://codeload.github.com/NeighTools/UnityDoorstop/zip/refs/tags/v4.6.0' '95A3D62F5CB2FC792F1DFC61E6B09F78E685E0966401E6F9E6FA58540249E0EA'
Get-PinnedArchive unity 'https://nuget.bepinex.dev/v3/package/unityengine.modules/2022.3.62/unityengine.modules.2022.3.62.nupkg' '58FAFA575544D7216AE60B3D489C82593354D9664AAA39B3BA34A8537B06183A'
Get-PinnedArchive r3 'https://api.nuget.org/v3-flatcontainer/r3/1.3.0/r3.1.3.0.nupkg' '207282F13CD33D5F454A551A85B675100B4439A0131D40774DAEEC9C95B53CAC'
function Copy-ArchiveEntry($Archive, $Entry, $Path) {
    $zip = [IO.Compression.ZipFile]::OpenRead("$Cache/$Archive.zip")
    try { [IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry($Entry), $Path) }
    finally { $zip.Dispose() }
}
function Invoke-Compiler {
    # Legacy csc treats forward slashes embedded in Windows paths as switches.
    $compilerArgs = foreach ($arg in $args) { $arg -replace '(?<=.)/', '\' }
    # Unity exposes unused Span overloads missing from the Framework facade.
    # Reject other warnings and compare the entire normalized output for release builds.
    & $csc /nologo /noconfig /codepage:65001 /optimize+ /nowarn:1684 /warnaserror+ @compilerArgs
    if ($LASTEXITCODE) { throw 'Compilation failed' }
}
[IO.Compression.ZipFile]::ExtractToDirectory("$Cache/bepinex.zip", "$work/Full")
$names = @('UnityEngine','UnityEngine.CoreModule','UnityEngine.IMGUIModule','UnityEngine.TextRenderingModule','UnityEngine.InputLegacyModule','UnityEngine.UIModule')
foreach ($name in $names) {
    Copy-ArchiveEntry unity "lib/net45/$name.dll" "$refs/$name.dll"
}
Copy-ArchiveEntry r3 'lib/netstandard2.0/R3.dll' "$refs/R3.dll"
$options = @('/reference:mscorlib.dll','/reference:System.dll','/reference:System.Core.dll','/reference:netstandard.dll',"/reference:$refs/R3.dll")
$options += $names | ForEach-Object { "/reference:$refs/$_.dll" }
# The declarations have no runtime implementation. Only the actual mod goes into plugins.
foreach ($name in 'UnityEngine.UI','Unity.TextMeshPro','Unity.RenderPipelines.Core.Runtime','Unity.RenderPipelines.Universal.Runtime','Assembly-CSharp') {
    Invoke-Compiler /target:library "/out:$refs/$name.dll" @options "$PSScriptRoot/References/$name.cs"
    $options += "/reference:$refs/$name.dll"
}
$src = Get-ChildItem -LiteralPath "$root/Source" -File -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName
$relative = "BepInEx/plugins/MyPaceWB-$version.dll"
$dll = "$work/Plugin/$relative"
[IO.Directory]::CreateDirectory((Split-Path $dll)) | Out-Null
Invoke-Compiler /target:library "/out:$dll" "/reference:$work/Full/BepInEx/core/BepInEx.dll" @options @src
if ([Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString(3) -ne $version) { throw 'Version mismatch' }
Write-Host "Compiled $dll"

Invoke-Compiler /target:exe "/out:$work/Portable.exe" /reference:System.dll "$root/Tests/Portable.cs" "$root/Source/Meter.cs" "$root/Source/GraphicsBounds.cs" "$root/Source/CorrectionTransition.cs"
& "$work/Portable.exe"
if ($LASTEXITCODE) { throw 'Portable checks failed' }
$actual = & "$PSScriptRoot/Get-PluginFingerprint.ps1" -Path $dll
Write-Host "Normalized DLL fingerprint $actual"
if ($env:RELEASE_TAG) {
    if ($env:RELEASE_TAG -cne "v$version") { throw 'Tag and plugin version differ' }
    $expected = (Get-Content "$PSScriptRoot/Verified/$version.sha256" -Raw).Trim()
    if ($actual -cne $expected) { throw 'DLL differs from the build verified against the game' }
}
$notices = "$work/Full/MyPaceWB-Notices"
[IO.Directory]::CreateDirectory($notices) | Out-Null
Copy-Item "$PSScriptRoot/ThirdPartyNotices.txt" "$notices/third-party-notices.txt"
Copy-Item "$Cache/doorstop.zip" "$notices/UnityDoorstop-4.6.0-source.zip"
Copy-ArchiveEntry doorstop 'UnityDoorstop-4.6.0/LICENSE' "$notices/UnityDoorstop-LICENSE.txt"
[IO.Directory]::CreateDirectory("$work/Full/BepInEx/plugins") | Out-Null
Copy-Item -LiteralPath $dll -Destination "$work/Full/$relative"
$dist = "$work/dist"
[IO.Directory]::CreateDirectory($dist) | Out-Null
foreach ($kind in 'Plugin','Full') {
    $zipPath = "$dist/MyPaceWB-$version-$kind-win-x64.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory("$work/$kind", $zipPath)
    $zip = [IO.Compression.ZipFile]::OpenRead($zipPath)
    try {
        $allowed = @($relative)
        if ($kind -eq 'Full') {
            $loader = [IO.Compression.ZipFile]::OpenRead("$Cache/bepinex.zip")
            try { $allowed += $loader.Entries.FullName } finally { $loader.Dispose() }
            $allowed += Get-ChildItem $notices -File | ForEach-Object { "MyPaceWB-Notices/$($_.Name)" }
        }
        if (Compare-Object $allowed $zip.Entries.FullName -CaseSensitive) { throw "Bad $kind ZIP layout" }
        $stream = $zip.GetEntry($relative).Open()
        try {
            if ((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash $dll).Hash) { throw "Bad plugin in $kind" }
        } finally { $stream.Dispose() }
    } finally { $zip.Dispose() }
    Write-Host "PASS $kind package $((Get-FileHash $zipPath).Hash)"
}
if ($env:GITHUB_OUTPUT) {
    "dist=$dist" | Out-File -FilePath $env:GITHUB_OUTPUT -Encoding utf8 -Append
}
Write-Host "Packages in $dist"
