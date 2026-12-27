---
name: region-open
description: Start the test copy of Inscryption and open a region (map) in the region editor - a new one, one of the user's own, or a copy of any region of the game or a mod. Use before region-create, region-edit or region-save, and when the user wants to look at a region.
---

# Open a region

Everything goes through one script. In Git Bash, from the root of the repository:

```bash
T="bash InscryptionRegionEditor/scripts/test_game.sh"
$T start                                          # about 30 s. Builds JSONLoader and the editor first
$T call menu_open
$T call region_editor_open
$T call region_editor_load '{"region":"Forest"}'
```

It is a test copy with its own save, so neither the player's save nor their mod profile is touched.

- **Start in the background or with a timeout of 100 s.** Add the mods that a region uses, by their folder in the profile: `$T start JamesGames-StarCraftCore JamesGames-ZergMod` for Char.
- **If the game runs already** (`$T call region_editor_status` answers), do not start it again: starting closes it, with everything that is not saved.
- `region_editor_list '{"what":"regions"}'` has the names. The user's own open to continue with; all others open as a copy called `My<name>`, or as what you give in `"as"`. The original never changes.
- A region that is only in this repository has to be in the test copy first: copy its folder into the one that `$T regions` prints, **then** start the game.
- `load`, `new` and `close` refuse to lose changes. Save first, or ask the user before you send `"discard":true`.

## Look at it

```bash
$T call region_editor_view '{"book":false,"seed":42}'     # the whole map, without the book
$T shot "$SCRATCHPAD/map.png"                             # then read the picture
```

`seed` (0 to 99999) makes the path and the places of the props; the same seed gives the same map. `progress` goes from 0 (the start of the path) to 1 (the boss). Look at three seeds or more before you judge a region: every run makes its own map.

## When you are done

`$T call region_editor_close`, then `$T stop`. Do not leave the game running: it can take 3.6 GB.

If a tool is unknown, the game is not running or not finished loading. Its log is `E:\Git\InscryptionMCP\Run\BepInEx_P6\LogOutput.log`.
