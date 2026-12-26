S44 Pak Compressor v1.0.0 - Read Me
By GT730
================================================================

1. What it is
----------------------------------------------------------------
S44 Pak Compressor recompresses the Squad 44 client's pakchunk*.pak
files with Zlib to reclaim disk space. It only touches game resource
paks: it does not install localization, does not edit game config,
and does not modify the game executable.

Compressed paks are still read normally by the game. A one-click
restore puts the original paks back.

A full compression run frees about 46 GB of disk space. The compressed
paks are still read normally by the game, with virtually no impact on gameplay.

2. Requirements
----------------------------------------------------------------
- Windows 10 1903 or newer / Windows 11, 64-bit
- .NET Framework 4.8 (included in Windows 10 1903+ and Windows 11)
- Squad 44 installed and launched at least once
- The game must be closed while compressing

3. Quick start
----------------------------------------------------------------
1) Run S44_PakCompressor_v1.0.0.exe
2) The tool auto-detects Squad 44 from your Steam libraries.
   If it fails, click "Choose folder" and pick any level:
   game root / PostScriptum / Content / Paks
3) Tick "Back up original paks" (recommended)
4) Click "Start compression", review the disk-space estimate, confirm
5) Watch the progress bar and log. You can click "Cancel" at any time:
   finished paks are kept and the next run resumes from there
6) After it finishes, launch the game once to confirm everything works

4. Languages
----------------------------------------------------------------
On first launch the UI follows the Windows display language. Use the
language selector in the title bar to switch manually; the choice is
remembered.

Supported: Simplified Chinese, Traditional Chinese, English, German,
French, Spanish, Italian, Portuguese (Brazil), Russian, Polish,
Japanese, Korean.

Log lines and dialogs switch together with the UI.

5. Backup and restore
----------------------------------------------------------------
- With backup enabled, original paks are moved to
  Paks\_original_uncompressed before replacement
- "Restore" moves them back and removes the backup folder when done
- Without backup, the only recovery path is Steam > Verify integrity
  of game files

6. Disk space
----------------------------------------------------------------
- Peak extra space is roughly (largest pak x 1.45) + backup size
- The work folder is <game drive>\.s44c; extraction caches can be
  tens of GB, are removed after a successful pak, and are reused for
  resume after an interruption
- The tool warns you before starting if free space is insufficient

7. Long paths
----------------------------------------------------------------
Paks containing paths longer than 260 characters need Windows long
path support, otherwise those paks are skipped. Enable it from an
administrator Command Prompt, then reboot:

  reg add "HKLM\SYSTEM\CurrentControlSet\Control\FileSystem" /v LongPathsEnabled /t REG_DWORD /d 1 /f

8. Command line (optional)
----------------------------------------------------------------
  S44_PakCompressor_v1.0.0.exe /mode=compress [/dir=<folder>] [/jobs=2] [/backup=0|1]
  S44_PakCompressor_v1.0.0.exe /mode=compressrestore [/dir=<folder>]
  S44_PakCompressor_v1.0.0.exe /mode=selftest

Exit codes:
  0 success / 1 some paks failed / 2 bad arguments /
  3 game folder not found / 4 game is running / 5 toolchain error

9. FAQ
----------------------------------------------------------------
Q: Antivirus flags the exe.
A: The tool is unsigned and extracts UnrealPak then rewrites paks,
   which triggers heuristics. Add an exclusion if you trust it, or
   restore with Steam instead.

Q: "Game is running" is shown.
A: Close the game completely, including background processes.

Q: Some paks are skipped.
A: They may already be compressed, encrypted, base/font/localization
   paks (pakchunk0 / 600optional / 998 / 999), or contain long paths.

Q: Writing fails.
A: If the Steam library is under Program Files, right-click the exe
   and choose "Run as administrator".

Q: I want to recompress.
A: Use "Restore" first, then start again.

10. Uninstall and cleanup
----------------------------------------------------------------
- No registry writes, no services, no installer: delete the exe to
  uninstall
- Safe to delete: <game drive>\.s44c (work folder),
  s44packc.log next to the exe
