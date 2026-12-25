<h1 align="center">ClickShow++ — Effets de souris pour Windows</h1>
<p align="center"><strong>Retour visuel raffiné pour la souris sous Windows : ondes par bouton, anneaux de maintien, repères de défilement, marqueurs du pointeur et traînée facultative.</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="Démonstration des effets de souris Windows de ClickShow++ : ondes de clic, anneaux de maintien, repères de défilement et marqueurs du pointeur"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | **Français** | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

**ClickShow++** ajoute une touche de couleur à chaque clic, glissement ou défilement sous Windows. Vous gardez votre pointeur habituel.

[Télécharger pour Windows x64](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Notes de version](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Signaler un problème](https://github.com/zhonglixun/ClickShowPlusPlus/issues)


## Les effets en action

> Les GIF sont capturés depuis les effets natifs de la 3.0.1 à vitesse réelle et agrandis uniformément pour rester lisibles ; le fond et le pointeur sont illustratifs. La traînée à grande vitesse est désactivée par défaut et n’est activée que dans sa démonstration.

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="Ondes de couleurs différentes pour les cinq boutons de la souris" width="100%"><br><strong>Cinq boutons, cinq couleurs.</strong> Choisissez une couleur par bouton, basculez tout l’ensemble entre « Lueur » et « Classique » ou partez de l’une des huit palettes.</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="L’anneau suit le pointeur pendant le glissement et s’élargit au relâchement" width="100%"><br><strong>Maintenez le bouton enfoncé et faites glisser.</strong> L’anneau suit le pointeur et pulse doucement, puis s’ouvre selon le style choisi au relâchement. Vous pouvez couper la respiration ou le masquer pendant une sélection de texte.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="Des indicateurs de défilement apparaissent au-dessus et au-dessous du pointeur" width="100%"><br><strong>Sens du défilement.</strong> Choisissez le style sobre « Impulsion » ou « Double arc ». Les indications haut et bas apparaissent au-dessus et au-dessous du pointeur, avec couleur, départ et course réglables.</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="Un marqueur coloré suit le pointeur" width="100%"><br><strong>Gardez le pointeur en vue.</strong> Choisissez séparément le marqueur plein ou creux et son effet lumineux, puis ajustez couleur et taille. Vous pouvez masquer les effets en plein écran ou dans certaines applications.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="Un pointeur lancé rapidement se fond dans une traînée lumineuse puis redevient le curseur d’origine à l’arrêt" width="100%"><br><strong>Traînée à grande vitesse et métamorphose du curseur (facultatif, désactivé par défaut).</strong> Lors d’un mouvement rapide, le pointeur se fond dans une traînée de lumière ; à l’arrêt, votre curseur Windows d’origine réapparaît. Activez-la et réglez-la dans les paramètres. Les algorithmes de mouvement et de traînée s’inspirent de <a href="https://github.com/lyfiiu/FluidCursor">FluidCursor</a> par lyfiiu. <a href="ClickShow/THIRD-PARTY-NOTICES.txt">Licence MIT et droits d’auteur</a></td>
</tr>
</table>

## Personnalisez vos effets

Le profil clair ou sombre s’active selon le thème de Windows. Essayez chaque effet directement dans les paramètres. Une fois la fenêtre fermée, ClickShow++ reste actif dans la zone de notification. Pour quitter l’application, faites un clic droit sur son icône et choisissez « Quitter ».

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-fr-FR.png"><img src="docs/demo/settings-light-fr-FR.png" width="100%" alt="Paramètres d’apparence des effets de souris dans ClickShow++"></picture>

## Installation

Windows 10 à partir de la version 1809 ou Windows 11 · x64. **En cas de doute, choisissez l’installateur.** La version portable se lance après extraction. Les deux partagent le fichier `%APPDATA%\ClickShow\setting.json`.

| Version stable 3.1.0 | Installateur | Portable |
| --- | --- | --- |
| Complète · .NET inclus | [63,9 Mo](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShow-Setup-3.1.0.exe) | [63,5 Mo](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShowPlusPlus-Portable-3.1.0.zip) |
| Lite · nécessite [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) | [2,3 Mo](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShow-Setup-3.1.0-lite.exe) | [403 Ko](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.1.0/ClickShowPlusPlus-Portable-3.1.0-lite.zip) |

<details>
<summary>Compiler depuis les sources</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Compilez `installer/ClickShow.iss` avec Inno Setup pour créer l’installateur.

</details>

Basé sur [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow). ClickShow++ ajoute les retours d’appui long et de défilement, le silence par application, deux profils clair/sombre, des effets « Classique » et « Lueur » interchangeables et une traînée de curseur facultative. [MIT](LICENSE).
