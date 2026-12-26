# S44 Pak Compressor

**語言：** [简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md) · [Polski](README.pl.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

Squad 44 用戶端 PAK 壓縮工具：用 Zlib 重新壓縮 `Paks\pakchunk*.pak` 以節省磁碟空間，可隨時還原；不修改遊戲設定、不安裝中文化。

> **完整壓縮可釋放約 46 GB 空間；壓縮後的 PAK 仍由遊戲正常讀取，對遊戲執行幾乎沒有影響。**

![S44 Pak Compressor](docs/screenshot-zh-Hant.png)

## 功能

- 自動從 Steam 函式庫偵測 Squad 44，也可手動選擇資料夾（遊戲根目錄 / PostScriptum / Content / Paks）
- 可選擇備份原始 PAK 到 `Paks\_original_uncompressed`
- 一鍵還原，把原始 PAK 放回原位
- 即時進度、紀錄、空間預估；可取消並續跑
- 只處理 `pakchunk*.pak`；不安全、加密或已壓縮的 PAK 會跳過
- 12 種介面語言：简体中文、繁體中文、English、Deutsch、Français、Español、Italiano、Português (Brasil)、Русский、Polski、日本語、한국어
- 深色 / 淺色主題自動切換、Windows 11 圓角、DPI 縮放
- 命令列：`/mode=compress`、`/mode=compressrestore`、`/mode=selftest`

## 下載

[Release v1.0.0](https://github.com/GT730/s44-pak-compressor/releases/tag/v1.0.0) — `S44_PakCompressor_v1.0.0.exe` 或 ZIP 包。

完整說明：[中文](docs/使用说明.txt) · [English](docs/README.en.txt)

**需求：** Windows 10 1903+ / Windows 11 64 位元、.NET Framework 4.8，壓縮期間需關閉遊戲。

**注意：** 本工具會改寫遊戲 PAK，開始前請勾選備份，風險自負。

## 建置

需要 Windows 與 PowerShell（使用系統的 .NET Framework 4.8 `csc.exe`）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Ui
```

原始碼在 `src/`、介面語言在 `i18n/`、UnrealPak 工具鏈在 `tools/unrealpak/`。輸出：`build\S44_PakCompressor_v1.0.0.exe`（另有 CLI 版）。可用 `-Out <路徑>` 指定輸出。

## 運作方式

1. UnrealPak 將 `pakchunk*.pak` 解包到遊戲磁碟的 `.s44c` 工作目錄
2. 以 Zlib（64 KB 區塊）重新打包；只有變小時才替換
3. 有開啟備份時，原檔移到 `Paks\_original_uncompressed`
4. 成功後清除工作檔；中斷時保留以供續跑
5. 「還原」會把備份移回原處並清除備份目錄

## 授權

專案程式碼採用 [MIT](LICENSE)。`tools/unrealpak/` 內的 UnrealPak 及其 DLL 來自 Unreal Engine 4 工具鏈，版權屬 Epic Games 及其授權方，不適用本專案的 MIT 授權；詳見 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。本專案不是 Squad 44 官方工具。
