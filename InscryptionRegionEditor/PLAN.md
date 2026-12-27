# Plan: from Region Editor to InscryptionEditorMod

**Status 2026-12-28: a plan only. Nothing below is implemented. Each step starts when James says so.**

Steps 1 and 2 come first. After that every menu is its own step, in any order, except where "Needs" says otherwise.

| Step | What | Size | Needs |
|---|---|---|---|
| 1 | Rename: menu "Editor", project `InscryptionEditorMod` | small | – |
| 2 | Shared foundation: the book no longer knows regions | medium | 1 |
| 3 | Test bench and the 10 decks | medium | 2 |
| 4 | Encounters | medium | 3 |
| 5 | Starter Decks | small | 3 |
| 6 | Cards | medium | 3 |
| 7 | Sigils | large | 6 (its test card) |
| 8 | Bosses | largest | 4, new loader in JSONLoader |
| 9 | Regions: play its battles and boss | small | 3 |
| 10+ | The further menus | see below | 3 |

**Before step 1:** the session "In-game region editor mod" was still changing these files on 2026-12-28. It has to be finished, and its work committed, before the folder is renamed.

**The rule that decides everything:** the editor saves JSONLoader files, so players never need the editor. A type that JSONLoader cannot load needs a loader there first.

## 1. Rename

| Now | Then |
|---|---|
| Folder, csproj, `RootNamespace`, all namespaces: `InscryptionRegionEditor` | `InscryptionEditorMod` |
| `manifest.json` name | `InscryptionEditorMod` |
| `PluginName` `Region Editor` | `Editor` |
| `PluginGuid` `jamesgames.inscryption.regioneditor` | `jamesgames.inscryption.editor` |
| Menu line `- REGION EDITOR -` (`AscensionMenuEntry.cs`) | `- EDITOR -` |
| Agent tools `region_editor_*` (the prefix comes from the plugin name) | `editor_*` |
| Config `Saving / Region Folder` = `MyRegions` | `Saving / Mod Folder` = `MyMod`, one subfolder per type |
| Deploy folder `JamesGames-InscryptionRegionEditor` | follows the project name |

Also: the tool names written out in `AgentTools.cs`; object names in `EditorBook`, `MapBrush`, `RegionDocument`, `EditorSession`; `Scripts/test_game.sh`; `README.md`, `CHANGELOG.md`, both `CLAUDE.md` files; and the four skills in `.claude/skills/region-*` (25 mentions of the old tools).

- The GUID can still change for free: the mod has not been committed or deployed to the `Default` profile.
- Test regions in `InscryptionMCP\Run\BepInEx_P6\plugins\MyRegions` (`MyChar` among them) must be copied over, not cleaned.
- The menu line stays in Kaycee's Mod only, as decided on 2026-12-28.
- With only regions available, the menu line opens the region editor directly, as now. The contents page comes with the second menu.

**Done when** it builds with `-p:DeployToThunderstore=false`, and in the test copy a region opens, changes, saves and loads again under the new names.

## 2. Shared foundation

The book, the picker and the controller are typed to `RegionDocument` and `Regions.Refresh`. Split them into:

- **`EditorDocument`** (base): name, unsaved changes, undo, rename, save, refresh. `RegionDocument` becomes the first one.
- **`EditorType`** (one per menu): title, pages, new/open/copy, what the table shows, its test page, its agent tools.
- **Contents page** in the book: pick a menu. Unsaved work is asked about before switching.
- **One mod folder** with a shared prefix and GUID, because cards, sigils and decks need both and refer to each other.
- **Agent tools** take a `type`: `editor_open {"type":"encounter"}`. `get`, `set`, `save`, `undo` and `picture` stay the same for all.

**Done when** regions work exactly as before and no file outside `Regions/` and `Pages/` names a region type.

## 3. Test bench

This answers "how do I test it without a new run, skipping ahead and giving myself things". Every menu gets a **Try it** page on top of the same bench:

1. **Set up:** deck, stage (region 1, 2, 3, final boss), difficulty, items, totem, seed. Remembered per document.
2. **Play:** the battle starts in the editor's throwaway run with the unsaved version of what is being edited. The book hides; the game gets its input back.
3. **Result:** won or lost, turns, damage, cards that died. Then *again*, *again with another deck*, or *back to the book*.

A key stops a test at any time.

