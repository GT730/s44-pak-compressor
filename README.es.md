# S44 Pak Compressor

**Idiomas:** [简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md) · [Polski](README.pl.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

Compresor de PAK del cliente de Squad 44: recomprime `Paks\pakchunk*.pak` con Zlib para liberar espacio, con restauración en un clic. No cambia la configuración del juego ni instala localización.

> **Una pasada completa libera unos 46 GB. El juego sigue leyendo los PAK comprimidos con normalidad, prácticamente sin impacto en el juego.**

![S44 Pak Compressor](docs/screenshot-es.png)

## Funciones

- Detecta Squad 44 automáticamente desde las bibliotecas de Steam; selector manual: raíz del juego / PostScriptum / Content / Paks
- Copia de seguridad opcional de los PAK originales en `Paks\_original_uncompressed`
- Restauración con un clic
- Progreso, registro y estimación de espacio; cancelar y reanudar
- Solo procesa `pakchunk*.pak`; omite PAK inseguros, cifrados o ya comprimidos
- 12 idiomas de interfaz: 简体中文, 繁體中文, English, Deutsch, Français, Español, Italiano, Português (Brasil), Русский, Polski, 日本語, 한국어
- Tema claro/oscuro automático, bordes redondeados de Windows 11, escala DPI
- CLI: `/mode=compress`, `/mode=compressrestore`, `/mode=selftest`

## Descarga

[Release v1.0.0](https://github.com/GT730/s44-pak-compressor/releases/tag/v1.0.0) — `S44_PakCompressor_v1.0.0.exe` / ZIP.

[English full manual](docs/README.en.txt)

**Requisitos:** Windows 10 1903+ / Windows 11 de 64 bits, .NET Framework 4.8, juego cerrado durante la compresión.

**Aviso:** la herramienta reescribe los PAK del juego. Activa la copia de seguridad; úsala bajo tu responsabilidad.

## Compilación

Windows + PowerShell (usa `csc.exe` de .NET Framework 4.8):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Ui
```

Código en `src/`, idiomas en `i18n/`, herramientas UnrealPak en `tools/unrealpak/`. Salida: `build\S44_PakCompressor_v1.0.0.exe` (y CLI). Usa `-Out <ruta>` para otra ruta.

## Cómo funciona

1. UnrealPak extrae un `pakchunk*.pak` a la carpeta de trabajo `.s44c` de la unidad del juego
2. Se reempaqueta con Zlib (bloques de 64 KB); solo se reemplaza si queda más pequeño
3. Con copia activada, el original se mueve a `Paks\_original_uncompressed`
4. Los temporales se eliminan tras el éxito; se conservan para reanudar tras una interrupción
5. «Restaurar» devuelve las copias y borra la carpeta

## Licencia

Código bajo [MIT](LICENSE). UnrealPak y sus DLL en `tools/unrealpak/` son de la cadena de UE4 y no están cubiertos por MIT; ver [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Herramienta no oficial.