- Do NOT delete: Paks\_original_uncompressed (needed by Restore)

11. Checksum
----------------------------------------------------------------
File:   S44_PakCompressor_v1.0.0.exe
Size:   9,351,468 bytes
SHA256: 98B8C16B8D157461BBEC38DDA3DAB2E0CFCF60009F119FF04326126C150A3E5F

12. Disclaimer
----------------------------------------------------------------
- Compression rewrites game paks; back up first and use at your own risk
- The bundled UnrealPak comes from the Unreal Engine 4 toolchain and is
  used only for compression and verification
- The build is not code-signed; SmartScreen may warn on first run


================================================================
简体中文（简要）
================================================================
S44 仓库压缩器 v1.0.0 用 Zlib 重压 Squad 44 客户端的 pakchunk*.pak，
只压缩游戏资源包，不装汉化、不改游戏配置。

要求：Windows 10 1903+ / 11 64 位，.NET Framework 4.8，游戏已安装且
至少运行过一次；压缩时关闭游戏。

步骤：运行 exe → 确认自动找到的游戏目录（找不到就点「选择目录」）→
勾选「备份原 pak」→ 点「开始压缩」→ 看进度；可随时取消，下次续跑 →
完成后启动一次游戏确认。

语言：首次跟随 Windows，右上角可手动切换并记忆；支持简中、繁中、英、
德、法、西、意、葡(巴西)、俄、波、日、韩。

还原：点「还原压缩」把备份放回；未备份时只能用 Steam 校验恢复。

工作目录 <游戏盘>\.s44c（可删）；备份目录 Paks\_original_uncompressed
（还原前不要删）。

校验：SHA256 98B8C16B8D157461BBEC38DDA3DAB2E0CFCF60009F119FF04326126C150A3E5F

================================================================
Other languages (short)
================================================================
Deutsch: Komprimiert Squad-44-pakchunks per Zlib, um Speicher zu sparen.
Spielordner bestätigen, Backup aktivieren, Start. „Wiederherstellen" setzt
die Originale zurück. Sprache folgt Windows und ist umschaltbar.

Français : Recompresse les pakchunks de Squad 44 (Zlib) pour gagner de la
place. Confirmez le dossier du jeu, activez la sauvegarde, lancez.
« Restaurer » remet les originaux. Langue : suit Windows, commutable.

Español: Recomprime los pakchunks de Squad 44 con Zlib para ahorrar espacio.
Confirma la carpeta del juego, activa la copia y pulsa Iniciar. « Restaurar »
devuelve los originales. El idioma sigue a Windows y se puede cambiar.

Italiano: Ricomprime i pakchunk di Squad 44 con Zlib per risparmiare spazio.
Conferma la cartella del gioco, attiva il backup e avvia. « Ripristina »
rimette gli originali. La lingua segue Windows ed è modificabile.

Português (Brasil): Recomprime os pakchunks do Squad 44 com Zlib para
economizar espaço. Confirme a pasta do jogo, ative o backup e inicie.
« Restaurar » devolve os originais. O idioma segue o Windows e pode ser
alterado.

Русский: Пересжимает pakchunk-файлы Squad 44 (Zlib) для экономии места.
Подтвердите папку игры, включите резервную копию и нажмите «Начать».
«Восстановить» вернёт оригиналы. Язык следует за Windows и переключается.

Polski: Rekompresuje pakchunki Squad 44 (Zlib), aby zaoszczędzić miejsce.
Potwierdź folder gry, włącz kopię zapasową i uruchom. „Przywróć" przywraca
oryginały. Język zależy od Windows i można go zmienić.

日本語: Squad 44 の pakchunk を Zlib で再圧縮して容量を節約します。ゲーム
フォルダを確認し、バックアップを有効にして開始。「復元」で元に戻せます。
言語は Windows に従い、手動切り替えも可能です。

한국어: Squad 44의 pakchunk를 Zlib으로 다시 압축해 공간을 절약합니다.
게임 폴더를 확인하고 백업을 켠 뒤 시작하세요. "복원"으로 원본을 되돌립니다.
언어는 Windows를 따르며 수동 전환도 가능합니다.
