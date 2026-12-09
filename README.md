# Squeeze

![How it works](docs/demo.gif)

Squeezes big PDFs small, e.g. 150 MB → 4 MB. Lines and text stay perfectly sharp; only images get smaller. For Windows 10 and 11.

## Install

1. **[Download the zip](../../releases/latest)** and unzip it.
2. Double-click `Squeeze.exe` once. The Squeeze icon is now on your desktop.

If Windows warns you: "More info" → "Run anyway".

## Use

Drag PDFs or whole folders onto the desktop icon (or copy them and click the icon), type the size you want (5 MB suggested), press Enter.
Every file gets its own `name_small.pdf` next to the original. The original is never touched.

## Build

`build.ps1` builds everything with the C# compiler that already comes with Windows. It needs `gswin64c.exe`, `gsdll64.dll` and `COPYING` from [Ghostscript 10.08 (64 bit)](https://github.com/ArtifexSoftware/ghostpdl-downloads/releases) in `vendor\gs\`.

## License

Code © Ivan Bagaturiya.
The download includes [GPL Ghostscript](https://www.ghostscript.com) by Artifex Software, unmodified, under the GNU AGPL v3 (license included in the zip, source code: [ghostpdl](https://github.com/ArtifexSoftware/ghostpdl)).
