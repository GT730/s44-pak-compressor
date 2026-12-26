# S44 Pak Compressor

**言語：** [简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md) · [Polski](README.pl.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

Squad 44 クライアントの PAK 圧縮ツール。`Paks\pakchunk*.pak` を Zlib で再圧縮して容量を節約し、いつでも元に戻せます。ゲーム設定やローカライズは変更しません。

> **全量圧縮で約 46 GB を解放できます。圧縮後の PAK もゲームは通常どおり読み込み、ゲームプレイへの影響はほとんどありません。**

![S44 Pak Compressor](docs/screenshot-ja.png)

## 機能

- Steam ライブラリから Squad 44 を自動検出。手動選択も可（ゲームルート / PostScriptum / Content / Paks）
- 元の PAK を `Paks\_original_uncompressed` にバックアップするか選択可能
- ワンクリックで復元
- 進捗、ログ、空き容量の見積もり。キャンセルと再開に対応
- `pakchunk*.pak` のみ処理。安全でない PAK、暗号化済み、圧縮済みはスキップ
- 12 言語の UI：简体中文、繁體中文、English、Deutsch、Français、Español、Italiano、Português (Brasil)、Русский、Polski、日本語、한국어
- ダーク / ライトの自動テーマ、Windows 11 の角丸、DPI スケーリング
- CLI：`/mode=compress`、`/mode=compressrestore`、`/mode=selftest`

## ダウンロード

[Release v1.0.0](https://github.com/GT730/s44-pak-compressor/releases/tag/v1.0.0) — `S44_PakCompressor_v1.0.0.exe` / ZIP.

[English full manual](docs/README.en.txt)

**動作環境：** Windows 10 1903 以降 / Windows 11 64 ビット、.NET Framework 4.8、圧縮中はゲームを閉じてください。

**注意：** ゲームの PAK を書き換えます。開始前にバックアップを有効にし、自己責任でご使用ください。

## ビルド

Windows + PowerShell（.NET Framework 4.8 の `csc.exe` を使用）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Ui
```

ソースは `src/`、UI 言語は `i18n/`、UnrealPak ツールチェーンは `tools/unrealpak/`。出力は `build\S44_PakCompressor_v1.0.0.exe` と CLI 版です。`-Out <パス>` で出力先を指定できます。

## 仕組み

1. UnrealPak が `pakchunk*.pak` をゲームドライブの `.s44c` 作業フォルダに展開
2. Zlib（64 KB ブロック）で再パックし、小さくなった場合だけ置き換え
3. バックアップ有効なら元の PAK を `Paks\_original_uncompressed` に移動
4. 成功後に作業ファイルを削除。中断時は再開用に保持
5. 「復元」でバックアップを戻し、バックアップフォルダを削除

## ライセンス

コードは [MIT](LICENSE)。`tools/unrealpak/` 内の UnrealPak と DLL は Unreal Engine 4 のツールチェーンのもので MIT の対象外です。[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) を参照してください。非公式ツールです。
