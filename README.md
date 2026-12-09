# PDF verkleinern

![So geht's](docs/demo.gif)

Macht grosse PDFs klein, z. B. 150 MB → 4 MB. Linien und Text bleiben unverändert scharf, nur Bilder werden verkleinert. Für Windows 10 und 11.

## Installieren

1. **[Zip herunterladen](../../releases/latest)** und entpacken.
2. «PDF verkleinern.exe» einmal doppelklicken. Danach ist das Symbol auf dem Desktop.

Falls Windows warnt: «Weitere Informationen» → «Trotzdem ausführen».

## Benutzen

PDFs oder ganze Ordner auf das Desktop-Symbol ziehen (oder kopieren und auf das Symbol klicken), Grösse eingeben (5 MB vorgeschlagen), Enter.
Jede Datei bekommt ihre eigene `Name_klein.pdf` neben dem Original. Das Original bleibt unverändert.

## Bauen

`build.ps1` baut alles mit dem C#-Compiler, der in Windows schon dabei ist. Dafür braucht es in `vendor\gs\` die Dateien `gswin64c.exe`, `gsdll64.dll` und `COPYING` aus [Ghostscript 10.08 (64 bit)](https://github.com/ArtifexSoftware/ghostpdl-downloads/releases).

## Lizenz

Code © Ivan Bagaturiya.
Der Download enthält [GPL Ghostscript](https://www.ghostscript.com) von Artifex Software, unverändert, unter der GNU AGPL v3 (Lizenz liegt im Zip bei, Quellcode: [ghostpdl](https://github.com/ArtifexSoftware/ghostpdl)).
