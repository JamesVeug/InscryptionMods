# Plan: from Region Editor to InscryptionEditorMod

**Status 2026-12-30: steps 1 to 9 and the menus Items and Masks are done. Every other menu waits until James asks for it.**

**This branch, `james/editor-release`, only has Cards, Sigils, Tribes, Starter Decks, Encounters and Items**, for the API and JSONLoader that are on Thunderstore. "Done" below is about `james/editor-all`.

Every menu is its own step, in any order, except where "Needs" says otherwise.

| Step | What | Size | Needs | Status |
|---|---|---|---|---|
| 1 | Rename: menu "Editor", project `InscryptionEditorMod` | small | – | done |
| 2 | Shared foundation: the book no longer knows regions | medium | 1 | done |
| 3 | Test bench and the 10 decks | medium | 2 | done |
| 4 | Cards | medium | 3 | done |
| 5 | Encounters | medium | 3 | done |
| 6 | Starter Decks | small | 3 | done |
| 7 | Sigils | large | 4 (its test card) | done |
| 8 | Tribes | small | 4 (its test card) | done, without the list of traits |
| 9 | Bosses | largest | 5, new loader in JSONLoader | done |
| 10 | Regions: play its battles and boss | small | 3 | waits |
| 11+ | The further menus | see below | 3 | waits |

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

- The GUID could still change for free: the mod was never released or deployed to the `Default` profile.
- Test regions in `InscryptionMCP\Run\BepInEx_P6\plugins\MyRegions` must be copied over, not cleaned.
- The menu line stays in Kaycee's Mod only, as decided on 2026-12-28.
- The menu line opens the contents page of the book, with one line for each menu that exists.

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
| Final bosses load the credits or the menu | Done for bosses of a file: `TestPatches` ends the test at `TransitionFromFinalBoss`. Royal has his own version, but he can't be opened or tested |
| Winning can lead to a rare card choice | Skip `PostBattleSpecialNode`, unless the test is of a whole region |
| **Real achievements can unlock** | Block `AchievementManager.Unlock` while the editor is open |
| The save | Already blocked in `SessionPatches`; check it again for every new test |
| Stopping in the middle of a battle | Reload `Part1_Cabin` and keep the document |

Starting is known to work: `TransitionToGameState(GameState.CardBattle, new CardBattleNodeData { blueprint, difficulty })`; `BossBattleNodeData`, `TotemBattleNodeData` and `SpecialCardSequence` for the rest. InscryptionMCP and the Debug Menu do the same.

### The 10 decks

Each deck has four stages, so it can be used as a set of cards for one battle or be grown between the regions. A stage adds to the one before it. They are data files in the mod, not code, and a **make your own** page saves more. "Stage" also sets the difficulty the game would have there.

These are drafts from `InscryptionMCP\STRATEGIES.md`. **They have not been played;** their strength still has to be tuned. `Scripts/Testing/Decks.json` has them as they are now.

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
- **Done (2026-12-28).** Left out: "mirrored or not". The game has nothing like it for encounters: it picks the places of the cards itself, every turn. The game never looks at the difficulty range of a whole encounter either, only at those of its cards.

### Cards
- **Edit:** stats, costs, sigils, tribes, traits, portrait and emission, evolution, ice cube, tail, decals.
- **Test:** the card lies on the table and follows every change. *Try it* puts it in the opening hand with what it costs, against dummies: nothing, a wall, a flier, a killer. Also as a card of Leshy's, evolved at once, and in each of the 10 decks.
- **JSONLoader first:** loading a card again must replace it, not add a second one.

### Sigils
- **Edit:** name, rulebook text, icon, power level, activation cost, and a list of *when this happens → do this* built from JSONLoader's triggers and actions.
- **Test:** a sandbox with the sigil on a test card and a button for each cause: draw, play, attack, be hit, die, sacrifice, start and end of turn, activate. A log shows which trigger ran, which condition failed and what each expression gave.
- **JSONLoader first:** loading a sigil again must replace it; one sigil's `actionOrder` changes the order for all sigils (a bug).
- **Done 2026-12-28.** JSONLoader has it on its branch `james/editor-sigils`.

