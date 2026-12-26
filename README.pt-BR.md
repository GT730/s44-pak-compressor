# S44 Pak Compressor

**Idiomas:** [简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md) · [Polski](README.pl.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

Compressor de PAK do cliente Squad 44: recomprime `Paks\pakchunk*.pak` com Zlib para liberar espaço, com restauração em um clique. Não altera a configuração do jogo nem instala localização.

> **Uma execução completa libera cerca de 46 GB. Os PAK comprimidos continuam sendo lidos normalmente pelo jogo, praticamente sem impacto no jogo.**

![S44 Pak Compressor](docs/screenshot-pt-BR.png)

## Recursos

- Detecta o Squad 44 automaticamente nas bibliotecas da Steam; seleção manual: raiz do jogo / PostScriptum / Content / Paks
- Backup opcional dos PAK originais em `Paks\_original_uncompressed`
- Restauração com um clique
- Progresso, registro e estimativa de espaço; cancelar e continuar
- Processa apenas `pakchunk*.pak`; ignora PAK inseguros, criptografados ou já comprimidos
- 12 idiomas de interface: 简体中文, 繁體中文, English, Deutsch, Français, Español, Italiano, Português (Brasil), Русский, Polski, 日本語, 한국어
- Tema claro/escuro automático, cantos arredondados do Windows 11, escala DPI
- CLI: `/mode=compress`, `/mode=compressrestore`, `/mode=selftest`

## Download

[Release v1.0.0](https://github.com/GT730/s44-pak-compressor/releases/tag/v1.0.0) — `S44_PakCompressor_v1.0.0.exe` / ZIP.

[English full manual](docs/README.en.txt)

**Requisitos:** Windows 10 1903+ / Windows 11 64 bits, .NET Framework 4.8, jogo fechado durante a compressão.

**Aviso:** a ferramenta regrava os PAK do jogo. Ative o backup; use por sua conta e risco.

## Compilação

Windows + PowerShell (usa o `csc.exe` do .NET Framework 4.8):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Ui
```

Código em `src/`, idiomas em `i18n/`, toolchain UnrealPak em `tools/unrealpak/`. Saída: `build\S44_PakCompressor_v1.0.0.exe` (e CLI). Use `-Out <caminho>` para outro local.

## Como funciona

1. O UnrealPak extrai o `pakchunk*.pak` para a pasta de trabalho `.s44c` na unidade do jogo
2. Recompactação com Zlib (blocos de 64 KB); substitui somente se ficar menor
3. Com backup ativado, o original vai para `Paks\_original_uncompressed`
4. Os arquivos temporários são apagados após o sucesso; mantidos para retomar após uma interrupção
5. “Restaurar” devolve os backups e remove a pasta

## Licença

Código sob [MIT](LICENSE). UnrealPak e suas DLLs em `tools/unrealpak/` são da toolchain UE4 e não estão cobertos pela MIT; veja [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Ferramenta não oficial.
