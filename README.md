# S44 Pak Compressor


下载：[Release v1.0.0](https://github.com/GT730/s44-pak-compressor/releases/tag/v1.0.0)
Squad 44 客户端 PAK 压缩工具：把 `Paks\pakchunk*.pak` 用 Zlib 重新压缩，释放磁盘空间；支持随时还原，不改游戏配置、不装汉化。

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

## 使用

双击编译好的 `S44_PakCompressor_v1.0.0.exe`，确认游戏目录 → 勾选备份 → 开始压缩 → 完成后可随时还原。
完整操作、CLI、磁盘空间、长路径、FAQ 见 [中文使用说明](docs/使用说明.txt) 与 [English ReadMe](docs/README.en.txt)。

要求：Windows 10 1903+ / Windows 11 64 位，.NET Framework 4.8，压缩时关闭游戏。**会改写游戏 PAK，请先备份，风险自负。**

## 构建

需要 Windows（使用系统自带的 .NET Framework 4.8 `csc.exe`）和 PowerShell。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Ui
```

- 源码入口：`src/`（WinForms UI + 压缩引擎 + CLI）
- 多语言：`i18n/`
- UnrealPak 工具链：`tools/unrealpak/`（构建时打进 exe 并解压到工作目录）
- 产物：`build\S44_PakCompressor_v1.0.0.exe`，以及无 UI 的 CLI 版 `S44_PakCompressor_cli.exe`
- 也有 `-Out <路径>` 自定义输出

## 工作原理

1. 用 UnrealPak 解包 `pakchunk*.pak` 到该游戏盘符下的 `.s44c` 工作目录
2. 用 Zlib（64 KB 块）重新打包，比较体积；变小才替换
3. 原包移到 `Paks\_original_uncompressed`（开启备份时）
4. 压缩成功后清理工作目录；中断时保留以便续跑
5. “还原压缩”把备份移回原处并清理备份目录

## 目录

```text
src/                 C# 源码（UI / 引擎 / 本地化 / 自动定位）
i18n/                12 个语言文件
tools/unrealpak/     UnrealPak 工具链（UE4）
docs/                使用说明与截图
build.ps1            构建为单文件 exe
```

## 许可

项目代码以 [MIT](LICENSE) 发布。`tools/unrealpak/` 内的 UnrealPak 及其 DLL 来自 Unreal Engine 4 工具链，版权归 Epic Games 及其许可方，不适用本仓库 MIT 许可；详见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。本项目不是 Squad 44 官方工具。
