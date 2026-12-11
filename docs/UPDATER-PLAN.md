# WinAutoScaler update design

**Not yet implemented.**

1. Publish signed and checksummed Windows installers via GitHub Releases.
2. Use a mature updater such as Velopack, with a stable and beta channel.
3. Check for updates at most daily when enabled; manual Check now button.
4. Default to notify and ask before download/install; never silently install without explicit opt-in.
5. Preserve profiles in `%LOCALAPPDATA%\AutoEscalaNative`, outside versioned binaries.
6. Download from HTTPS, validate signed metadata / package hash and enforce version monotonicity.
7. Shut down app cleanly before replacement, provide rollback and migration tests.
8. Avoid fetching untrusted arbitrary URLs or running unsigned replacement executables.

Milestones: compile and test existing app; public source; draft release; signed installer; updater integration; test upgrades and rollback; opt-in automatic updates.
