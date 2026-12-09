# Builds dist\Squeeze\ (exe + Ghostscript side by side) and the zip to send, named with the version.
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$ico  = "$root\src\icon.ico"
$out  = "$root\dist\Squeeze"

New-Item -ItemType Directory -Force $out | Out-Null
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize `
    /out:"$out\Squeeze.exe" /win32icon:"$ico" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll /r:System.Core.dll `
    "$root\src\Squeeze.cs"
if ($LASTEXITCODE) { throw "build failed" }
Copy-Item "$root\vendor\gs\gswin64c.exe", "$root\vendor\gs\gsdll64.dll" $out -Force
# Ghostscript is AGPL: ship its licence and where its source is.
Copy-Item "$root\vendor\gs\COPYING" "$out\Ghostscript-License.txt" -Force
Set-Content "$out\Ghostscript-Info.txt" -Encoding UTF8 -Value @(
    'gswin64c.exe and gsdll64.dll are GPL Ghostscript 10.08.0 (c) Artifex Software, licence: GNU AGPL v3 (Ghostscript-License.txt).',
    'Source code: https://github.com/ArtifexSoftware/ghostpdl  -  unmodified, from https://github.com/ArtifexSoftware/ghostpdl-downloads')

$ver = [regex]::Match((Get-Content "$root\src\Squeeze.cs" -Raw -Encoding UTF8), 'Version = "([\d.]+)"').Groups[1].Value
Compress-Archive $out "$root\dist\Squeeze v$ver.zip" -Force

# share\ = what goes out to people: only the newest zip, plus the GIF and Mail.txt.
Get-ChildItem "$root\share" -Filter "Squeeze v*.zip" | Remove-Item
Copy-Item "$root\dist\Squeeze v$ver.zip" "$root\share\"
(Get-Content "$root\share\Mail.txt" -Raw -Encoding UTF8) -replace 'v[\d.]+\.zip', "v$ver.zip" |
    Set-Content "$root\share\Mail.txt" -NoNewline -Encoding UTF8
Get-ChildItem "$root\dist" -Recurse -File | Select-Object @{n='File';e={$_.FullName.Substring($root.Length + 6)}}, @{n='MB';e={[math]::Round($_.Length/1MB,1)}}
