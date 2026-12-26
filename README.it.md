# S44 Pak Compressor

**Lingue:** [简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md) · [Polski](README.pl.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

Compressore PAK per il client di Squad 44: ricomprime `Paks\pakchunk*.pak` con Zlib per liberare spazio, con ripristino con un clic. Non modifica la configurazione del gioco né installa localizzazioni.

> **Un'esecuzione completa libera circa 46 GB. I PAK compressi vengono letti normalmente dal gioco, senza effetti percepibili sul gioco.**

![S44 Pak Compressor](docs/screenshot-it.png)

## Funzioni

- Rileva Squad 44 dalle librerie Steam; selezione manuale: radice del gioco / PostScriptum / Content / Paks
- Backup opzionale dei PAK originali in `Paks\_original_uncompressed`
- Ripristino con un clic
- Avanzamento, log e stima dello spazio; annulla e riprendi
- Gestisce solo `pakchunk*.pak`; salta PAK non sicuri, cifrati o già compressi
- 12 lingue UI: 简体中文, 繁體中文, English, Deutsch, Français, Español, Italiano, Português (Brasil), Русский, Polski, 日本語, 한국어
- Tema chiaro/scuro automatico, angoli arrotondati di Windows 11, ridimensionamento DPI
- CLI: `/mode=compress`, `/mode=compressrestore`, `/mode=selftest`

## Download

[Release v1.0.0](https://github.com/GT730/s44-pak-compressor/releases/tag/v1.0.0) — `S44_PakCompressor_v1.0.0.exe` / ZIP.

[English full manual](docs/README.en.txt)

**Requisiti:** Windows 10 1903+ / Windows 11 64 bit, .NET Framework 4.8, gioco chiuso durante la compressione.

**Avviso:** lo strumento riscrive i PAK del gioco. Attiva il backup; utilizzo a proprio rischio.

## Compilazione

Windows + PowerShell (usa `csc.exe` di .NET Framework 4.8):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Ui
```

Codice in `src/`, lingue in `i18n/`, toolchain UnrealPak in `tools/unrealpak/`. Output: `build\S44_PakCompressor_v1.0.0.exe` (e CLI). `-Out <percorso>` per un percorso personalizzato.

## Come funziona

1. UnrealPak estrae un `pakchunk*.pak` nella cartella di lavoro `.s44c` del disco del gioco
2. Ricompressione con Zlib (blocchi da 64 KB); sostituzione solo se il file è più piccolo
3. Con il backup attivo l’originale va in `Paks\_original_uncompressed`
4. I file di lavoro vengono eliminati dopo il successo; conservati per riprendere dopo un’interruzione
5. «Ripristina» rimette i backup e rimuove la cartella

## Licenza

Codice con licenza [MIT](LICENSE). UnrealPak e le relative DLL in `tools/unrealpak/` provengono dalla toolchain UE4 e non sono coperti da MIT; vedi [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Strumento non ufficiale.
