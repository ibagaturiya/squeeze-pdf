# Builds dist\PDF verkleinern\ (exe + Ghostscript side by side) and the zip to send, named with the version.
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$ico  = "$root\src\icon.ico"
$out  = "$root\dist\PDF verkleinern"

if (-not (Test-Path $ico)) {   # orange tile with "PDF" and a down arrow
    Add-Type -AssemblyName System.Drawing
    $b = New-Object Drawing.Bitmap 64, 64
    $g = [Drawing.Graphics]::FromImage($b)
    $g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAliasGridFit'
    $g.FillRectangle((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(230,120,30))), 4, 4, 56, 56)
    $f = New-Object Drawing.Font 'Segoe UI', 15, ([Drawing.FontStyle]::Bold)
    $g.DrawString('PDF', $f, [Drawing.Brushes]::White, 8, 6)
    $g.FillPolygon([Drawing.Brushes]::White, [Drawing.Point[]]@((New-Object Drawing.Point 20,36),(New-Object Drawing.Point 44,36),(New-Object Drawing.Point 32,54)))
    $s = [IO.File]::Create($ico); [Drawing.Icon]::FromHandle($b.GetHicon()).Save($s); $s.Close()
}

New-Item -ItemType Directory -Force $out | Out-Null
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize `
    /out:"$out\PDF verkleinern.exe" /win32icon:"$ico" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll /r:System.Core.dll `
    "$root\src\PdfVerkleinern.cs"
if ($LASTEXITCODE) { throw "build failed" }
Copy-Item "$root\vendor\gs\gswin64c.exe", "$root\vendor\gs\gsdll64.dll" $out -Force
# Ghostscript is AGPL: ship its licence and where its source is.
Copy-Item "$root\vendor\gs\COPYING" "$out\Ghostscript-Lizenz.txt" -Force
Set-Content "$out\Ghostscript-Info.txt" -Encoding UTF8 -Value @(
    'gswin64c.exe und gsdll64.dll sind GPL Ghostscript 10.08.0 (c) Artifex Software, Lizenz: GNU AGPL v3 (Ghostscript-Lizenz.txt).',
    'Quellcode: https://github.com/ArtifexSoftware/ghostpdl  -  unveraendert, von https://github.com/ArtifexSoftware/ghostpdl-downloads')

$ver = [regex]::Match((Get-Content "$root\src\PdfVerkleinern.cs" -Raw -Encoding UTF8), 'Version = "([\d.]+)"').Groups[1].Value
Compress-Archive $out "$root\dist\PDF verkleinern v$ver.zip" -Force

# share\ = what goes out to people: only the newest zip, plus the GIF and Mail.txt.
Get-ChildItem "$root\share" -Filter "PDF verkleinern v*.zip" | Remove-Item
Copy-Item "$root\dist\PDF verkleinern v$ver.zip" "$root\share\"
(Get-Content "$root\share\Mail.txt" -Raw -Encoding UTF8) -replace 'v[\d.]+\.zip', "v$ver.zip" |
    Set-Content "$root\share\Mail.txt" -NoNewline -Encoding UTF8
Get-ChildItem "$root\dist" -Recurse -File | Select-Object @{n='File';e={$_.FullName.Substring($root.Length + 6)}}, @{n='MB';e={[math]::Round($_.Length/1MB,1)}}