| Must be handled | How |
|---|---|
| Losing blows out a candle and can end the run | Intercept `PlayerLostBattleSequence`: show the result instead |
| Final bosses load the credits or the menu | Intercept `TransitionFromFinalBoss`, `EndAscensionRun` and the Royal's own version |
| Winning can lead to a rare card choice | Skip `PostBattleSpecialNode`, unless the test is of a whole region |
| **Real achievements can unlock** | Block `AchievementManager.Unlock` while the editor is open |
| The save | Already blocked in `SessionPatches`; check it again for every new test |
| Stopping in the middle of a battle | Reload `Part1_Cabin` and keep the document |

Starting is known to work: `TransitionToGameState(GameState.CardBattle, new CardBattleNodeData { blueprint, difficulty })`; `BossBattleNodeData`, `TotemBattleNodeData` and `SpecialCardSequence` for the rest. InscryptionMCP and the Debug Menu do the same.

### The 10 decks

Each deck has four stages, so it can be used as a set of cards for one battle or be grown between the regions. A stage adds to the one before it. They are data files in the mod, not code, and a **make your own** page saves more. "Stage" also sets the difficulty the game would have there.

These are drafts from `InscryptionMCP\STRATEGIES.md`. **They have not been played;** their strength has to be tuned in step 3.

| # | Deck | Region 1 | + Region 2 | + Region 3 | + Final boss |
|---|---|---|---|---|---|
| 1 | **Average** (the baseline) | Stoat, Bullfrog, Wolf | Opossum, Sparrow, Elk | Grizzly, Adder, Raven | Wolf (+2 power), Mantis |
| 2 | **One True God** | MantisGod, RingWorm ×2 | − RingWorm ×2; MantisGod + SplitStrike; Bloodhound | Alpha, DireWolf; Insect totem with Flying | MantisGod + DoubleStrike (+1/+2) |
| 3 | **Beasts** | Goat, Moose, Mole | − Mole; Grizzly, DireWolf | Goat, Shark; Moose + Flying | Urayuli; Grizzly (+4/+6) |
| 4 | **Lasting altar** | Stoat, Bullfrog, Cat | Cat + TripleBlood; Raven, Elk | Bull, Grizzly, Magpie | Urayuli; Raven (+2 power) |
| 5 | **Ants** | AntQueen, AntFlying, Skunk | Ant ×2, Beehive | AntQueen, Amalgam; Insect totem with Flying | AntFlying ×2; Ant (+0/+4) |
| 6 | **Bones** | Raccoon, DireWolfCub, Coyote | Goat + QuadrupleBones; Vulture | Rattler, Bat, Alpha | RatKing, Vulture |
| 7 | **Flock** | Kingfisher ×2, Sparrow | Raven, RavenEgg | Vulture, Bat; Bird totem with BuffNeighbours | Mothman_Stage1; Raven (+2 power) |
| 8 | **Touch of Death** | Adder, Skink, Bullfrog | Pronghorn + Deathtouch; Grizzly | Snelk, Raven; Reptile totem with Deathtouch | MantisGod + Deathtouch |
| 9 | **Pack** | Wolf, WolfCub, Coyote | Alpha, DireWolfCub | DireWolf, Bloodhound; Canine totem with BuffNeighbours | Alpha; DireWolf (+2 power) |
| 10 | **Endless loop** | Goat, RedHart, Mole | − Mole; Goat + DrawCopyOnDeath; Cockroach | Ouroboros, Raven | Ouroboros (+6/+6) |

- Items by stage: SquirrelBottle and Pliers; + FishHook; then a full pack.
- Rough reading of a result: if only decks 2 and 10 win, it is too hard. If deck 1 wins without losing damage, it is too easy.
- Later, not in step 3: let the game play all 10 decks by itself and show a table of wins. InscryptionMCP can already play battles, so an agent could do this first.

## 4. The requested menus

### Encounters
- **Edit:** turn plan as a grid (turn × card), random replacements, difficulty range, dominant tribes, mirrored or not, which regions use it. Start from a copy of any encounter of the game.
- **Test:** the bench with the 10 decks. Before playing, a preview of what Leshy would play at each difficulty, and the encounter's power against what the game expects (`5 + difficulty × 3`, ±4 is balanced).
- **JSONLoader first:** per-card minimum and maximum difficulty, `turnMods` and `unlockedCardPrerequisites` are missing in the file format, so a copied encounter loses them today. Encounters also load before regions, so link them from the region's list.