### Bosses
- **Edit:** candles, an encounter per phase, mask, music, table scenery, dialogue, starting cards, and what happens between phases (from a fixed list: clear the board, replace cards, add cards, change the scales).
- **Test:** start at any phase, with any of the 10 decks at the stage before the boss. Watch only the introduction or one phase change. Skip dialogue.
- **JSONLoader first:** a new `_boss.jldr2` with one general opponent and battle sequence. Bosses are C# classes today; nothing loads them from a file. Tricks as special as the pickaxe or the moon remain C#.
- **Done 2026-12-30.** JSONLoader has it on its branch `james/extended`. Only the Prospector, the Angler, and the Trapper and the Trader open as a copy, without what only their code does. Dialogue is not skipped in a test, only what leads up to a later phase.

### Starter Decks
- **Edit:** cards, icon, name, unlock level.
- **Test:** draw ten opening hands and show how often one is playable. Play region 1 battles with it, **with the pelts and items the game adds to a new run**. Compare with the game's own decks on the same seed.
- **JSONLoader first:** exported decks are written in a form that it cannot load again; loading twice adds a duplicate.

### Tribes
- **Edit:** name, icon, card back for a choice of this tribe, whether it can be offered in card choices and as a totem top. Traits are only a name, so they are a list on the same page.
- **Test:** the icon on a card, large and at the size of the game; a card choice by tribe that offers it; a battle with a totem of that tribe and a deck of cards that have it.
- **Done 2026-12-28**, except traits. JSONLoader and the API have it on their branches `james/editor-tribes`.
- **JSONLoader first:** export in the form that loads again. The API cannot remove a tribe, so changing one replaces its pictures in place.

### Regions (exists)
- **Test, new:** *Try it* plays any of its encounters, its boss or its totem battle at the right stage, and walks the map with battles that can be skipped.
- Warn before testing a region without terrain cards: a battle there can crash.

## 5. Ten more menus

Suggested in this order. The first five already have a loader in JSONLoader.

| # | Menu | Supported by | How it is tested |
|---|---|---|---|
| 1 | **Items** (done) | JSONLoader | On the table in your pack: use it in a battle against dummies, as often as you like |
| 2 | **Talking Cards** (done, as two pages of Cards) | JSONLoader | The card in the hand; buttons for each line, face and event |
| 3 | **Masks** (done 2026-12-29) | JSONLoader | Leshy puts it on, across the table; turn it around |
| 4 | **Music** (gramophone tracks) | JSONLoader | Play, loop point, volume; hear it under a battle |
| 5 | **Translations** | JSONLoader | Switch the language and see the text on card, rulebook and dialogue; list what is missing |
| 6 | **Dialogue** | API (`DialogueManager`) | Leshy says each line at the table, with its face, letters and camera |
| 7 | **Pelts** | API (`PeltManager`) | Trapper and trader open with it: price, and the cards it buys |
| 8 | **Death Cards** | API (`DeathCardManager`) | Build the face live; meet it in a battle, or draw it |
| 9 | **Boons** | API (`BoonManager`) | Start a battle with it, and again without it, on the same seed |
| 10 | **Challenges** | API (`ChallengeManager`) | On the challenge screen, then a battle with it on. Effects need a fixed list, like the sigil actions |

6 to 10 need a new loader in JSONLoader. Left out for now: totem tops, map events, slot changes, custom costs.

## 6. JSONLoader work

In `E:\Git\InscryptionJSONLoader`, which still has the region work uncommitted.

- [ ] Commit and release the region work (2.8.0): the editor depends on it already.
- [x] `Register(data, directory)` that adds or replaces: regions and cards.
- [ ] The same for every other type.
- [x] Starter decks: `Register` that replaces, and export in the form that loads again.
- [x] Encounters: the missing difficulty and turn fields, `Register`, and links to regions whichever loads first.
- [x] Tribes: that export, `Register`, a field for totem tops and one for the displayed name.
- [x] Masks: `Register`, and the names of masks and models of mods that load later.
- [x] Sigils: `actionOrder` for one sigil only, `Register`, and a log of what a sigil does (`ConfigilLog`).
- [x] Items: `Register`, own names for bottles, cards of mods that load later, picking a slot, and export in the form that loads again.
- [x] A new loader for bosses.
- [ ] New loaders: dialogue, pelt, death card, boon, challenge.

Masks, tribes and tracks cannot be removed through the API, so those are changed in place. Textures are found by file name across all mods and the first one wins: the editor must save every picture with the mod's prefix.

## 7. Choices made here, change them if you disagree

1. One mod folder for all types instead of one per type.
2. "10 sets of cards … between each of the regions" is read as 10 decks with a version for each region.
3. Bosses are made from fixed building blocks, not from scripts.
