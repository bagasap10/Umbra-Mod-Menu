# Umbra Suite 4.1.4 - Hallowed Concepts

This release rebuilds the menu against Risk of Rain 2 Steam build **27247517** and records that build's RoR2.dll SHA-256 fingerprint in the package. The menu project drops an unused Unity TextCore reference that the installed build no longer provides.

The launcher shows an amber compatibility warning when the installed game's fingerprint differs. **Inject menu** stays available. A missing RoR2.dll or an invalid package still produces an error.

Restart the game before switching builds. Extract **Umbra-Suite-4.1.4-win-x64.zip** and run **UmbraInjector.exe**. Open the menu with **Insert / Numpad 0**. The buildable source is in **Umbra-Suite-4.1.4-source.zip**. Verify both archives with **SHA256SUMS.txt**.

Automated checks exercise the menu and launcher with test fixtures. Live Unity gameplay and native injection require an in-game pass.

[Usage and troubleshooting](USAGE.md) · [4.1.3 release notes](release-notes-4.1.3.md)
