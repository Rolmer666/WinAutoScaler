# WinAutoScaler

Windows display scaling and appearance utility. Formerly **AutoEscala Pro**.

## Project status
**Source-complete preview candidate, not yet compiled or published.** Sources were imported from the 5.5.3 Hotfix provided by Javier. The previous stable version 5.4 should be retained separately until acceptance tests pass.

## Features under development
- Per-display scaling profiles and internal/external display classification.
- Light/dark/Windows-following themes.
- Optional ambient-light detection and simulation (experimental).
- User-controlled Windows theme synchronization.

## Build
Requires Windows and .NET 10 SDK. Run `scripts\build-release.ps1` from PowerShell. Do not publish the binaries before verifying display scaling and Explorer theme behavior.

## Releases and updates
- GitHub Releases will host downloadable packages.
- The workflow builds and uploads a **draft release** on tags beginning `v`; publication is a separate manual decision.
- Automatic in-app updates are **not implemented yet**. See `docs/UPDATER-PLAN.md`.

## License
[The Unlicense](UNLICENSE): public-domain dedication where recognized, no license conditions. Check third-party asset/dependency rights before public release.
