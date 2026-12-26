# S44 Pak Compressor

**Sprachen:** [简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md) · [Polski](README.pl.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

PAK-Kompressor für den Squad-44-Client: komprimiert `Paks\pakchunk*.pak` mit Zlib neu, um Speicherplatz zu sparen – mit Ein-Klick-Wiederherstellung. Ändert keine Spielkonfiguration und installiert keine Lokalisierung.

> **Ein vollständiger Lauf spart etwa 46 GB. Die komprimierten PAKs werden weiterhin normal vom Spiel gelesen – praktisch keine Auswirkungen auf das Spiel.**

![S44 Pak Compressor](docs/screenshot-de.png)

## Funktionen

- Findet Squad 44 automatisch über die Steam-Bibliotheken; Ordnerauswahl für Spielstamm / PostScriptum / Content / Paks
- Optionales Backup der Original-PAKs nach `Paks\_original_uncompressed`
- Wiederherstellung mit einem Klick
- Fortschritt, Protokoll, Speicherplatz-Schätzung; abbrechen und fortsetzen
- Bearbeitet nur `pakchunk*.pak`; unsichere, verschlüsselte oder bereits komprimierte PAKs werden übersprungen
- 12 UI-Sprachen: 简体中文, 繁體中文, English, Deutsch, Français, Español, Italiano, Português (Brasil), Русский, Polski, 日本語, 한국어
- Automatisches Hell/Dunkel-Theme, Windows-11-Rundungen, DPI-Skalierung
- CLI: `/mode=compress`, `/mode=compressrestore`, `/mode=selftest`

## Download

[Release v1.0.0](https://github.com/GT730/s44-pak-compressor/releases/tag/v1.0.0) — `S44_PakCompressor_v1.0.0.exe` / ZIP.

[English full manual](docs/README.en.txt)

**Anforderungen:** Windows 10 1903+ / Windows 11 64 Bit, .NET Framework 4.8, Spiel während der Komprimierung geschlossen.

**Warnung:** Das Tool ändert Spiel-PAKs. Vor dem Start Backup aktivieren; Nutzung auf eigene Gefahr.

## Build

Windows + PowerShell (nutzt `csc.exe` aus dem .NET Framework 4.8):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Ui
```

Quellcode in `src/`, UI-Sprachen in `i18n/`, UnrealPak-Toolchain in `tools/unrealpak/`. Ausgabe: `build\S44_PakCompressor_v1.0.0.exe` (und CLI). Mit `-Out <Pfad>` lässt sich der Pfad ändern.

## Funktionsweise

1. UnrealPak entpackt ein `pakchunk*.pak` in den Arbeitsordner `<Laufwerk>:\.s44c`
2. Neuverpackung mit Zlib (64-KB-Blöcke); Ersetzen nur bei kleinerer Datei
3. Bei aktivem Backup wird das Original nach `Paks\_original_uncompressed` verschoben
4. Arbeitsdateien werden nach Erfolg gelöscht; bei Abbruch für die Fortsetzung behalten
5. „Wiederherstellen“ legt die Backups zurück und entfernt den Backup-Ordner

## Lizenz

Code unter [MIT](LICENSE). UnrealPak und DLLs in `tools/unrealpak/` stammen aus der Unreal-Engine-4-Toolchain und fallen nicht unter MIT; siehe [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Kein offizielles Squad-44-Tool.
