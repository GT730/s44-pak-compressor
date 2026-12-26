# S44 Pak Compressor

**Languages:** [简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md) · [Polski](README.pl.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

Squad 44 client PAK compressor: recompresses `Paks\pakchunk*.pak` with Zlib to free disk space, with one-click restore. It does not change game configuration or install localization.

> **A full run frees about 46 GB. Compressed PAKs are still read normally by the game — virtually no impact on gameplay.**

![S44 Pak Compressor](docs/screenshot-en.png)

## Features

- Auto-detects Squad 44 from Steam libraries; manual folder picker accepts game root / PostScriptum / Content / Paks
- Optional backup of original PAKs to `Paks\_original_uncompressed`
- One-click restore puts the original PAKs back
- Live progress, log, disk-space estimate; cancel and resume
- Only handles `pakchunk*.pak`; unsafe, encrypted or already-compressed Paks are skipped
- 12 UI languages: 简体中文, 繁體中文, English, Deutsch, Français, Español, Italiano, Português (Brasil), Русский, Polski, 日本語, 한국어
- Auto dark / light theme, Windows 11 rounded corners, DPI scaling
- CLI: `/mode=compress`, `/mode=compressrestore`, `/mode=selftest`

## Download

[Release v1.0.0](https://github.com/GT730/s44-pak-compressor/releases/tag/v1.0.0) — `S44_PakCompressor_v1.0.0.exe` or the ZIP bundle.

Full manual: [English](docs/README.en.txt) · [中文](docs/使用说明.txt)

**Requirements:** Windows 10 1903+ / Windows 11 64-bit, .NET Framework 4.8, game closed while compressing.

**Warning:** this tool rewrites game PAKs. Enable backup before starting; use at your own risk.

## Build

Windows + PowerShell (uses the system .NET Framework 4.8 `csc.exe`):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Ui
```

Source is in `src/`; UI languages in `i18n/`; UnrealPak toolchain in `tools/unrealpak/`. Output: `build\S44_PakCompressor_v1.0.0.exe` (and the CLI build). Use `-Out <path>` for a custom path.

## How it works

1. UnrealPak extracts a `pakchunk*.pak` to the `<game drive>\.s44c` work folder
2. Files are repacked with Zlib (64 KB blocks); the new PAK replaces the old one only if smaller
3. With backup enabled, the original moves to `Paks\_original_uncompressed`
4. Work files are removed after success; kept for resume after an interruption
5. `Restore` moves backups back and removes the backup folder

## License

Project code is released under [MIT](LICENSE). UnrealPak and its DLLs under `tools/unrealpak/` come from the Unreal Engine 4 toolchain and are not covered by MIT; see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). This is not an official Squad 44 tool.
