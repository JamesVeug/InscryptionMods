# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

Independent BepInEx 5 mods for *Inscryption*, one per folder. Each has its own `.csproj`, `Plugin.cs`, `README.md` and Thunderstore `manifest.json`. There is no solution file and no shared code. `Assets/` has source art, and `SillyMasks` is a mod without code. `InscryptionJSONExporter` is empty: it is part of JSONLoader now.

**`InscyptionMoreTotems` and `InscryptionEditorMod` have their own `CLAUDE.md`. Read it before changing those mods.**

## Build

Run in a mod's folder:

```
dotnet build -p:DeployToThunderstore=false      # compile and package only: use this to check a change
dotnet build                                    # also closes Inscryption, copies the mod to the Default profile and starts the game
dotnet build -p:ThunderstoreProfile=MyProfile   # another profile
```

There are no tests and no linter. A change is checked in the game.

- **A plain build force-closes a running Inscryption.** `-p:LaunchInscryption=false` skips only the start.
- Every configuration writes the package to `bin/Thunderstore`; its contents are zipped to upload the mod. Build a release with `-c Release`.
- DLLs come from the installed game (found through Steam's registry key, override with `-p:InscryptionDir=`) and from the Thunderstore profile. `Assembly-CSharp` is publicized at build time, so private game members are used directly.
- **Do not add a `lib` or `libs` folder.** When a DLL is missing, reference it from the game or the profile. Every csproj follows `E:\Git\InscryptionStarCraftMods\InscyptionZergMod\ZergMod.csproj`.
- The version is in both `manifest.json` (`version_number`) and `Plugin.PluginVersion`, and the change goes in `CHANGELOG.md` where the mod has one.

## Repositories next to this one

| Folder | For |
|---|---|
| `E:\Git\InscryptionMCP` | Starts a test copy of the game with its own save and plays it. Tools from Git Bash: `scripts/mcp.sh <tool> '<json>'`. Read its `README.md` first |
| `E:\Git\InscryptionMCP\Decompiled\Assembly-CSharp` | The game's code, one file per type. Copyrighted: read it, never copy it into this repository |
| `E:\Git\InscryptionAPI` | The API's source. Mods build against the released DLL in the profile. Fixes of the game that any mod could need go here |
| `E:\Git\InscryptionJSONLoader` | James's fork of JSONLoader. The editor on `james/editor-all` needs its branch `james/extended`; on `james/editor-release` it runs on the released API and JSONLoader. Only for what JSONLoader files need: fixes of the game itself go in the API |
| `E:\Git\InscryptionStarCraftMods` | James's StarCraft mods. `InscyptionZergMod` has the region Char |

## Testing in the game

- **Never test on the player's real save or in the `Default` profile.** InscryptionMCP keeps its own save in `Run\Save_P<instance>`. That only works if BepInEx loads: when `Run\BepInEx_P<instance>\LogOutput.log` does not appear within about 20 seconds, close the game.
- To test a build without deploying it, point `INSCRYPTION_PROFILE_PATH` at a folder that has a `BepInEx` with `core`, `config`, `patchers` and `monomod` of the current profile, and the mods. Without `patchers` and `monomod` the game hangs or modded content silently goes missing. `InscryptionEditorMod/scripts/test_game.sh` does all of this.
- Unity's own errors are in `%UserProfile%\AppData\LocalLow\Daniel Mullins Games\Inscryption\Player.log`, not in the BepInEx log.
- One copy of the game at a time: it can take 3.6 GB.

## Regions

A region is a JSONLoader file, `<name>_region.jldr2`, with its pictures next to it. The skills `region-open`, `region-create`, `region-edit` and `region-save` make and change them in the running game, with the editor of `james/editor-all`. Use those rather than writing the file by hand: sizes of props differ a hundredfold and only show on the map.
