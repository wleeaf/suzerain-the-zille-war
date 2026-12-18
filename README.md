# Suzerain: The Zille War (Wleeaf Edition)

A story mod for Suzerain: Kingdom of Rizia. On Turn 4 King Romus can declare war on Wehlen, from the
podium of the Alliance of Nations or that evening from the palace balcony, and take Zille back by force:
Operation Northern Crown on a war map of its own, War Councils, the strait, foreign powers, the press,
treaties, and endings in which Zille is liberated, divided or lost. Peace games stay vanilla.
A free fan mod, not affiliated with Torpor Games; it contains none of the game's files.

**Version 2.0.1 runs on Suzerain 4.0** and is a story mod for the
[Suzerain Story Kit](https://github.com/wleeaf/suzerain-story-kit). Version 1.x (below) was a MelonLoader
mod for Suzerain 3.1 and does not run on 4.0.

## Playing it (2.0, Suzerain 4.0)

1. Install the **Suzerain Story Kit** (required), following the Set up guide at
   [storykit.wleeaf.dev](https://storykit.wleeaf.dev/#/setup) (Windows, Linux and Steam Deck).
   Remove MelonLoader and Zille War 1.x first if you had them.
2. Download `Suzerain-The-Zille-War-2.0.1.zip` from the Releases page (or Nexus Mods) and extract it into
   the game folder. The mod lands in `StoryMods/zille-war`.
3. Start a Kingdom of Rizia game (you need the Kingdom of Rizia DLC). Saves from 1.x carry over.

The full player notes ship in the zip as `README - The Zille War.txt`.

**2.0.1:** a won war now returns Zille to Rizia in the game's own state, so the national and world maps
show Zille as Rizian and Wehlen stays hostile; in 2.0.0 the maps kept Zille Wehzek. Saves of a war
already won correct themselves at the next step.

## What is in this repository

| Path | What it is |
| --- | --- |
| `kit-port/project.modkit.json` | **The 2.0 mod itself**: a Story Kit project. Open it (or the release zip) in the editor at [storykit.wleeaf.dev](https://storykit.wleeaf.dev) to read or change any of it. |
| `kit-port/map/` | The war map, the map paints and the codex pictures the project embeds. |
| `kit-port/report.md` | What was converted from 1.x and how, and the few pieces that were not. |
| `ZilleWar/`, `assets/`, `tools/`, `docs/` | Version 1.x: the MelonLoader C# mod for Suzerain 3.1, kept as the source 2.0 was converted from. |

Version 2.0 is made only of the Story Kit's standard content types: the runtime has no Zille War code.
The project was generated from the 1.x source by the importer in the Story Kit repository
(`tools/zille-import`); the release zip is built from it by that repository's `release/build.sh`.

## Licence

The mod's story, text, art and data are the author's: free to play, share links to and learn from, but
not to be republished or reused in other works without permission. The Suzerain Story Kit it runs on is
MIT licensed. Suzerain and its content belong to Torpor Games.

## Version 1.x (Suzerain 3.1, MelonLoader)

The rest of this file describes the 1.x code in `ZilleWar/`. It needs Suzerain 3.1, MelonLoader 0.7.3
and the Suzerain Modding Kit (SMK) 2.4, and is no longer maintained.

### Playing it (1.x)

Download the zip for your platform from the Releases page and extract it into the game folder;
on Linux or Steam Deck add the launch option below. The full player instructions are in
`tools/release/README.txt` (and `README-macOS.txt`), which ship inside the zips. Each zip
carries a one-click uninstaller that removes the mod, the kit and MelonLoader and leaves saves alone.

| Platform | Package | Status |
| --- | --- | --- |
| Windows x64 | Windows-Linux-SteamDeck | same binaries as the tested Proton setup |
| Windows on Arm | Windows-Linux-SteamDeck | runs through Windows' x64 emulation; untested |
| Linux / Steam Deck (Proton) | Windows-Linux-SteamDeck | tested end to end: install, self-test, uninstall |
| macOS (Intel, Apple Silicon via Rosetta) | macOS-experimental | untested; see below |
| Consoles, iOS, Android | none | no mod loader exists |

On macOS the Suzerain Modding Kit's save path is a hard-coded Windows path
(`%userprofile%\AppData\LocalLow\...`). The macOS launcher points it at
`~/Library/Application Support/Torpor Games/Suzerain` through a link whose name is that path, and
starts the game under Rosetta on Apple Silicon, since MelonLoader's macOS bootstrap is x86_64 only.

### Releasing

`tools/release/package.sh <version>` builds the mod and writes two zips to `dist/`:
`...-Windows-Linux-SteamDeck.zip` (MelonLoader 0.7.3 x64, its portable .NET 6.0.36 runtime in
`MelonLoader/Dependencies/dotnet` so nothing is installed system-wide, the checksum-pinned Suzerain
Modding Kit 2.4, the mod, its map assets, the licenses, `Uninstall The Zille War.bat` and
`uninstall-the-zille-war.sh`) and `...-macOS-experimental.zip` (MelonLoader 0.7.3 macOS with
`tools/release/macos/launch-addon.sh` appended to its launcher, a setup and an uninstall `.command`).

`tools/carousel/make_carousel.py` turns the screenshots in `media/reddit` into the
1080x1350 carousel slides in `media/reddit/carousel`.

Built on [Suzerain Modding Kit](https://github.com/suzerain-modding/suzerain-modding-kit)
(SMK) and MelonLoader.

### Environment (as set up on 2026-11-21)

| Piece | Version | Location |
| --- | --- | --- |
| Suzerain | 3.1.0.1.175 (Steam, Proton) | `~/.local/share/Steam/steamapps/common/Suzerain` |
| MelonLoader | 0.7.3 (Windows x64 build) | game folder (`version.dll`, `MelonLoader/`) |
| SMK | v2.4 | `<game>/Mods/SuzerainModdingKit.dll` |
| .NET SDK | 10.0.402 (targets net6.0) | `~/.dotnet` |
| .NET 6 desktop runtime | via `protontricks 1207650 dotnetdesktop6` | Proton prefix |

Steam launch options for Suzerain must start with `WINEDLLOVERRIDES="version=n,b"`,
for example:

```
WINEDLLOVERRIDES="version=n,b" %command%
```

Save backup taken before modding: `backups/saves-2026-11-21-pre-modding.tar.zst`
(restore by extracting into `<prefix>/drive_c/users/steamuser/AppData/LocalLow/`).

### Build and deploy

Close the game first, then:

```bash
dotnet build ZilleWar -t:Deploy
```

This copies `ZilleWar.dll` into the game's `Mods` folder. In game, `Ctrl+D` opens
the SMK debug overlay; mod logs go to the MelonLoader console and
`<game>/MelonLoader/Latest.log`.

After the first launch with MelonLoader, the IL2CPP interop assemblies appear in
`<game>/MelonLoader/Il2CppAssemblies/` for anything SMK doesn't wrap.
