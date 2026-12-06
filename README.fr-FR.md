[简体中文](README.md) | [English](README.en-US.md) | [日本語](README.ja-JP.md) | [한국어](README.ko-KR.md) | [Español](README.es-ES.md) | **Français** | [Deutsch](README.de-DE.md) | [Português (Brasil)](README.pt-BR.md) | [Русский](README.ru-RU.md) | [Italiano](README.it-IT.md)

# ClickShow++ 2.7.1

Embellisseur de clics de souris pour Windows. Chaque clic gauche, milieu, droit, X1 et X2 déploie une onde colorée sous le curseur.

![Démo d'ondes](https://user-images.githubusercontent.com/1972649/122925974-f17ead00-d399-11eb-9c57-9b2f14dd5973.gif)

<p align="center">
  <img src="docs/screenshot-settings-light.png" width="49%" alt="Thème clair">
  <img src="docs/screenshot-settings-dark.png" width="49%" alt="Thème sombre">
</p>

> Réécriture moderne de [cuiliang/ClickShow](https://github.com/cuiliang/clickshow) (basée sur 1.4.1). Merci à l'auteur original. Interface et fonctions entièrement réécrites ; Windows 10/11 uniquement.

## Par rapport à l’original

Ce n’est pas un simple relookage. Par rapport à ClickShow 1.4.1, les principales améliorations visibles sont :

- Une interface Windows 11 Fluent Design / Mica complète avec 10 langues ;
- Des couleurs par bouton, des profils clair/sombre, 8 thèmes et un sélecteur Fluent ;
- Un retour d’appui/glissement, 5 courbes de diffusion, une durée réglable et un taux de rafraîchissement adaptatif ;
- Le masquage plein écran et par programme, le point de souris, les bascules de la barre d’état et le démarrage automatique ;
- Les mises à jour intégrées, l’import/export, l’installateur/portable et la prise en charge DPI Per-Monitor V2.

## Fonctions

### Onde de clic
- Couleur et activation indépendantes pour les cinq boutons (gauche/milieu/droit/X1/X2), avec sélecteur de couleur et saisie hexadécimale ;
- **8 thèmes de couleurs prédéfinis** : Classique / Néon nocturne / Bonbon / Océan / Coucher de soleil / Forêt / Baie / Macaron — application en un clic ;


- **Durée de l'animation** réglable de 200 à 600 ms ;
- **Fréquence d'images** : suivre automatiquement l'écran actuel ou verrouiller à 30 / 60 / 90 / 120 fps ;
- **Retour d'appui** : un anneau respirant suit le curseur pendant un appui ou un glissement, puis s'étend au relâchement ;
- **5 styles de diffusion** : linéaire / décélération (naturelle) / fort freinage (eau) / léger rebond / élastique ;
- Aperçu sur double fond : essayez l'effet sur scènes claires et sombres instantanément.

### Retour de défilement
- Affiche la direction près du curseur pendant le défilement, avec réglage des départs haut/bas et de la course commune ;
- Inclut un aperçu ralenti de l'animation réelle pour faciliter le réglage.

### Profils clair et sombre
Les apparences claire et sombre sont enregistrées séparément (taille, couleurs, durée, style) ; elles suivent automatiquement le thème du système ou se figent sur l'un des deux.

### Point de souris
Indicateur circulaire suivant le curseur, taille et couleur réglables, activation indépendante.

### Silence
- **Masquage automatique en plein écran** : aucun effet quand la fenêtre au premier plan remplit l'écran — jeux et vidéos restent propres ;
- **Silence par programme** : ajoutez des programmes (saisie, parcours ou capture du premier plan) pour masquer l'effet pendant qu'ils sont actifs.

### Langue de l'interface
简体中文 / English / 日本語 / 한국어 / Español / Français / Deutsch / Português (Brasil) / Русский / Italiano. Suit la langue du système au premier lancement ; modifiable dans les paramètres.

### Barre d'état système
- Clic gauche sur l'icône pour ouvrir les paramètres ;
- Menu contextuel : ouvrir les paramètres / afficher les ondes / point du curseur / quitter ;
- Les ondes et le point du curseur se coupent instantanément sans modifier leur apparence.

## Configuration requise

Windows 10 1809+ ou Windows 11 (x64). Runtime inclus — **aucune installation de .NET nécessaire**.

## Installation

**Choisir la version** : `ClickShow-Setup-2.7.1.exe` inclut le runtime .NET (~63 Mo) et fonctionne sur tout Windows 10/11 ; `ClickShow-Setup-2.7.1-lite.exe` ne fait que ~2.3 Mo mais **exige .NET 8 Desktop Runtime (x64)**, sinon l'application ne démarre pas (l'installateur le détecte et propose le téléchargement). En cas de doute, prenez la version complète.

Deux versions portables également : `ClickShowPlusPlus-Portable-2.7.1.zip` (complète, ~63 Mo) et `ClickShowPlusPlus-Portable-2.7.1-lite.zip` (Lite, ~0,26 Mo, même prérequis).

1. Téléchargez ClickShow-Setup-2.7.1.exe depuis la page Releases de ce dépôt ;
2. Exécutez l'assistant : chemin d'installation personnalisé pris en charge (la racine d'un lecteur ajoute automatiquement un dossier) ; raccourcis bureau et menu Démarrer en option ;
3. Si une ancienne version est en cours d'exécution, l'installateur demandera de la fermer.

Version portable : téléchargez ClickShowPlusPlus-Portable-2.7.1.zip, décompressez et lancez — sans installation ; les paramètres vivent dans %APPDATA%/ClickShow.

## Mise à niveau depuis 1.x

- Vos anciens paramètres (`Documents/ClickShow.setting`) migrent automatiquement au premier lancement vers `%APPDATA%/ClickShow/setting.json` — couleurs et options conservées ;
- Les profils clair et sombre commencent comme copies identiques ;
- Réinstaller par-dessus conserve tous les réglages et l'entrée de démarrage.

## Compilation

```
dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Programme d'installation : compilez `installer/ClickShow.iss` avec [Inno Setup 6](https://jrsoftware.org/isinfo.php).

## FAQ

- **Pas d'onde en plein écran ?** « Masquage automatique en plein écran » fait son travail — désactivez-le dans les paramètres ;
- **« Mettre l'onde en pause » grisé dans la barre d'état ?** Le hook souris n'a pas pu s'installer (rare) — redémarrez l'application ;
- **Entrée de démarrage cassée après désinstallation ?** Le désinstallateur nettoie automatiquement l'entrée du registre.

## Historique des versions

### 2.7.1 (2026-12)
- Correction de la respiration de l'anneau de maintien qui s'arrêtait après un seul cycle ;
- Taille, trait et opacité de respiration unifiés entre l'aperçu et l'effet réel ; l'anneau retrouve son échelle initiale de 55 % et reste légèrement plus épais ;
- Correction de l'anneau qui ne se redimensionnait pas lors du passage entre des écrans de DPI différents, avec de nouveaux tests DPI et respiration.

### 2.7.0 (2026-12)
- Le runtime d'arrière-plan est séparé de la fenêtre des réglages : le démarrage silencieux dans la zone de notification est plus rapide et consomme moins au repos ;
- Les effets de clic, l'anneau de maintien, le point de souris et l'indication de défilement utilisent désormais des surfaces natives, pour un suivi plus fluide sur les écrans à haute fréquence ;
- Les réglages sont enregistrés de façon atomique avec sauvegarde, et la mise à jour ajoute un délai maximal, une annulation, le choix de l'édition et la vérification SHA-256 ;
- Ajout de tests automatisés, de journaux de diagnostic et d'une gestion globale des exceptions pour améliorer stabilité et maintenance.

### 2.6.2 (2026-12)
- Correction de la fenêtre de réglages entièrement blanche introduite dans la version 2.6.1 ;
- Remplacement du pont WinForms/WPF de la zone de notification par un TaskbarIcon WPF dédié, avec menu Fluent conservé et meilleure fiabilité du premier clic droit, des notifications et du redémarrage de la barre des tâches.

### 2.6.1 (2026-12)
- Les icônes de notification ne se rafraîchissent plus en boucle et ne clignotent plus lorsque le retour de molette est déclenché sur la barre des tâches ou la zone de notification ;
- Le premier clic droit sur l'icône de la zone de notification après un démarrage silencieux répond désormais correctement.

### 2.6.0 (2026-12)
- Ajout d'une couleur d'accent personnalisée en plus des huit préréglages, appliquée immédiatement à toute l'interface ;
- La couleur du retour de molette peut suivre n'importe quel bouton de la souris ou utiliser une couleur personnalisée ;
- Le retour de molette est activé par défaut pour les nouvelles installations, tandis que les configurations existantes conservent leur état ;
- Suivi du pointeur retravaillé pour rester fluide lors des déplacements rapides, sans tremblement, traînée ni indicateur résiduel ;
- Compatibilité d'import/export des configurations et couverture des dix langues améliorées.

### 2.5.0 (2026-12)
- Retour de direction à la molette, avec départs réglables, course commune et aperçu de l'animation réelle ;
- Icônes des applications dans la liste de silence et repères de valeur par défaut sur les curseurs ;
- Barre de défilement statique plus discrète et meilleure adaptation des fenêtres étroites, textes et traductions.

### 2.4.0 (2026-12)
- Notifications de mise à jour proactives via la zone de notification, un indicateur dans la navigation et le menu de la zone de notification ;
- Huit palettes d’accentuation et modes d’interface Système / Clair / Sombre ;
- Ombres et états plus cohérents pour les cartes, contrôles segmentés, interrupteurs, nuances et menus, avec une police système unifiée ;
- Sélecteur de couleur, export horodaté des réglages et cycle de vie de l’anneau de maintien améliorés.

### 2.3.0 (2026-12)
- Retour d’appui/glissement avec respiration optionnelle et masquage lors d’une sélection de texte ;
- Choix Auto / 30 / 60 / 90 / 120 fps avec adaptation à l’écran ;
- Animations de prévisualisation déplacées vers une composition isolée ;
- Correction de la fermeture depuis la barre d’état, de la réouverture mono-instance et des fuites d’abonnements.

### 2.2.0 (2026-11)
- Interface repensée autour de Fluent Design / Mica de Windows 11, avec une surface continue pour barre de titre, navigation et contenu.
- Contrôles segmentés, interrupteurs, curseurs, lignes de couleur, thèmes prédéfinis et menu de la zone de notification redessinés.
- Sélecteur de couleur repensé avec clavier, aperçu de l'opacité et validation des saisies.
- Vérification des 10 langues et des mises en page adaptatives pour supprimer les textes tronqués.
- Prise en charge DPI Per-Monitor V2 et rendu clair/sombre affiné.

### 2.1.8 (2026-11)
- Coins arrondis avec une bordure de 1 px, alignée sur les cartes ;
- La carte « Personnalisé » reflète les cinq couleurs actuelles ;
- Le bouton de mise à jour passe en couleur d'accent uniquement si une version est disponible.

### 2.1.7 (2026-11)
- Icônes de souris complètes avec le bouton concerné en surbrillance ; X1/X2 partagent les deux boutons latéraux gauche ;
- Le point utilise une icône ronde affichant la couleur actuelle ;
- La carte « Personnalisé » reflète les cinq couleurs en direct ;
- Suppression des boutons « Fermer » redondants dans les pages.

### 2.1.6 (2026-11)
- Barre de titre dessinée par l'application : les boutons de fenêtre sont intégrés en haut à droite, l'agrandissement ne laisse plus de bords noirs ;
- Les thèmes prédéfinis deviennent des cartes montrant les cinq couleurs ;
- Icônes de souris pour gauche, milieu, droite, X1, X2 et le point ;
- Sélecteur de couleur refait : carré SV, teinte, alpha, HEX/RGB et nuances.

### 2.1.5 (2026-11)
- Les huit thèmes prédéfinis sont de retour (Forêt, Baie et Macaron avaient disparu lors de la refonte 2.1) ;
- Les champs hexadécimaux se mettent à jour immédiatement après un thème ou un choix de couleur.

### 2.1.4 (2026-11)
- La carte de mise à jour suit immédiatement le changement de langue de l'interface ;
- Le rectangle de focus pointillé est remplacé par un contour arrondi discret.

### 2.1.3 (2026-11)
- Correction du message « échec du téléchargement » après un téléchargement complet (fichier encore ouvert lors de la vérification) ;
- La barre de progression affiche désormais la progression réelle, pourcentage et taille sur une ligne dédiée ;
- Correction de l'analyse de version dans la voie de secours de vérification.

### 2.1.2 (2026-11)
- Corrigé le retard du point de souris lors de déplacements rapides ;
- Corrigé le plantage à l'ouverture du sélecteur de couleur ; le champ hexadécimal n'est plus tronqué ;
- Nouvelles icônes de la barre latérale (apparence, silence, ondes, point) ; celle du point affiche la couleur actuelle en direct.

### 2.1.1 (2026-10)
- Interface entièrement réécrite : paramètres mono-fenêtre, thèmes clair/sombre suivant le système, 10 langues d'interface ;
- Rendu des ondes refait : animation par transformation d'échelle (images pleine fréquence sur écrans à haute fréquence), anticrénelage vectoriel, durée et styles de diffusion réglables ;
- 8 thèmes de couleurs prédéfinis, profils clair et sombre indépendants ;
- Masquage plein écran et silence par programme ;
- Sélecteur de couleur + hexadécimal ; pause depuis la barre d'état ; import/export de configuration ;
- .NET Framework 4.7.2 → .NET 8 (fichier unique autocontenu), programme d'installation Inno Setup.

### 1.4.1 et antérieures
Voir les [versions du projet original](https://github.com/cuiliang/clickshow/releases).

## Licence
Même licence que le projet original (voir LICENSE). Merci à [cuiliang](https://github.com/cuiliang) pour le ClickShow original.
