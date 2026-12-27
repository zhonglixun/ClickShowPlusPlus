<h1 align="center">ClickShow++ — Effets de clic et mise en évidence du pointeur sous Windows</h1>
<p align="center"><strong>En vidéo ou en partage d’écran, une onde signale le clic, un anneau suit le pointeur pendant le glissement et une flèche indique le sens du défilement.</strong></p>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++ : un anneau bleu suit le pointeur pendant le glisser et s’élargit au relâchement"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | **Français** | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

[Télécharger pour Windows x64](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Notes de version](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Signaler un problème](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## Téléchargement et installation

Windows 10 (version 1809 ou ultérieure) ou Windows 11, sur PC x64. **Pour commencer, choisissez l’installateur de la version complète.** Il inclut .NET. Pour la version portable, décompressez le ZIP et lancez `ClickShow.exe`. Les deux utilisent `%APPDATA%\ClickShow\setting.json`.

| Version stable 3.2.0 | Installateur | Portable |
| --- | --- | --- |
| Complète · .NET inclus | [64,0 Mo](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0.exe) | [63,5 Mo](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0.zip) |
| Lite · nécessite [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) | [2,4 Mo](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShow-Setup-3.2.0-lite.exe) | [462 Ko](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.2.0/ClickShowPlusPlus-Portable-3.2.0-lite.zip) |

## Premiers pas

1. **Ouvrez les paramètres.** Pour une première installation, un guide vous propose quatre étapes : Classique ou Lueur, thème et couleur d’accentuation de l’interface, taille et rythme des ondes, puis effets facultatifs. Passez le guide pour utiliser les réglages recommandés. Pour le reprendre : **Général → Configuration → Relancer le guide de configuration**.
2. **Essayez les couleurs.** Dans **Apparence**, survolez l’une des huit palettes pour voir les ondes des cinq boutons. Cliquez pour l’appliquer. Dans l’aperçu du haut, essayez un clic, un glisser-déposer et un tour de molette.
3. **Fermez les paramètres.** Les effets restent actifs. Un clic droit sur l’icône ClickShow++ de la zone de notification permet de rouvrir les paramètres ou de quitter l’application.

## Les effets de souris en action

<table>
<tr>
<td width="50%" valign="top"><img src="docs/demo/clicks.gif" alt="Ondes de couleurs différentes pour les cinq boutons de la souris" width="100%"><br><strong>Cinq boutons, cinq couleurs</strong><br>Attribuez une couleur à chaque bouton : gauche, central, droit et latéraux X1 et X2. Le public voit tout de suite lequel vous utilisez.</td>
<td width="50%" valign="top"><img src="docs/demo/hold.gif" alt="L’anneau suit le pointeur pendant le glissement et s’élargit au relâchement" width="100%"><br><strong>Clic maintenu et glissement</strong><br>Quand vous déplacez rapidement une fenêtre, l’anneau suit le pointeur de plus près et s’élargit là où vous relâchez le bouton. Vous pouvez désactiver l’inertie ou masquer l’anneau pendant la sélection de texte.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="docs/demo/scroll.gif" alt="Des indicateurs de défilement apparaissent au-dessus et au-dessous du pointeur" width="100%"><br><strong>Sens du défilement</strong><br>Choisissez « Poussée douce » ou « Double arc ». Réglez séparément le point de départ des flèches vers le haut et vers le bas. La distance parcourue est commune.</td>
<td width="50%" valign="top"><img src="docs/demo/hover.gif" alt="Un marqueur coloré suit le pointeur" width="100%"><br><strong>Repère du pointeur</strong><br>Optez pour un disque ou un cercle, puis adaptez la taille, la couleur et la lueur au fond de l’écran.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="Un pointeur lancé rapidement se fond dans une traînée lumineuse puis redevient le curseur d’origine à l’arrêt" width="100%"><br><strong>Traînée à grande vitesse</strong><br>Un mouvement rapide laisse une trace lumineuse. Avec la transformation du pointeur, celui-ci se fond dans la traînée et reprend sa forme à l’arrêt.</td>
</tr>
</table>

> Les six GIF utilisent le moteur de rendu natif de ClickShow++ 3.2.0. Les trajectoires sont définies par script et les fonds sont illustratifs. Pour retrouver le rythme des ondes des cinq boutons : taille **150**, durée **550 ms**, **Décélération (naturelle)**. **La traînée est désactivée par défaut.**

## Réglages utiles

Dans les paramètres, appuyez sur <kbd>Ctrl+F</kbd> et cherchez « défilement ». Sélectionnez un résultat avec ↑ ou ↓, puis appuyez sur <kbd>Entrée</kbd> pour accéder au réglage. Il s’affiche brièvement en surbrillance.

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-fr-FR.png"><img src="docs/demo/settings-light-fr-FR.png" width="100%" alt="Paramètres d’apparence des effets de souris dans ClickShow++"></picture>

> La capture montre le fond uni de la fenêtre inactive. Sur un PC Windows 11 compatible, si les effets de transparence sont activés, Mica reprend les couleurs du papier peint dans la fenêtre active.

- **Profils clair et sombre.** Dans **Profils → Suivre le système**, choisissez **Profil clair** ou **Profil sombre** pour modifier les couleurs des boutons sans changer le thème de Windows. Le style Classique ou Lueur est commun aux deux profils. Les réglages des ondes et les effets activés ou désactivés dans le guide s’appliquent aussi aux deux.
- **Aperçu des couleurs.** Les échantillons reflètent le style choisi. Le sélecteur garde les couleurs validées dans « Utilisées récemment » jusqu’à la fermeture de l’application. Les menus de défilement et de traînée affichent les couleurs et permettent de suivre celle du bouton gauche.
- **Réinitialisation ciblée.** Cliquez sur le repère de valeur par défaut d’un curseur pour rétablir une valeur, ou réinitialisez une seule carte. Après un import ou une réinitialisation complète, vous avez 10 secondes pour cliquer sur **Annuler**.
- **Boutons latéraux.** Sur le schéma, X2 est en haut et X1 en bas. Si les couleurs des ondes sont inversées, permutez X1 et X2. Si le pilote a réaffecté un bouton, enregistrez le bouton ou le raccourci et créez une règle par application.
- **Exceptions en plein écran.** Masquez les effets en plein écran, même sans bordure, ou dans certaines applications. Ajoutez votre logiciel de présentation aux exceptions pour que les effets restent visibles.
- **Notifications sur le bureau.** Dans **Général**, activez ou désactivez les alertes de mise à jour, de bouton latéral non attribué et d’erreur. Elles ne s’affichent pas en plein écran ni lorsque Windows bloque les notifications. Les messages dans les paramètres restent visibles.

<details>
<summary>Compiler depuis les sources</summary>

Windows · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
dotnet test ClickShow.sln -c Release
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Compilez `installer/ClickShow.iss` avec Inno Setup pour créer l’installateur.

</details>

---

Ce projet reprend [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow) sous [licence MIT](LICENSE). Le mouvement de la traînée et son rendu par champs de distance s’inspirent de [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor). [Licence MIT et droits d’auteur des tiers](ClickShow/THIRD-PARTY-NOTICES.txt)
