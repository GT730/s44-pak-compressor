# S44 Pak Compressor

**Языки:** [简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md) · [Polski](README.pl.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

Компрессор PAK для клиента Squad 44: перепаковывает `Paks\pakchunk*.pak` с Zlib, освобождая место на диске; оригинал можно вернуть одним кликом. Не меняет настройки игры и не устанавливает локализацию.

> **Полный прогон освобождает около 46 ГБ. Сжатые PAK по-прежнему нормально читаются игрой — влияние на игру практически отсутствует.**

![S44 Pak Compressor](docs/screenshot-ru.png)

## Возможности

- Автопоиск Squad 44 в библиотеках Steam; можно выбрать вручную корень игры / PostScriptum / Content / Paks
- Необязательная резервная копия исходных PAK в `Paks\_original_uncompressed`
- Восстановление одним кликом
- Прогресс, журнал, оценка свободного места; отмена и продолжение
- Обрабатывает только `pakchunk*.pak`; небезопасные, зашифрованные и уже сжатые PAK пропускаются
- 12 языков интерфейса: 简体中文, 繁體中文, English, Deutsch, Français, Español, Italiano, Português (Brasil), Русский, Polski, 日本語, 한국어
- Авто тема светлая/тёмная, скругления Windows 11, масштабирование DPI
- CLI: `/mode=compress`, `/mode=compressrestore`, `/mode=selftest`

## Скачать

[Release v1.0.0](https://github.com/GT730/s44-pak-compressor/releases/tag/v1.0.0) — `S44_PakCompressor_v1.0.0.exe` / ZIP.

[English full manual](docs/README.en.txt)

**Требования:** Windows 10 1903+ / Windows 11 64-бит, .NET Framework 4.8, игра должна быть закрыта.

**Внимание:** программа перезаписывает PAK игры. Включите резервную копию; используйте на свой риск.

## Сборка

Windows + PowerShell (используется `csc.exe` из .NET Framework 4.8):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Ui
```

Исходники в `src/`, языки в `i18n/`, UnrealPak в `tools/unrealpak/`. Результат: `build\S44_PakCompressor_v1.0.0.exe` (и CLI). Для другого пути: `-Out <путь>`.

## Как это работает

1. UnrealPak распаковывает `pakchunk*.pak` в рабочую папку `.s44c` на диске игры
2. Перепаковка Zlib (блоки 64 КБ); замена только если файл стал меньше
3. При включённом бэкапе оригинал переносится в `Paks\_original_uncompressed`
4. Временные файлы удаляются после успеха; при прерывании сохраняются для продолжения
5. «Восстановить» возвращает копии и удаляет папку резервных копий

## Лицензия

Код под [MIT](LICENSE). UnrealPak и его DLL в `tools/unrealpak/` взяты из инструментов UE4 и не покрываются MIT; см. [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Неофициальная утилита.
