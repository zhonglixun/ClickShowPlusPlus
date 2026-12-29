<h1 align="center">ClickShow++ — Effets de clic pour Windows</h1>
<p align="center"><img src="docs/demo/motion.gif" width="100%" alt="ClickShow++ : un anneau bleu suit le pointeur pendant le glisser et s’élargit au relâchement"></p>

[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | **Français** | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

[Télécharger pour Windows x64](https://github.com/zhonglixun/ClickShowPlusPlus/releases/latest) · [Notes de version](https://github.com/zhonglixun/ClickShowPlusPlus/releases) · [Signaler un problème](https://github.com/zhonglixun/ClickShowPlusPlus/issues)

## Téléchargement et installation

**Un doute sur le fichier à choisir ? Prenez l’installateur de la version complète.** Il inclut .NET. Si [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0) est déjà installé, Lite prend moins de place et offre les mêmes fonctions.

| 3.4.0 · Windows x64 | Installateur (.exe) | Portable (.zip) |
| --- | :---: | :---: |
| Complète · .NET inclus | **[64,1 Mo](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0.exe)** | [63,6 Mo](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0.zip) |
| Lite · sans .NET | [2,5 Mo](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShow-Setup-3.4.0-lite.exe) | [555 Ko](https://github.com/zhonglixun/ClickShowPlusPlus/releases/download/v3.4.0/ClickShowPlusPlus-Portable-3.4.0-lite.zip) |

- **L’installateur de Lite** vérifie la présence du runtime. S’il ne le trouve pas, cliquez sur **Oui** pour ouvrir la page de téléchargement. Installez le runtime, puis relancez l’installateur de Lite.
- **Version portable :** décompressez le ZIP et lancez `ClickShow.exe`. Les deux versions partagent le même fichier de réglages : `%APPDATA%\ClickShow\setting.json`.

Windows 10 (version 1809 ou ultérieure) ou Windows 11, sur PC x64.

## Premiers pas

1. **Choisissez vos effets.** Au premier démarrage, le guide propose quatre étapes : style (Classique ou Lueur), couleurs de l’interface, taille et rythme des ondes, puis effets facultatifs. Pour le reprendre, ouvrez **Général → Configuration → Relancer le guide de configuration**.
2. **Essayez les couleurs.** Dans **Apparence**, survolez l’une des huit palettes pour voir les ondes des cinq boutons. Cliquez pour l’appliquer. Dans l’aperçu du haut, essayez un clic, un glisser-déposer et un tour de molette.
3. **Fermez les paramètres.** Les effets restent actifs. Un clic droit sur l’icône ClickShow++ de la zone de notification permet de rouvrir les paramètres ou de quitter l’application.

> [!TIP]
> Je vous conseille de suivre le guide une première fois plutôt que d’accepter directement les réglages recommandés. La taille d’onde de **150** vient du ClickShow d’origine. Choisissez une taille et une vitesse qui vous conviennent, puis ajustez le reste plus tard.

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
<td width="50%" valign="top"><img src="docs/demo/focus.gif" alt="Un halo argenté se resserre autour du pointeur, le suit brièvement, puis s’élargit" width="100%"><br><strong>Halo du pointeur (désactivé par défaut)</strong><br>Activez cette option dans « Scènes », puis appuyez deux fois sur la touche Ctrl de gauche. Un halo argenté suit le pointeur. Il s’élargit et se dissipe au clic ou après 6 secondes d’immobilité.</td>
<td width="50%" valign="top"><img src="docs/demo/double-click.gif" alt="Fusion · Éclosion · Lentille" width="100%"><br><strong>Écho du double clic (désactivé par défaut)</strong><br>Choisissez l’effet du second clic dans « Apparence → Onde de clic ». De gauche à droite : Fusion, Éclosion et Lentille.</td>
</tr>
<tr>
<td colspan="2" valign="top"><img src="docs/demo/trail.gif" alt="Un pointeur lancé rapidement se fond dans une traînée lumineuse puis redevient le curseur d’origine à l’arrêt" width="100%"><br><strong>Traînée à grande vitesse (désactivée par défaut)</strong><br>Un mouvement rapide laisse une trace lumineuse. Avec la transformation du pointeur, celui-ci se fond dans la traînée et reprend sa forme à l’arrêt.</td>
</tr>
</table>

> Pour retrouver le rythme des clics de la démo, choisissez **Lueur**, une taille de **150**, une durée de **550 ms** et **Décélération (naturelle)**.
>
> ClickShow++ a généré ces GIF à partir de mouvements et de clics programmés. Les trajectoires et les arrière-plans sont donnés à titre d’exemple.

Sur un grand écran, essayez « Assombrir tout l’écran » (désactivé par défaut). Seul l’écran où se trouve le pointeur s’assombrit, sauf à l’intérieur du halo.

Pour activer le halo du pointeur, vous pouvez aussi appuyer deux fois sur la touche Ctrl de droite, secouer la souris ou définir un raccourci. Ces quatre modes d’activation s’inspirent de [Find My Mouse de Microsoft PowerToys](https://learn.microsoft.com/fr-fr/windows/powertoys/mouse-utilities#find-my-mouse).

> [!WARNING]
> Si PowerToys utilise le même geste, les deux halos risquent d’apparaître ensemble. Choisissez des gestes différents ou activez la localisation du pointeur dans une seule application.

## Réglages utiles

Dans les paramètres, lancez la recherche avec <kbd>Ctrl+F</kbd> ou <kbd>/</kbd>. Choisissez un résultat pour accéder au réglage, qui s’affiche brièvement en surbrillance.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/demo/settings-dark-fr-FR.png">
  <img src="docs/demo/settings-light-fr-FR.png" width="100%" alt="Paramètres d’apparence des effets de souris dans ClickShow++">
</picture>

> La capture montre le fond uni de la fenêtre inactive. Sur un PC Windows 11 compatible, si les effets de transparence sont activés, Mica reprend les couleurs du papier peint dans la fenêtre active.

- **Montrez vos gestes.** Par défaut, <kbd>Ctrl+Alt+2</kbd> active le **Mode présentation**. Le bouton utilisé, les doubles clics, les glissements et le sens du défilement s’affichent près du pointeur. Répétez le raccourci pour retrouver l’apparence habituelle.
- **Gardez les effets pour vous.** Dans « Scènes », désactivez « Afficher les effets dans les captures et les enregistrements d’écran ». Les effets restent visibles, mais les applications compatibles ne les capturent pas. Windows 10 version 2004 ou ultérieure est requis.
- **Mettez les effets en pause.** Par défaut, <kbd>Ctrl+Alt+1</kbd> active ou désactive tous les effets. Pour une reprise automatique, choisissez 10 ou 30 minutes dans **Scènes → Silence temporaire**.
- **Sur l’écran de présentation uniquement.** Si vous avez plusieurs écrans, sélectionnez ceux qui vous intéressent dans **Scènes → Écrans avec effets**. Vous pouvez aussi enregistrer une apparence par application.
- **Un repère plus discret.** Le **Point adaptatif** apparaît au mouvement, s’estompe à l’arrêt et laisse place à l’onde lors du clic.
- **Profils clair et sombre.** Dans **Profils → Suivre le système**, choisissez **Profil clair** ou **Profil sombre** pour modifier les couleurs des boutons sans changer le thème de Windows. Le style Classique ou Lueur est commun aux deux profils. Les réglages des ondes et les effets activés ou désactivés dans le guide s’appliquent aussi aux deux.
- **Aperçu des couleurs.** Les échantillons reflètent le style choisi. Le sélecteur garde les couleurs validées dans « Utilisées récemment » jusqu’à la fermeture de l’application. Les menus de défilement et de traînée affichent les couleurs et permettent de suivre celle du bouton gauche.
- **Réinitialisation ciblée.** Cliquez sur le repère de valeur par défaut d’un curseur pour rétablir une valeur, ou réinitialisez une seule carte. Après un import ou une réinitialisation complète, vous avez 10 secondes pour cliquer sur **Annuler**.
- **Boutons latéraux.** Sur le schéma, X2 est en haut et X1 en bas. Si les couleurs des ondes sont inversées, permutez X1 et X2. Si le pilote a réaffecté un bouton, enregistrez le bouton ou le raccourci et créez une règle par application.
- **Exceptions en plein écran.** Masquez les effets en plein écran, même sans bordure, ou dans certaines applications. Ajoutez votre logiciel de présentation aux exceptions pour que les effets restent visibles.
- **Notifications sur le bureau.** Dans **Général**, activez ou désactivez les alertes de mise à jour, de bouton latéral non attribué et d’erreur. Elles ne s’affichent pas en plein écran ni lorsque Windows bloque les notifications. Les messages dans les paramètres restent visibles.
- **Diagnostiquer un ralentissement.** Dans « Général → Diagnostic », activez « Diagnostic détaillé », reproduisez le problème puis exportez le rapport. La collecte dure au maximum 5 minutes. Le rapport reste sur votre appareil, sans envoi automatique.

<details>
<summary>Compiler depuis les sources</summary>

Windows · PowerShell 7.4+ · .NET 8 SDK · [Inno Setup 6](https://jrsoftware.org/isinfo.php)

```powershell
pwsh -NoProfile -File ./tools/build-windows.ps1
```

Une fois les tests réussis, les installateurs, les archives ZIP portables et les sommes de contrôle des éditions complète et Lite se trouvent dans `release-assets/windows-*/packages/`. La commande ne signe et ne publie aucun fichier.

</details>

---

[Confidentialité](docs/privacy.md#english) (English / 中文)

Ce projet reprend [cuiliang/ClickShow](https://github.com/cuiliang/ClickShow) sous [licence MIT](LICENSE). Le mouvement de la traînée et son rendu par champs de distance s’inspirent de [lyfiiu/FluidCursor](https://github.com/lyfiiu/FluidCursor). [Licence MIT et droits d’auteur des tiers](ClickShow/THIRD-PARTY-NOTICES.txt)
