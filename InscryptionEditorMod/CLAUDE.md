# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

An editor inside *Inscryption*, with a menu for each type of thing: **Cards**, **Sigils**, **Tribes**, **Starter Decks**, **Encounters** and **Items**. `PLAN.md` has the other menus; **start one only when James asks for it.** It opens from the menu of Kaycee's Mod only; James decided on 2026-12-28 to leave the main menu alone for now. It saves JSONLoader files, so players need JSONLoader but not this mod.

## Two branches

- **`james/editor-release`** (this one) runs on what is on Thunderstore: **API 2.24.1 and JSONLoader 2.7.2**, the versions in `manifest.json`. James decided on 2026-12-30 which menus it has.
- `james/editor-all` also has Regions, Masks, Bosses and talking cards. It needs the unreleased JSONLoader (`james/extended`) and API (`james/jsonloader_api`). Those menus come back here when both are released.

**Nothing on this branch may need a change of the API or JSONLoader.** What the released ones do wrong or lack is worked around in the editor, left out, or written down below. `git show upstream/master:<file>` in `E:\Git\InscryptionJSONLoader` and `git show Parent/main:<file>` in `E:\Git\InscryptionAPI` have the released code; the folders themselves are on other branches. The csproj references the DLLs that the mod manager has downloaded (its `cache` folder), not those of the `Default` profile: the API there can be a build of James's own.

What the editor does itself because the released JSONLoader can't:

- **`<Menu>/<Type>Loading.cs`** (`CardLoading`, `SigilLoading`, `ItemLoading`, `DeckLoading`, `TribeLoading`, `EncounterLoading`): add a file to the running game or replace what is there, take it out again, and make the file of something that is in the game. Players do not have these, so **a saved file has to work with JSONLoader's own code**: check that with `start --no-editor`.
- **`Editing/JsonFile`**: writes files that its reader takes. It has no `null`, and an empty name of a picture makes a card fail.
- **`Effects/EffectWorkarounds`**: what an effect needs in the file to do what the page shows. `Add` when it is written, `Remove` when it is read, so pages and agents never see it. **A new workaround needs both**, and a file has to come back as it was.
- **`EffectActions`**: the order of the actions, because `actionOrder` of one effect changes it for all.

## Run it

Git Bash, in this folder:

```
scripts/test_game.sh start [mod...]        # builds the editor, starts a test copy of the game with its own save (about 30 s)
scripts/test_game.sh start --no-editor     # only the released API and JSONLoader, with what was saved: what players have
scripts/test_game.sh start --play          # for James to play it: with sound and Leshy's lines, which are silenced otherwise
scripts/test_game.sh call <tool> [json]    # a tool of the editor or of InscryptionMCP
scripts/test_game.sh shot picture.png
scripts/test_game.sh stop
```

- Mods are folder names in the profile. `JamesGames-StarCraftCore JamesGames-ZergMod` give the region Char.
- `call` answers slowly for `test_end_battle` and `battle_end_turn` when they end a test battle: InscryptionMCP waits for a map that does not come. Go on after a few seconds and read `editor_status`.
- `INSTANCE=17 scripts/test_game.sh ...` uses another copy, with its own save and files. 6 and 19 have files that James made.
- `mod_list` has the tools with their arguments. The skills in `.claude/skills` are for regions, so not for this branch.
- **No tool touches the lists and the sliders.** Check changes to those by hand. `editor_draw` draws on the Draw page, with the code that the mouse uses.
- The harness hides what Leshy says. For "Hear it", set `Show = true` under `[Dialogue]` in `Run\BepInEx_P6\config\a.inscryption.control.cfg` of InscryptionMCP.

## Architecture

```
AscensionMenuEntry -> EditorSession.Open -> table scene -> EditorController -> EditorBook
                                                               |
                      BookPage / AgentTools -> EditorType.Document -> what is on the table
```

