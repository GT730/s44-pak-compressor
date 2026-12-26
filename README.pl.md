# S44 Pak Compressor

**Języki:** [简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md) · [Polski](README.pl.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

Kompresor PAK dla klienta Squad 44: ponownie kompresuje `Paks\pakchunk*.pak` przez Zlib, aby zwolnić miejsce, z przywracaniem jednym kliknięciem. Nie zmienia konfiguracji gry ani nie instaluje tłumaczenia.

> **Pełny przebieg zwalnia około 46 GB. Skompresowane PAK są nadal normalnie czytane przez grę i praktycznie nie wpływają na rozgrywkę.**

![S44 Pak Compressor](docs/screenshot-pl.png)

## Funkcje

- Automatycznie wyszukuje Squad 44 w bibliotekach Steam; ręczny wybór: katalog gry / PostScriptum / Content / Paks
- Opcjonalna kopia oryginalnych PAK w `Paks\_original_uncompressed`
- Przywracanie jednym kliknięciem
- Postęp, dziennik, szacowanie miejsca; anulowanie i wznawianie
- Przetwarza tylko `pakchunk*.pak`; niebezpieczne, zaszyfrowane lub już skompresowane PAK są pomijane
- 12 języków interfejsu: 简体中文, 繁體中文, English, Deutsch, Français, Español, Italiano, Português (Brasil), Русский, Polski, 日本語, 한국어
- Automatyczny motyw jasny/ciemny, zaokrąglenia Windows 11, skalowanie DPI
- CLI: `/mode=compress`, `/mode=compressrestore`, `/mode=selftest`

## Pobierz

[Release v1.0.0](https://github.com/GT730/s44-pak-compressor/releases/tag/v1.0.0) — `S44_PakCompressor_v1.0.0.exe` / ZIP.

[English full manual](docs/README.en.txt)

**Wymagania:** Windows 10 1903+ / Windows 11 64 bity, .NET Framework 4.8, gra zamknięta podczas kompresji.

**Uwaga:** narzędzie nadpisuje PAK gry. Włącz kopię zapasową; używasz na własną odpowiedzialność.

## Kompilacja

Windows + PowerShell (używa `csc.exe` z .NET Framework 4.8):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Ui
```

Źródła w `src/`, języki w `i18n/`, narzędzia UnrealPak w `tools/unrealpak/`. Wynik: `build\S44_PakCompressor_v1.0.0.exe` (i CLI). Użyj `-Out <ścieżka>` dla innej ścieżki.

## Jak to działa

1. UnrealPak rozpakowuje `pakchunk*.pak` do katalogu roboczego `.s44c` na dysku gry
2. Ponowna kompresja Zlib (bloki 64 KB); podmiana tylko gdy plik jest mniejszy
3. Przy włączonej kopii oryginał trafia do `Paks\_original_uncompressed`
4. Pliki robocze są usuwane po sukcesie; zachowywane do wznowienia po przerwaniu
5. „Przywróć” zwraca kopie i usuwa katalog kopii

## Licencja

Kod na [MIT](LICENSE). UnrealPak i jego DLL w `tools/unrealpak/` pochodzą z narzędzi UE4 i nie są objęte MIT; zobacz [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Narzędzie nieoficjalne.
