# Politique de confidentialité de GameNest

*Privacy policy – English summary at the bottom.*

GameNest est un logiciel libre qui fonctionne **entièrement sur ton PC**.

## Ce que GameNest ne fait pas

- Pas de compte, pas de publicité, pas de statistiques d'utilisation, pas de télémétrie.
- Aucune donnée personnelle n'est collectée ni envoyée au développeur.

## Ce qui reste sur ton PC

- Ta bibliothèque (jeux, temps de jeu, favoris), tes réglages et les jaquettes sont enregistrés dans `%LocalAppData%\Nexus\`.
- Pour trouver tes jeux, GameNest lit les informations d'installation des launchers (Steam, Epic Games, GOG, Ubisoft Connect, EA, Battle.net, Riot Games, Rockstar Games, Amazon Games, Xbox) **sur ton PC uniquement**. Rien n'est envoyé.

## Connexions à Internet

GameNest se connecte à Internet seulement pour **télécharger les jaquettes des jeux** :

| Service | Quand | Ce qui est envoyé |
|---|---|---|
| Serveurs d'images de **Steam** (Valve) | Jeux Steam importés | Le numéro du jeu sur Steam |
| **SteamGridDB** | Seulement si tu as ajouté ta clé API | Le nom du jeu et ta clé API |

Comme pour toute connexion Internet, ces services voient aussi ton adresse IP.

**Tu peux désactiver ces téléchargements** dans **Paramètres → Bibliothèque → « Télécharger automatiquement les jaquettes »**.
Le bouton « Rechercher en ligne » de la fenêtre Modifier ne se connecte que quand tu cliques dessus.

Politiques de confidentialité de ces services :
- Valve / Steam : https://store.steampowered.com/privacy_agreement/
- SteamGridDB : https://www.steamgriddb.com

Les boutons « Installer », « Obtenir ma clé » et les liens ouvrent simplement ton navigateur quand tu cliques dessus.

---

### English summary

GameNest runs entirely on your PC. It has no accounts, ads, analytics or telemetry, and sends no personal data to the developer. Your library and settings are stored locally in `%LocalAppData%\Nexus\`. Installed games are detected by reading local launcher data only.
The only network connections are cover-art downloads: from Steam's image servers (the game's Steam ID) and, only if you entered your own API key, from SteamGridDB (the game name and your key). These downloads can be turned off in **Settings → Library**.