- **`EditorType`** is one menu: its pages, its agent tools, what it shows on the table and how it is tested. They are listed in `EditorSession.Types`. Each keeps its document open while another menu is used. **Only the folder of a type knows its classes:** `Book`, `Editing` and `Pages` never name a region or card class. The exceptions are `EditorSession.Types` and the lists for agents. `TableMap` gives the throwaway run a map.
- **`EditorDocument`** is what is being edited, in JSONLoader's own class for the file. Names of mods that are not installed stay in it, so opening and saving loses nothing. Every change goes through `Change(refresh, ...)`, or `RememberInfo` and `Changed`: that is what makes undo work and redraws the table. A menu only gives `TakeSnapshot`, which returns what puts everything back; undo takes another one first, and that is redo. `Refresh` says which part, because showing everything is too slow for a slider.
- **`EditorSession`** makes a throwaway Kaycee's Mod run in memory, only to have a table. `SessionPatches` keeps the game and the API from saving, and achievements from unlocking, while it is open; closing loads the real save again. After a change here, compare the hashes of the `.gwsave` files before and after.
- **`EditorBook`** draws a `BookPage` with its own camera, far below the table. A page only lists rows in `Build(PageContent)`; the book splits them over sheets, and `Rebuild()` draws them again. Choices use a `Picker`. `QuickButtons` (Save, Undo and Redo at the top of every page) is an experiment that James may not keep: only `EditorBook` uses it.
- **`GameLists`** has the names to pick from. What the player makes in a menu is also in it before it is saved: a type gives that with `GetOption` and `GetOwnNames`, for the `NameList`s it belongs in. Such a `PickerOption` has `Save`, which the book calls when it is picked. **Code that checks whether a name is in the game has to leave out options with `Save`.**
- **`AgentTools`** has the tools for agents, on the same document; `DocumentTools` is the part that differs per type. InscryptionMCP finds `Plugin.RegisterControlTools` by name, so there is no reference to it.

**Cards:** `CardTable` shows `Preview`, a real `CardInfo` made again at every change, in seven `CardView`s that are always there. The small ones wait until a slider rests. Styles never take back what they did to a card, so a `CardView` makes a new card object when they change. `CardDrawPage` is their Draw page. For the whole card, `CardLayers` works out what the game draws below and above a portrait (the cost lies above it, the heart below). All cards are in one folder, `Cards`, as `<prefix>_<name>_card.jldr2`.

**Sigils:** the document is the JSON of the file itself (`SigilDocument.Tree`, read and written by `JsonTree`), so also fields that JSONLoader does not know survive. What it does is edited with `Effects`, see below. The preview is the real thing: every change writes the sigil to a temporary folder and registers it again (`SigilLoading`), under its own name. `RestoreSaved` puts the saved one back when the menu closes. `SigilTable` shows it on a card, and how it looks from the stones and from a totem: those cards get the same `CardModificationInfo` as in a run, so the game draws them. `SigilTotemView` is a totem of the game's own pieces, `PixelCardView` the card of Act 2. Most cards of Act 1 have no picture there, so that one can be another card (`CreateForAct2`). JSONLoader gives a number no symbol in Act 2. The sandbox (`Testing/SigilSandbox`) is a test battle against nothing with a panel; its buttons (`SandboxCauses`) call the game's own code. All sigils are in one folder, `Sigils`.

**Effects** (`Effects`, for sigils and items): what both have in `abilityBehaviour`. `EffectFields` reads the fields from JSONLoader's classes; `EffectGuide` has their names, explanations and ready-made values (`EffectPresets`), `EffectTriggers` the causes. **A new field or trigger of JSONLoader shows up by itself, but add its explanation there.** `EffectOwner` says what has the effect: for an item, which is not a card, there are other ready-made values (`CardlessPresets`), and what needs a card is left out. `EffectDocument`, `EffectTools` and `EffectSandbox` are the shared halves of the document, the agent tools and the panel. The log of the panel (`SandboxLog`) only knows when an effect started: the released JSONLoader does not tell which condition was not true. `RulebookView` is a page of the rulebook on the table. `EffectLeshyPage` is their page Leshy, with all lines of an effect.

**Items:** as with sigils, the document is the JSON of the file and the preview is the real item, registered from a temporary folder. `ItemTable` lets the game make it in an `ItemSlot`. A bottle and an effect exclude each other: the effect stays in the document until it is saved, but the file of a bottle does not get it. `ItemSandbox` runs next to the test battle: it puts the item back in the pack after every use, and the scale back when it tips over, so the battle never ends by itself. Its panel is at the left, because the pack is at the right, and it goes away while a slot has to be picked. All items are in one folder, `Items`.

