# Code signing policy

Free code signing provided by [SignPath.io](https://signpath.io), certificate by [SignPath Foundation](https://signpath.org).

> **Status:** GameNest has applied to the SignPath Foundation open source program.
> Until the application is approved, releases are **not yet signed**.

## What is signed

Only the official Windows installer (`GameNest-Setup-x.y.z.exe`) and the program it installs (`GameNest.exe`), built automatically by [GitHub Actions](.github/workflows/release.yml) from the source code of this repository.

## Team roles

| Role | Members |
|---|---|
| Committers and reviewers | [@faucheur9Y](https://github.com/faucheur9Y) |
| Approvers | [@faucheur9Y](https://github.com/faucheur9Y) |

- Every change from outside the team (pull requests) is reviewed before being merged.
- Every release is approved manually before being signed.
- All team members use multi-factor authentication on GitHub and SignPath.

## Privacy policy

See [PRIVACY.md](PRIVACY.md). In short: GameNest has no telemetry and only connects to the Internet to download game cover art (Steam image servers, and SteamGridDB if the user entered an API key). These downloads can be disabled in the settings.

## Uninstallation

GameNest can be removed from **Windows Settings → Apps → Installed apps → GameNest → Uninstall**.
