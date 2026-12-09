<p align="center">
  <img src="docs/logo.png" width="110" alt="Logo GameNest">
</p>

<h1 align="center">GameNest</h1>

<p align="center">
  <b>Tous tes jeux PC au même endroit.</b><br>
  Steam, Epic Games, Riot, Xbox, Rockstar… une seule bibliothèque, un seul bouton JOUER.
</p>

<p align="center">
  <a href="../../releases/latest"><b>⬇ Télécharger la dernière version</b></a>
</p>

<p align="center">
  <img src="docs/screenshot.png" width="900" alt="Capture d'écran de GameNest">
</p>

---

## ✨ Fonctionnalités

- **Import automatique de tes jeux installés** : Steam, Epic Games, GOG, Ubisoft Connect, EA, Battle.net, Riot Games, Rockstar Games, Amazon Games et Xbox / Game Pass
- **Jaquettes automatiques** : images officielles Steam, et [SteamGridDB](https://www.steamgriddb.com) pour les autres plateformes
- **Temps de jeu** et date de dernière partie pour chaque jeu lancé depuis GameNest
- **Bandeau « Reprendre »** pour relancer ton dernier jeu en un clic
- **Fiche détaillée** de chaque jeu (temps de jeu, dossier d'installation, date d'ajout…)
- **Filtres** (favoris, installés, non installés, par plateforme), **recherche** et **tri** (nom, temps de jeu, joués récemment…)
- **Jeux non installés** : garde une liste des jeux à installer avec leur lien
- **Ajout manuel** de n'importe quel jeu (.exe)
- **Thèmes** de couleur : violet, bleu, rouge

## 📥 Installation

1. Télécharge **`GameNest-Setup-x.x.x.exe`** dans la page [Releases](../../releases/latest)
2. Lance l'installateur (pas besoin des droits administrateur)
3. Au premier lancement, clique sur **« Importer mes jeux »** : c'est tout !

> **Windows affiche « Windows a protégé votre PC » ?**
> C'est normal pour un petit logiciel qui n'est pas signé numériquement.
> Clique sur **Informations complémentaires** puis **Exécuter quand même**.

**Configuration requise :** Windows 10 ou 11, 64 bits. Rien d'autre à installer (.NET est inclus).

## 🖼️ Jaquettes des jeux non-Steam (optionnel)

Les jaquettes des jeux Steam sont récupérées toutes seules.
Pour les autres plateformes, GameNest utilise SteamGridDB :

1. Crée un compte gratuit sur [steamgriddb.com](https://www.steamgriddb.com)
2. Va dans **Preferences → API** et génère une clé
3. Colle-la dans GameNest (**Paramètres → Clé API SteamGridDB**)

## 💾 Où sont mes données ?

Ta bibliothèque et tes réglages sont dans `%LocalAppData%\Nexus\` :

| Fichier | Contenu |
|---|---|
| `games.json` | Ta bibliothèque (jeux, temps de jeu, favoris…) |
| `settings.json` | Tes réglages |
| `covers\` | Les jaquettes téléchargées |

Désinstaller GameNest ne supprime pas ces fichiers : tu retrouves tout en le réinstallant.

## 🛠️ Compiler le projet

- [Visual Studio 2026](https://visualstudio.microsoft.com) avec la charge de travail **Développement .NET Desktop**
- .NET 10 (WPF)

1. Clone le dépôt et ouvre `Nexus.slnx`
2. **F5** pour lancer en mode débogage
3. Pour créer le `.exe` : clic droit sur le projet → **Publier** (le profil est déjà configuré, résultat dans `Publish\`)
4. Pour créer l'installateur : ouvre `Installer\Nexus.iss` avec [Inno Setup 6](https://jrsoftware.org/isinfo.php) → **Build → Compile**

## 📄 Licence

GameNest est distribué sous licence [MIT](LICENSE) : tu peux l'utiliser, le modifier et le partager librement, en citant l'auteur.

Créé par **faucheur**.