**Tribes:** `TribeTable` shows the icon on a card, the card back, and the totem top that the API makes (`TotemTopView`). The tribe is not in the game before it is saved or tested, so `PreviewIcon` draws the icon on the cards of the table. `TribeIcon` has the size of the icon: what is drawn is 88 x 142, the middle of the file of 109 x 149. James decided on 2026-12-29 that the sheet is exactly what a card shows, so nobody has to know where on it to draw: do not bring back a larger sheet with a frame on it. What is picked is moved or made smaller to fit; an icon that is only opened stays as it is until something is drawn. `Name` (`<prefix>_<id>`) is what cards and runs refer to: it follows the displayed name until the first save and never changes after that. `TribeDocument.Cards` are the player's own cards that have the tribe; saving the tribe writes the changed ones through `OwnCards`. For a test, cards get the tribe only in `CardManager.AllCardsCopy`, which `EndTest` makes again. `TribeBack` makes the card back from the icon and it is saved as a file, because the one that JSONLoader makes has the icon 4 pixels to the right and 16 lower than the game. James decided on 2026-12-29 to leave JSONLoader as it is. On opening, a back that is still the made one counts as none, so it follows the icon. A back is always one picture of 125 x 190: the sheet for its middle is a window on it (`LoadMiddle` leaves out the paper of the empty back, `CopyMiddle` puts it back and leaves the rest alone), so nothing about it has to be saved. James decided on 2026-12-29 that it opens on the middle, with Whole card for all of it. All tribes are in one folder, `Tribes`.

**What Leshy says** (`Pages/LeshyPage`): every menu whose files have lines of his has the page **Leshy** with all of them, and no other page shows them. James decided on 2026-12-30 that it has only the names of the lines, their texts and buttons: no notes, no sentences for an empty list. **What needs explaining goes in a hint.** A menu makes a subclass that lists its lines with `AddLine` (one text) or `AddLines` (texts after each other). A menu without lines gets no empty page: Tribes, Starter Decks and Encounters have none in their files. In the effect of a sigil or an item the action `showMessage` is such a line, so the page Effect only shows where in the effect it comes.

**Starter decks:** `StarterDeckTable` shows the cards in `CardView`s, and `StartScreenView` the icon and the small cards, made of the objects of the game's own start screen. `NewRun` lets the game itself make a new run with the deck, in the throwaway run, so its pelts and items count too. `OpeningHands` draws with the game's `Deck.GetFairHand`. `TestBattle.Deck` is for a menu that tries a whole deck instead of a card.

**The table of the cards** (`Cards/CardStage`, for every menu that shows cards) has the light, the camera and the places of `CardView`s.

**Drawing** (`Drawing`, for every menu): `DrawPage` draws on a `PixelCanvas`, on the `EditorBook.Board`: a page surface in the space left of the book. A menu makes a subclass that lists its pictures as `DrawSlot`s: size, where the picture is kept, what lies below and above it, ink only or not. Setting one has to be an undo step of the document. The eraser takes away from the pixels as they were when the stroke began (`BeginStroke`), so going over the same place twice in one stroke does not erase more. Pictures (`EditorPicture`) never change, another picture is another object, so undo can go back. `PictureFiles` is the list to import one.

**Tests of something else than one card:** `TestBattle` can have a title, a list of cards for the deck, a totem, the items in the pack, cards on the player's side, and an event of the map (`Event`) that is played instead of a battle. `TestSetup.Event` says which one the player wants. An event ends when the game goes back to the map (`TestPatches`), and the result is the cards it gave.

**Encounters:** `EncounterDocument.Preview` is a real `EncounterBlueprintData`, made from the unsaved file by `EncounterLoading`. `EncounterPlan.Build` lets the game's own code make the turn plan of it, with the seed and stage of the test, so the preview has the cards of the test battle. `EncounterTable` lays out the plan with the `CardView`s of the cards, on the `CardStage`. `Difficulty` of the document is the number that the file means: that of the map plus what the run adds (`RunState.DifficultyModifier`), while `TestSetup.Difficulty` is without it.

**Test battles:** `TestBench` starts a real battle in the throwaway run and loads the table again after it. `CardEditor.PrepareTest` writes the card to a temporary folder and registers that file, so a test is of what players get; `EndTest` takes it out again. `TestSetup.ApplyLuck` sets the seed, and takes off the number of the place on the map that the game adds to it. Decks are in `Testing/Decks.json`, those of the player in `<mod folder>/TestDecks`.

