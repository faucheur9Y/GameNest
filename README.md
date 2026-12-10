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

### ⚠️ Windows bloque l'installation ?

GameNest n'est **pas encore signé numériquement** (c'est en cours). En attendant, Windows peut afficher un avertissement :

- **« Windows a protégé votre PC »** (écran bleu) : clique sur **Informations complémentaires** puis **Exécuter quand même**.
- **« Le Contrôle intelligent des applications a bloqué une application »** ou **« Erreur 4551 »** : ce PC bloque tous les logiciels non signés, sans bouton pour passer outre. Pour installer GameNest, ouvre **Sécurité Windows → Contrôle des applications et du navigateur → Paramètres du Contrôle intelligent des applications** et choisis **Désactivé**. Sur un Windows 11 à jour, tu peux le réactiver au même endroit plus tard.

Le code de GameNest est entièrement visible dans ce dépôt.

**Configuration requise :** Windows 10 ou 11, 64 bits. Rien d'autre à installer (.NET est inclus).

## 🖼️ Jaquettes des jeux non-Steam (optionnel)

Les jaquettes des jeux Steam sont récupérées toutes seules.
Pour les autres plateformes, GameNest utilise SteamGridDB :

1. Crée un compte gratuit sur [steamgriddb.com](https://www.steamgriddb.com)
2. Va dans **Preferences → API** et génère une clé
3. Colle-la dans GameNest (**Paramètres → Clé API SteamGridDB**)

## 🗑️ Désinstaller

**Paramètres Windows → Applications → Applications installées → GameNest → Désinstaller.**

## 🔒 Confidentialité

Pas de compte, pas de publicité, pas de télémétrie : GameNest se connecte à Internet seulement pour télécharger les jaquettes (désactivable dans les Paramètres). Détails : [Politique de confidentialité](PRIVACY.md).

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
4. Pour créer l'installateur : ouvre `Installer\Nexus.iss` avec [Inno Setup](https://jrsoftware.org/isinfo.php) → **Build → Compile**

## 🚀 Publier une nouvelle version

Les versions officielles sont compilées automatiquement par GitHub :

1. Envoie le code sur GitHub
2. Onglet **Actions** → **Publier une version** → **Run workflow** → tape le numéro (ex : `1.1.0`)
3. Quelques minutes plus tard, une Release en **brouillon** apparaît dans **Releases**, avec l'installateur dedans
4. Écris la description et clique sur **Publish release**

## 🔏 Code signing policy

Free code signing provided by [SignPath.io](https://signpath.io), certificate by [SignPath Foundation](https://signpath.org) (demande en cours). Voir la [Code signing policy](CODE_SIGNING.md).

## 📄 Licence

GameNest est distribué sous licence [MIT](LICENSE) : tu peux l'utiliser, le modifier et le partager librement, en citant l'auteur.

Créé par **faucheur**.