### Cards
- **Edit:** stats, costs, sigils, tribes, traits, portrait and emission, evolution, ice cube, tail, decals.
- **Test:** the card lies on the table and follows every change. *Try it* puts it in the opening hand with what it costs, against dummies: nothing, a wall, a flier, a killer. Also as a card of Leshy's, evolved at once, and in each of the 10 decks.
- **JSONLoader first:** loading a card again must replace it, not add a second one.

### Sigils
- **Edit:** name, rulebook text, icon, power level, activation cost, and a list of *when this happens → do this* built from JSONLoader's triggers and actions.
- **Test:** a sandbox with the sigil on a test card and a button for each cause: draw, play, attack, be hit, die, sacrifice, start and end of turn, activate. A log shows which trigger ran, which condition failed and what each expression gave.
- **JSONLoader first:** loading a sigil again must replace it; one sigil's `actionOrder` changes the order for all sigils (a bug).

### Bosses
- **Edit:** candles, an encounter per phase, mask, music, table scenery, dialogue, starting cards, and what happens between phases (from a fixed list: clear the board, replace cards, add cards, change the scales).
- **Test:** start at any phase, with any of the 10 decks at the stage before the boss. Watch only the introduction or one phase change. Skip dialogue.
- **JSONLoader first:** a new `_boss.jldr2` with one general opponent and battle sequence. Bosses are C# classes today; nothing loads them from a file. Tricks as special as the pickaxe or the moon remain C#.

### Starter Decks
- **Edit:** cards, icon, name, unlock level.
- **Test:** draw ten opening hands and show how often one is playable. Play region 1 battles with it, **with the pelts and items the game adds to a new run**. Compare with the game's own decks on the same seed.
- **JSONLoader first:** exported decks are written in a form that it cannot load again; loading twice adds a duplicate.

### Regions (exists)
- **Test, new:** *Try it* plays any of its encounters, its boss or its totem battle at the right stage, and walks the map with battles that can be skipped.
- Warn before testing a region without terrain cards: a battle there can crash.

## 5. Ten more menus

Suggested in this order. The first six already have a loader in JSONLoader.

| # | Menu | Supported by | How it is tested |
|---|---|---|---|
| 1 | **Items** | JSONLoader | On the table in your pack: use it in a battle against dummies, as often as you like |
| 2 | **Talking Cards** | JSONLoader | The card in the hand; buttons for each line, face and event |
| 3 | **Tribes and traits** | JSONLoader | Icon on a card; totem of that tribe in a battle; the tribe in a card choice |
| 4 | **Masks** | JSONLoader | Leshy puts it on, across the table; turn it around |
| 5 | **Music** (gramophone tracks) | JSONLoader | Play, loop point, volume; hear it under a battle |
| 6 | **Translations** | JSONLoader | Switch the language and see the text on card, rulebook and dialogue; list what is missing |
| 7 | **Pelts** | API (`PeltManager`) | Trapper and trader open with it: price, and the cards it buys |
| 8 | **Death Cards** | API (`DeathCardManager`) | Build the face live; meet it in a battle, or draw it |
| 9 | **Boons** | API (`BoonManager`) | Start a battle with it, and again without it, on the same seed |
| 10 | **Challenges** | API (`ChallengeManager`) | On the challenge screen, then a battle with it on. Effects need a fixed list, like the sigil actions |

7 to 10 need a new loader in JSONLoader. Left out for now: dialogue, totem tops, map events, slot changes, custom costs.

## 6. JSONLoader work

In `E:\Git\InscryptionJSONLoader`, which still has the region work uncommitted.

- [ ] Commit and release the region work (2.8.0): the editor depends on it already.
- [ ] `Register(data, directory)` that adds or replaces, for every type, like `RegionSerializeInfo.Register`.
- [ ] Encounters: the missing difficulty and turn fields.
- [ ] Starter decks and tribes: export in the form that loads again.
- [ ] Sigils: `actionOrder` for one sigil only.
- [ ] New loaders: boss, pelt, death card, boon, challenge.

Masks, tribes and tracks cannot be removed through the API, so those are changed in place. Textures are found by file name across all mods and the first one wins: the editor must save every picture with the mod's prefix.

## 7. Choices made here, change them if you disagree

1. The rename waits too: "do not start until told" is read as covering everything.
2. One mod folder for all types instead of one per type.
3. "10 sets of cards … between each of the regions" is read as 10 decks with a version for each region.
4. Bosses are made from fixed building blocks, not from scripts.