## Things to know

- **The fonts are plain on purpose.** James asked for legible text over the look of the game (Liberation Sans).
- Saving never overwrites something of the game or of a mod: those open as a copy with a new name.
- The game shows a portrait as black ink (only alpha counts), an emission in its colors, as light on top: white becomes a little green and dark colors hardly show.
- A portrait over the whole card is 127 x 220: the 125 x 190 of the card, an edge of 1 because it lies half a pixel to the side, and 28 empty lines at the top, because the middle of a portrait is 14 above that of the card (`CardShape.CopyWhole`). It needs no style; `FullCardPortrait` stretches a normal portrait.
- A giant card needs three things together: the trait `Giant` (another prefab, `CardSpawner.GiantPlayableCardPrefab`), the hidden ability `GiantCard` (takes Leshy's four slots, so it has to start in his first) and the style `GiantAnimatedPortrait` (the wide face). `CardRules` adds and removes them together. **The game draws no portrait on it**, only the unreleased API does. The page Kind says so.
- The hidden abilities `GiantMoon` and `GiantShip` stop the battle without the moving portrait of that card. `CardRules` takes them off together.
- Pictures are loaded again when another program saves their file. Write them with `EditorPicture.Save`, which remembers what the editor wrote itself. Otherwise every save makes the card "not saved" again and undo has no effect.
- A sigil is known by its GUID and its English name, in cards as `<GUID>_<name>`. JSONLoader splits at the last `_` or `.`, so a name can have neither. Renaming a saved sigil breaks the cards that have it.
- In a sigil file an empty `metaCategories` means the same as none: found everywhere in Act 1.
- The rulebook makes its pages once, when a table is loaded. After a sigil is registered they have to be made again (`SigilEditor.PrepareTest`).
- The rulebook has nothing about tribes and traits. `KindTexts` has what the game's code does with them.
- The look of the camera (`PostProcessingProfile`) is shared by all scenes: change a copy, as `CardTable` does.
- The name of a card file has to end in `_card`: JSONLoader takes files that end in words like `_deck`, `_item` or `_sigil` for something else.
- Refreshing a card must not send translations to JSONLoader, because it keeps every one it gets. `CardDocument.UpdatePreview` only passes the English text.
- The strength of the 10 test decks was never tuned by playing.
- The game throws on a card with a sigil, hidden ability, style or special number of a mod that is not installed. Only the unreleased API leaves those off. The document keeps the names, and `CardView.WithoutMissing` leaves them off the cards on the table.
- The icon of a starter deck is a `SpriteMask` that cuts it out of one color. The API cuts exactly 35x44 out of the picture, so a smaller one has to be padded.
- JSONLoader puts `MADH.inscryption.JSONLoader_` in front of the name of a deck. Saves know the deck by that whole name.
- A deck can be gone when a run with it is retried: the button did nothing then. The unreleased API starts the run with the first deck instead.
- Saving a card or a starter deck under another name writes new files and leaves the old ones, so the game has both.
- `GetFairHand` always gives a card that can be played, if the deck has one that costs no more than a squirrel gives. So the share of playable hands is mostly 100% or 0%, and the number of playable cards says more.
- The battery and the gems in a battle come from the API, not from the test bench.
- The game is a 32-bit program: at about 3.5 GB it hangs. So count what a change leaves behind (`Resources.FindObjectsOfTypeAll`), above all when it makes the API copy its lists. Each change of a sigil copied all of them (`SigilLoading.Change` does it once, and destroys the old copies), and each save of a starter deck left listeners that made the next ones slower (`DeckPatches`).
- InscryptionMCP reads `Opponent.Queue` for `/state`, which takes dead cards out of that list. When it does so while a battle ends, the game can stop there. It is not the editor: wait a moment after `test_end_battle`, above all at a high speed.
- The game ends a battle in the middle of what an item does, as soon as the scale tips over: it only waits for triggers of cards. `ItemSandbox` patches that away while it is there.
- Loading a run while the editor is open (Debug Menu does that at F5 and F9, next to the F8 that ends a test) goes back to the editor instead: `EditorSession.KeepTable` stops every scene that the editor does not load itself. Otherwise the session goes on in that run: nothing is saved, and the camera stays at the cards of the editor.
- A part of an attack (`SlotAttackSequence`) locks the view and leaves it at the scale. Only a whole combat phase unlocks it, so `EffectSandbox.ReturnView` does that after every button.
- `ItemsManager.ActivatingItem` is not true at once after a click on an item. The API first runs what other mods do before an item is used.
- Only `OnActivate` and `OnLoad` ever run for an item, and only a condition or value with `[TriggerCard]` goes through the cards on the table. JSONLoader decides that per part of the effect (`ConfigConsumableItemLogic`).
- A model on the table gets the even light of the cards on the layer `CardRenderPlane`. On another layer it only has the orange lamp.
- **Never destroy a `CardInfo` that came from `CardLoader`.** `CardInfo.Clone` copies the managed part only, so the clone shares its Unity object with the original: destroying it crashes the game later. Its lists are shared too: give a clone a new list instead of changing the one it has.
- The API keeps the numbers of what mods add (tribes, sigils) in the save. Closing the editor loads the real save, so `ModdedNumbers` puts the new ones back in. Without that, a new tribe gets the number of an old one in the next start.
- The game leaves a tribe out of the choices until a card of it can be found in card choices. The tribes of the region come first, so in most regions there is only one place left for others.
- The file of a tribe icon is 109 x 149, but the animals of the game are only 62 to 88 wide in it. A card cuts off the outer 5 pixels, on the left for the first tribe of a card and on the right for the third, and its printed edge covers 6 more. The top of a totem stretches the file over its plate, so it has to be of that size there.
- The game shows the back of a card mirrored. A texture for it has to repeat: with `Clamp`, as `EditorPicture` has, the back is invisible (`CardView.ShowBack`).
- An encounter has no setting to mirror it. The game picks the slots of its cards every turn, and drops the cards that do not fit.
- The game has the power of a card (`CardInfo.PowerLevel`) and what it expects of an encounter (`5 + difficulty * 3`, give or take 4), but not how the power of an encounter is added up: that was in a tool of its Unity project. `EncounterPlan` takes the sum of all cards. By that the encounters of the three regions are 0 to 5 above it at difficulty 1, and most are 5 to 20 above it at 13 and 15.
- In JSONLoader's encounter files an empty `difficultyReplacement` with a `difficultyReq` above 0 means that the card is left out from there on. With 0 nothing happens.
- JSONLoader adds an encounter to the regions before the API makes its copies of them. `EncounterLoading.SetRegions` changes both.

### The released JSONLoader (2.7.2)

- `[BoneAmount]`, `[EnergyAmount]`, `[ScaleBalance]`, `[TurnsInPlay]` and `[Turn]` are texts: "10" is less than "3", and `+` puts them after each other.
- A slot without `index` is no slot, also a random one.
- `activationCost` only works for blood and gems. Below 0, `foils` and `maxEnergy` add instead of taking.
- A part of a clicked sigil or an item that has a condition runs once for each card on the table for which it is true. Whether an item can be used only depends on its first part, and is asked without a card.
- "It is hit" (`OnStruck`) only comes when a card did it, not an item. A card that dies by an item has no `[AttackerCard]`.
- An error in an effect stops the battle: the view stays locked.
- A card that moves to the slot it is already in is taken off the board first, and then that error comes. `EffectWorkarounds` keeps its own slot out of it, except when both slots are random.
- A card in the hand hears the bell, cards that move, direct damage and cards that are drawn, and does what its sigil says then. It has no slot, so what needs `[BaseCard.Slot]` gives that error there. `EffectWorkarounds` guards it.
- `chooseSlots` of an item gives that error too, so the editor does not offer it for items.
- An item without a card and without `abilityBehaviour` stops the loading, so an empty list is written.
- A hidden ability that is made with JSONLoader gives a NullReferenceException on a card that only lies on a table (`ConfigurableSpecial.Start`). It does no harm.
- Its variables, also `[TurnsInPlay]`, are shared by all cards with the sigil.
- A bottle is always called `<name of the card> Bottle`. A starter deck or an item without an icon stops the loading, so an empty icon is written.
- An encounter of a region of a mod depends on which mod loads first.
- An effect on `OnAttack` that attacks, or on `OnMove` that moves its card, never ends. The sandbox stops it, a real battle does not.
- The game only asks for a starter deck from the challenge level that unlocks its own second deck. Decks of mods are on the second page of that screen.
