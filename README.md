# S44 Pak Compressor

**语言：** [简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md) · [Polski](README.pl.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

Squad 44 客户端 PAK 压缩工具：把 `Paks\pakchunk*.pak` 用 Zlib 重新压缩，释放磁盘空间；支持随时还原，不改游戏配置、不装汉化。

> **全量压缩可释放约 46 GB 空间；压缩后的 PAK 仍由游戏正常读取，对游戏运行几乎没有影响。**

![S44 Pak Compressor 中文界面](docs/screenshot-zh-Hans.png)

## 功能

- 自动定位 Steam 库里的 Squad 44，支持手动选择目录
- 压缩前可选备份原 PAK（移到 `Paks\_original_uncompressed`）
- 一键还原原包、清理备份
- 实时进度、日志、磁盘空间预估、可取消并续跑
- 仅处理 `pakchunk*.pak`；跳过不可安全处理的包
- 12 种语言：简体中文、繁體中文、English、Deutsch、Français、Español、Italiano、Português (Brasil)、Русский、Polski、日本語、한국어
- 深色 / 浅色主题自适应，Windows 11 圆角与 DPI 适配
- 命令行模式：`/mode=compress`、`/mode=compressrestore`、`/mode=selftest`

## 下载

[Release v1.0.0](https://github.com/GT730/s44-pak-compressor/releases/tag/v1.0.0) — `S44_PakCompressor_v1.0.0.exe` 或 ZIP 包。

完整说明：[中文](docs/使用说明.txt) · [English](docs/README.en.txt)

**要求：** Windows 10 1903+ / Windows 11 64 位，.NET Framework 4.8，压缩时关闭游戏。

**注意：** 本工具会改写游戏 PAK。开始前请勾选备份；风险自负。

## 构建

需要 Windows 和 PowerShell（使用系统的 .NET Framework 4.8 `csc.exe`）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Ui
```

源码在 `src/`，界面语言在 `i18n/`，UnrealPak 工具链在 `tools/unrealpak/`。产物：`build\S44_PakCompressor_v1.0.0.exe`（以及 CLI 版）。可用 `-Out <路径>` 指定输出。

## 工作原理

1. 用 UnrealPak 解包 `pakchunk*.pak` 到该游戏盘符下的 `.s44c` 工作目录
2. 用 Zlib（64 KB 块）重新打包，比较体积；变小才替换
3. 原包移到 `Paks\_original_uncompressed`（开启备份时）
4. 压缩成功后清理工作目录；中断时保留以便续跑
5. “还原压缩”把备份移回原处并清理备份目录

## 许可

项目代码以 [MIT](LICENSE) 发布。`tools/unrealpak/` 内的 UnrealPak 及其 DLL 来自 Unreal Engine 4 工具链，版权归 Epic Games 及其许可方，不适用本仓库 MIT 许可；详见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。本项目不是 Squad 44 官方工具。
