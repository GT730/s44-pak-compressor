# S44 Pak Compressor

**언어:** [简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md) · [Polski](README.pl.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

Squad 44 클라이언트 PAK 압축 도구: `Paks\pakchunk*.pak` 파일을 Zlib로 다시 압축해 디스크 공간을 절약하고, 언제든 복원할 수 있습니다. 게임 설정을 바꾸거나 한글 패치를 설치하지 않습니다.

> **전체 압축으로 약 46GB를 절약할 수 있으며, 압축된 PAK은 게임에서 정상적으로 읽히며 게임 실행에 거의 영향을 주지 않습니다.**

![S44 Pak Compressor](docs/screenshot-ko.png)

## 기능

- Steam 라이브러리에서 Squad 44 자동 감지; 수동 선택 가능(게임 루트 / PostScriptum / Content / Paks)
- 원본 PAK를 `Paks\_original_uncompressed`로 백업하는 옵션
- 클릭 한 번으로 원본 복원
- 진행률, 로그, 여유 공간 예상; 취소 및 이어서 실행
- `pakchunk*.pak`만 처리하며 안전하지 않거나 암호화된 PAK, 이미 압축된 PAK는 건너뜀
- UI 12개 언어: 简体中文, 繁體中文, English, Deutsch, Français, Español, Italiano, Português (Brasil), Русский, Polski, 日本語, 한국어
- 다크/라이트 테마 자동 전환, Windows 11 둥근 모서리, DPI 스케일링
- CLI: `/mode=compress`, `/mode=compressrestore`, `/mode=selftest`

## 다운로드

[Release v1.0.0](https://github.com/GT730/s44-pak-compressor/releases/tag/v1.0.0) — `S44_PakCompressor_v1.0.0.exe` / ZIP.

[English full manual](docs/README.en.txt)

**요구 사항:** Windows 10 1903 이상 / Windows 11 64비트, .NET Framework 4.8, 압축 중 게임을 종료해야 합니다.

**주의:** 게임 PAK를 다시 쓰는 도구입니다. 시작 전에 백업을 켜고, 사용에 따른 책임은 사용자에게 있습니다.

## 빌드

Windows + PowerShell (.NET Framework 4.8의 `csc.exe` 사용):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Ui
```

소스는 `src/`, UI 언어는 `i18n/`, UnrealPak 도구는 `tools/unrealpak/`에 있습니다. 결과물: `build\S44_PakCompressor_v1.0.0.exe` 및 CLI. `-Out <경로>`로 출력 위치 지정 가능.

## 동작 방식

1. UnrealPak이 `pakchunk*.pak`을 게임 드라이브의 `.s44c` 작업 폴더에 풉니다
2. Zlib(64KB 블록)로 다시 압축하며, 크기가 줄어든 경우에만 교체
3. 백업을 켜면 원본은 `Paks\_original_uncompressed`로 이동
4. 성공 후 작업 파일 삭제; 중단 시 이어서 하기 위해 유지
5. “복원”은 백업을 되돌리고 백업 폴더를 삭제

## 라이선스

코드는 [MIT](LICENSE)입니다. `tools/unrealpak/`의 UnrealPak과 DLL은 Unreal Engine 4 도구 체인에서 온 것이며 MIT 대상이 아닙니다. [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) 참고. 비공식 도구입니다.
