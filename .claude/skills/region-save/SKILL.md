---
name: region-save
description: Save an Inscryption region (map) from the region editor, test it in a real run, and put it in this repository as a mod that can be uploaded to Thunderstore. Use when a region is finished, or the user wants to keep, test, export or share one.
---

# Save a region

`T` is the script from the skill `region-open`.

## 1. Save

```bash
$T call region_editor_save      # answers with the folder and its files
```

The folder has everything the region needs: `<name>_region.jldr2`, its pictures and its AssetBundles. **It is in the test copy of the game, which gets deleted.** Step 3 is what keeps it.

## 2. Test it the way players get it

Restart, so that JSONLoader loads it from the file:

```bash
$T call region_editor_close
$T start                                                      # with the mods the region uses
grep "JSONLoader" /e/Git/InscryptionMCP/Run/BepInEx_P6/LogOutput.log | grep -i "warning\|error"
$T call run_start '{"deck":"Vanilla","deck_thought":"Test of a region","on_existing":"abandon"}'
$T call region_editor_test_run '{"region":"Sunken Reef"}'     # the run goes on in that region. Only works in a test copy
$T shot "$SCRATCHPAD/run.png"
$T call test_event '{"event":"battle"}'                       # from the map, when it is unrolled (game_wait)
```

- `on_existing: abandon` is fine here, because this save is only for tests.
- The log says `Could not find ...` for every name that no loaded mod has. For a region that should work with the game alone there may be none.
- Look at the map and at the board in the battle: light, terrain, the enemy's cards.
- The game says Leshy's lines only on arriving from another region, so not here.

## 3. Put it in the repository

One folder per mod, without code, laid out like `SillyMasks`:

```
<Name>Region/
  Data/<name>/      the saved folder, unchanged: <name>_region.jldr2 and its files
  Art/              what you drew the pictures with: scripts, originals
  README.md         what the region is like, with a picture
  CHANGELOG.md
  icon.png          256x256
  manifest.json
```

`manifest.json` as in the other mods, `version_number` 0.1.0, `description` up to 250 letters. Dependencies: `BepInEx-BepInExPack_Inscryption-5.4.1902`, `API_dev-API-2.24.1`, `MADH95Mods-JSONCardLoader-2.8.0`, and each mod that the region uses something of.

- To upload it, zip `Data`, `README.md`, `CHANGELOG.md`, `icon.png` and `manifest.json`. `Art` stays out.
- JSONLoader finds the file in any folder of the mod, but the pictures have to be next to it.
- **JSONLoader 2.8.0 is not released yet**, so such a mod cannot be uploaded until it is. Tell the user. With an older version the glow, fog, particles, sound and own props of a region do not work.

Commit only when the user asks.

To change it later, copy `Data/<name>` back into the folder that `$T regions` prints, and go on with `region-open`.
