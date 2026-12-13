# Run Umbra Suite

**Version 4.2.0 / Hallowed Concepts (DLC#4).** Suite versions use DLC count.feature update.fix numbering. This release was built against Risk of Rain 2 Steam build **27247517**.

Extract the full release ZIP and double-click **UmbraInjector.exe**. The launcher does not need a separate injector installation, an arbitrary DLL picker, a manual PID, or a working directory set by a shortcut.

Use **Start game** to ask Steam to launch Risk of Rain 2, or start the game normally. The launcher checks every two seconds. If more than one game process exists, select the one to use. It enables **Inject menu** after the game runtime and a valid release package are available.

If the game has updated since the menu was built, the package card shows an amber warning. **Inject menu** stays enabled, and clicking it proceeds without an extra confirmation dialog. The helper also permits the version difference. Some features may fail if the game changed their APIs; using a build made against the current game is recommended.

Click **Inject menu** once. The UI remains responsive while the helper performs native injection. The menu then waits for the game's catalogs and initializes on the main thread. The launcher confirms **Menu active** after the menu's actual startup, rather than reporting success merely because the DLL was submitted.

**Insert / Numpad 0** toggles the menu; **Numpad 1** returns to the previous page. Existing custom keybinds are retained and the active toggle key is shown after startup. Key capture, search entry and game chat keep their existing input guards. Drag a border/corner to resize; change Glass Opacity in Settings.

At the title screen or in the lobby, open **Settings** or **Visuals** from the overview or sidebar. Window size, opacity, keyboard navigation, keybind editing, configured God type, reload and reset controls work before a player exists. Numpad selection/adjustment and visual shortcuts also work there. Visual choices survive scene changes and menu rebuilds for the current menu session; ESP waits for gameplay to collect/draw targets. Player, Cheats, inventory and world pages remain unavailable until a character is active.

The Item Spawn, Remove Items, Equipment Spawn, and Change Chest Item pages have a search field above the list. Type part of the pickup name; matching ignores capitalization and surrounding spaces. **Clear** restores the list. Each page keeps its own query and matching rarity/DLC sections. **Enter / Escape** finishes typing so keyboard navigation can resume.

Change Chest Item locks the nearest unopened chest when the page opens. Its list switches automatically between items and equipment according to the selected chest, preserving the search query. Selecting a result changes that chest's drop. Close and reopen the page to select a different nearby chest. Empty scenes and camera transitions safely skip chest actions.

The Teleporter / Portals page includes embedded wiki thumbnails. A neutral ? icon marks a portal whose photograph is unavailable; its spawn action still works. Images work offline and need no additional image files. Image sources are listed in THIRD_PARTY_NOTICES.md.

Open **Cheats**, directly below Overview, for resource, survival, movement, combat and world controls. The eight new cheats and world controls require single-player or host authority. Stage Abundance and Chest Paradise affect future stages. Closing the page keeps enabled controls active. **Turn Off All Cheats** disables its switches and restores reversible changes; earned resources, extra chests and collected loot remain. See [Cheats controls and limits](cheats.md).

## Performance diagnostics

Diagnostics are off by default. Set the following environment variable in the shell that starts the game process.

~~~powershell
$env:UMBRA_PERF_DIAGNOSTICS = '1'
~~~

The game must inherit the variable when it starts. If Steam starts the game, start a fresh Steam process from that shell. Read entries beginning with **Umbra performance** in **Player.log** under **%USERPROFILE%\AppData\LocalLow\Hopoo Games, LLC\Risk of Rain 2** after the menu is active.

Each report covers approximately one second. Frame average and maximum use one unscaled frame duration per Update. Menu average and maximum sum watermark and menu-window IMGUI work per frame, including input, layout and repaint passes that run. The entry includes the managed heap size, garbage collection counts per generation, and the main-thread allocation delta when the runtime exposes it. Unsupported counters report **unavailable**. The heap and allocation counters include the game and other managed code.

Clear the variable from the launch environment for the next session to turn diagnostics off.

## Troubleshooting

| Status | Action |
| --- | --- |
| Waiting for game | Start Risk of Rain 2. |
| Game is starting / catalogs loading | Wait for loading to complete; the launcher updates automatically. |
| More than one game | Select the desired PID in the dropdown. |
| Missing or mismatched release file | Extract a fresh complete release ZIP; do not mix DLLs from different releases. |
| Warning: game version differs | You can still click **Inject menu**. If features fail, rebuild with `scripts/Build.ps1 -GameDir <your installation>` or use a newer release. |
| Game installation is missing RoR2.dll | Verify the game's files in Steam before injecting. |
| Game access unavailable | Run the game and launcher at the same privilege level. Normal non-administrator launch is the default. |
| Menu already active | Use the displayed toggle key; the injector prevents a second copy. |
| Different Umbra build already loaded | Restart the game before injecting the new build. |
| Pending / uncertain injection / helper timeout | Wait for the menu. If it never starts, restart the game before another attempt. |
| A feature was paused | Inspect the game's `Player.log`; the failing feature stops retrying after three consecutive errors. A scene change resets routine guards; unload/reload or restart if needed. |

The launcher leaves the game running on a timeout. Do not delete session markers to force retries: a timed-out native thread may still be executing. A fresh game process naturally has a fresh identity. Clean menu unload allows reinjecting the **same build**; changing builds always requires a game restart.

**Open logs** opens `%LOCALAPPDATA%\UmbraSuite\Logs`. Launcher logs rotate near 1 MB with one previous file. Session markers live in `%LOCALAPPDATA%\UmbraSuite\Sessions` and include PID plus process start time to avoid PID reuse. Existing game/menu settings remain in the menu's previous AppData location; neither settings nor logs are bundled.

Bulk item operations limit a single grant quantity to 1,000 per item and a single roll to 500 items to bound work from one click. Individual integer stack overflow is rejected. Item packs resolve and validate every ingredient before granting any. These limits do not change existing inventory or recipe quantities.

For release acceptance, start a fresh game, inject once at the title screen, start a run, test item/search/pack/removal actions, toggle ESP, travel to another stage, return to the title screen, unload, and reinject the same build. Test Hallowed portals and interactables on the host of an active run. For a package targeting an older game build, verify the warning is visible and injection proceeds. Test missing-file errors separately. Automated source tests cover the modeled behaviors, while real native injection and Unity gameplay need this live pass.
