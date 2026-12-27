# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

An editor for regions (maps) inside *Inscryption*. It opens from the menu of Kaycee's Mod only; James decided on 2026-12-28 to leave the main menu alone for now. It saves JSONLoader files, so players need JSONLoader but not this mod.

## JSONLoader

The editor needs JSONLoader 2.8.0, which is not released: it is the branch `james/regions_extended` of the fork `E:\Git\InscryptionJSONLoader`. The csproj references its Release build. Build it first:

```
cd E:\Git\InscryptionJSONLoader && dotnet build JSONLoader.csproj -c Release
```

**Everything a saved region needs at play time belongs in that fork, never in the editor**: `V2Code/RegionLoading.cs` (applying a region, missing mods, the fix for too many props) and `V2Code/RegionProps.cs` (own pictures and AssetBundles). A new field also goes in its `README.md`, `CHANGELOG.md` and `Region_Schema.json`. Its files have CRLF line endings, some with a BOM.

While the `Default` profile has an older JSONLoader, BepInEx does not load the editor there. So do not check it with a plain `dotnet build`.

## Run it

Git Bash, in this folder:

```
scripts/test_game.sh start [mod...]        # builds both, starts a test copy of the game with its own save (about 30 s)
scripts/test_game.sh call <tool> [json]    # a tool of the editor or of InscryptionMCP
scripts/test_game.sh shot picture.png
scripts/test_game.sh stop
```

- Mods are folder names in the profile. `JamesGames-StarCraftCore JamesGames-ZergMod` give the region Char.
- The skills in `.claude/skills` explain the tools. `mod_list` has them with their arguments.
- **No tool touches the paint brush, the lists and the sliders.** Check changes to those by hand.
- The harness hides what Leshy says. For "Hear it", set `Show = true` under `[Dialogue]` in `Run\BepInEx_P6\config\a.inscryption.control.cfg` of InscryptionMCP.

## Architecture

```
AscensionMenuEntry -> EditorSession.Open -> table scene -> EditorController -> EditorBook + MapBrush
                                                               |
                       BookPage / AgentTools -> RegionDocument -> RegionData (Preview) -> MapPreview -> the game's own map
```

- **`EditorSession`** makes a throwaway Kaycee's Mod run in memory, only to have a table. `SessionPatches` keeps the game and the API from saving while it is open; closing loads the real save again. After a change here, compare the hashes of the `.gwsave` files before and after.
- **`RegionDocument`** is the region being edited, as JSONLoader's `RegionSerializeInfo`. Names of mods that are not installed stay in it, so opening and saving loses nothing. Every change goes through `Change(refresh, ...)`, or `RememberInfo`/`RememberCanvas` and `Changed`: that is what makes undo work and redraws the table. `Refresh` says which part, because showing everything is too slow for a slider.
- **`Preview`** is a real `RegionData` that the run is patched to use. `MapPreview` lets the game draw it with `PaperGameMap`, without the animations. The path and the props come from `MapPreview.Seed`.
- **`PaintCanvas`** is one picture (map or glow): the base picture with tint and brightness, and the paint on top. They become one PNG on saving.
- **`EditorBook`** draws a `BookPage` with its own camera, far below the table. A page only lists rows in `Build(PageContent)`; the book splits them over sheets, and `Rebuild()` draws them again. Choices use a `Picker`.
- **`AgentTools`** has the tools for agents, on the same document. InscryptionMCP finds `Plugin.RegisterControlTools` by name, so there is no reference to it.

## Things to know

- **The fonts are plain on purpose.** James asked for legible text over the look of the game (Liberation Sans).
- Saving never overwrites a region of the game or of a mod: those open as a copy with a new name.
- Props differ a hundredfold in size. A new prop gets the values of a region that uses it (`PropCatalog.CopyUsualValues`), otherwise a size measured from its model.
- Unity loads an AssetBundle only once. One that an installed mod has loaded cannot be imported.
- The game says a region's lines only on arriving from another region, so not in the first one of a run.
- The API ignores `tier`.
