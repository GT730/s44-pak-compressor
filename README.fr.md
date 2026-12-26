# S44 Pak Compressor

**Langues :** [简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Italiano](README.it.md) · [Português (Brasil)](README.pt-BR.md) · [Русский](README.ru.md) · [Polski](README.pl.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

Compresseur de PAK pour le client Squad 44 : recompresse `Paks\pakchunk*.pak` avec Zlib pour libérer de l’espace, avec restauration en un clic. Ne modifie pas la configuration du jeu ni n’installe de localisation.

> **Une passe complète libère environ 46 GB. Les PAK compressés restent lus normalement par le jeu, sans impact perceptible sur le jeu.**

![S44 Pak Compressor](docs/screenshot-fr.png)

## Fonctionnalités

- Détection automatique de Squad 44 via les bibliothèques Steam ; choix manuel : racine du jeu / PostScriptum / Content / Paks
- Sauvegarde facultative des PAK d’origine dans `Paks\_original_uncompressed`
- Restauration en un clic
- Progression, journal, estimation d’espace ; annulation et reprise
- Ne traite que `pakchunk*.pak` ; les PAK risqués, chiffrés ou déjà compressés sont ignorés
- 12 langues d’interface : 简体中文, 繁體中文, English, Deutsch, Français, Español, Italiano, Português (Brasil), Русский, Polski, 日本語, 한국어
- Thème clair/sombre automatique, coins arrondis Windows 11, mise à l’échelle DPI
- CLI : `/mode=compress`, `/mode=compressrestore`, `/mode=selftest`

## Descarga

[Release v1.0.0](https://github.com/GT730/s44-pak-compressor/releases/tag/v1.0.0) — `S44_PakCompressor_v1.0.0.exe` / ZIP.

[English full manual](docs/README.en.txt)

**Prérequis :** Windows 10 1903+ / Windows 11 64 bits, .NET Framework 4.8, jeu fermé pendant la compression.

**Avertissement :** l’outil réécrit les PAK du jeu. Activez la sauvegarde ; utilisation à vos risques.

## Compilation

Windows + PowerShell (utilise `csc.exe` du .NET Framework 4.8) :

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Ui
```

Sources dans `src/`, langues dans `i18n/`, chaîne d’outils UnrealPak dans `tools/unrealpak/`. Sortie : `build\S44_PakCompressor_v1.0.0.exe` (et CLI). `-Out <chemin>` pour un autre chemin.

## Fonctionnement

1. UnrealPak extrait un `pakchunk*.pak` dans le dossier de travail `.s44c` du disque du jeu
2. Recompactage Zlib (blocs de 64 Ko) ; remplacement uniquement si le fichier est plus petit
3. Avec sauvegarde, l’original va dans `Paks\_original_uncompressed`
4. Les fichiers de travail sont supprimés après succès ; conservés pour la reprise après interruption
5. « Restaurer » remet les sauvegardes et supprime le dossier de sauvegarde

## Licence

Code sous [MIT](LICENSE). UnrealPak et ses DLL dans `tools/unrealpak/` proviennent de la chaîne UE4 et ne sont pas couverts par MIT ; voir [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Outil non officiel.
