[![RimWorld 1.6](https://img.shields.io/badge/RimWorld-1.6-brightgreen.svg)](http://rimworldgame.com/) [![RimWorld 1.7](https://img.shields.io/badge/RimWorld-1.7-brightgreen.svg)](http://rimworldgame.com/) [![Build](https://github.com/ilyvion/loading-progress/actions/workflows/ci.yml/badge.svg)](https://github.com/ilyvion/loading-progress/actions/workflows/ci.yml)

**Loading Progress** is a RimWorld mod that adds a detailed loading progress window to the game. It visually tracks each stage of RimWorld's startup process, showing which step is currently running, along with your managed heap size and the game process's total memory usage next to the title. This makes waiting for RimWorld to start slightly more interesting. The mod is especially useful for those with large mod lists. No configuration required—just install and enjoy better insight into your game's loading process!

The window also shows how long loading has taken so far against an estimate based on your previous launches (optionally as a countdown), and once the main menu is up, how long this launch took is shown in its bottom-right corner. The window's placement (including a custom, drag-to-place position) and its progress bar colors can be changed in the mod's settings.

## In-game loading progress

The progress window isn't just for startup anymore. It also appears during in-game world generation, new-game map generation, loading a save, settling or setting up camp from a caravan, and the planet's map mesh regeneration, showing the current activity, elapsed time and, where possible, a progress bar for the current phase. For situations that freeze the game with no opportunity to show live progress (caravan arrivals, ambushes, transport pods, gravship landings, and similar), the window instead briefly appears without live progress.

## Loading time impact tracking

Loosely based on the mod Startup Impact, the mod can track and show what mods are having what impact on your loading times. Click the loading time summary text in the bottom-right corner of your screen on the main menu to see the stats, including a sortable, filterable per-mod breakdown, a stacked comparison bar that also shows how long the game spent launching before any loading could be timed, and an option to export a self-contained HTML report you can open in any browser or share without RimWorld running. Saved sessions are kept as a history rather than only the most recent one, and any two of them can be compared side by side to see what changed between launches, from the overall loading time down to individual loading stages and mods, with a warning when the two ran with different mod lists or settings. A launch that hangs or crashes partway through is recorded too, noting the loading stage it stopped at. This feature is disabled by default; enable it in the mod's settings if you'd like to use it. An extra option, **Time other mods' Harmony patches separately**, credits time spent in a mod's Harmony patches during loading to that mod, and when a patch takes over a loading step entirely, the step keeps its time, marked as replaced by that mod. That option is off as well, since on some setups it has kept saved games from loading; if your saves don't load with it on, turn it off and leave it off.

## Mod compatibility

### Specific compatibility

- [RimThemes](https://steamcommunity.com/sharedfiles/filedetails/?id=1668983184) — The loading window is shown on top of RimThemes' themed loading screen, in the style of the active theme.
- [Faster Game Loading](https://steamcommunity.com/sharedfiles/filedetails/?id=3594390875) (1.6) / [Faster Game Loading - Continued](https://steamcommunity.com/sharedfiles/filedetails/?id=3652938473) (1.7) — A second progress window tracks the mod content Faster Game Loading loads early in startup (can be turned off in the settings).
- [Humanoid Alien Races](https://steamcommunity.com/sharedfiles/filedetails/?id=839005762) — Its graphics loading is kept from running too early while Loading Progress keeps the game responsive during startup.

### Known incompatibilities

- [Startup Impact Continued](https://steamcommunity.com/sharedfiles/filedetails/?id=3544131315) — Messes with the startup process in ways that ruin this mod's progress and startup impact tracking, and this mod now has its own startup impact tracking anyway, so it's doing double duty.

## Troubleshooting

If you encounter any issues, try disabling the **Patch late-loading initialization code to show loading progress** setting of Loading Progress to remove the most likely source of incompatibility, and then the **Patch content loading code to show loading progress** setting. If that still doesn't work (and frankly, even if it does), please [leave a bug report](https://github.com/ilyvion/loading-progress/issues) so it can be addressed.

## Translations

The mod is fully translatable. Since it loads very early on, it can't use the game's translation system because translations are literally not loaded yet, so it has its own. It's supposed to be fully compatible with the regular RimWorld translation organization system, so if you make a translation and it doesn't work, please open an issue so it can be investigated.

### Available translations

- [Chinese](https://steamcommunity.com/sharedfiles/filedetails/?id=3542771983) by [大番薯之怒](https://steamcommunity.com/profiles/76561198293334177)
- [Polish](https://steamcommunity.com/sharedfiles/filedetails/?id=3775645721) by [Drizzt](https://steamcommunity.com/id/drizztgaming4life)
- [Russian](https://steamcommunity.com/sharedfiles/filedetails/?id=3830035919) by [Antyhc](https://github.com/Antyhc)
- [Thai](https://steamcommunity.com/sharedfiles/filedetails/?id=3853675256) by [Mennz](https://steamcommunity.com/profiles/76561198071492011)

Want your translation added to this list? Release it as a standalone translation mod (i.e. a mod with only a `Languages` folder, not a copy of this entire mod plus the translation) and let us know, and it'll be added here.

## Building from source

Loading Progress is part of a family of mods that share build tooling. To build it, check out this sibling repository alongside this one (i.e. `../rimworld-utils` relative to this repo):

- [`rimworld-utils`](https://github.com/ilyvion/rimworld-utils) — shared MSBuild props/targets and build scripts.

The test projects are only built in the Debug configuration, and additionally need [`ilyvion.Laboratory`](https://github.com/ilyvion/ilyvion-laboratory) checked out at `../ilyvion.Laboratory` and [`SmashPhil-DevTools`](https://github.com/ilyvion/SmashPhil-DevTools) checked out at `../Third-Party/DevTools`.

Then build with the .NET SDK (targets `net481` for RimWorld 1.6, `net10.0` for RimWorld 1.7):

```sh
dotnet build --configuration Release --property RimWorldVersion=1.7 ilyvion.LoadingProgress.sln
```

Or use `scripts/build.sh`, which builds and copies the mod's files into your RimWorld `Mods` folder (see `.vscode/build_config.sh` for the target path).

## License

Licensed under either of

- Apache License, Version 2.0, ([LICENSE.Apache-2.0](LICENSE.Apache-2.0) or http://www.apache.org/licenses/LICENSE-2.0)
- MIT license ([LICENSE.MIT](LICENSE.MIT) or http://opensource.org/licenses/MIT)

at your option.

`SPDX-License-Identifier: Apache-2.0 OR MIT`

### Contribution

Unless you explicitly state otherwise, any contribution intentionally submitted
for inclusion in the work by you, as defined in the Apache-2.0 license, shall be
dual licensed as above, without any additional terms or conditions.
