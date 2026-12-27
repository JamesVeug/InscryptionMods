# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

**MoreTotems**: a BepInEx 5 plugin for *Inscryption* that adds custom totem pieces for Act 1: bottoms (the base, which decides what a card gets) and tops (the head, which decides which card gets it, and when). It was called MoreTotemBottoms until 2026-12-26. Both can be extended, also from other mods: `TotemBottoms.Add` and `TotemTops.Add`.

The git root is the parent folder, which holds several independent mods. Each has its own `.csproj`, `Plugin.cs` and Thunderstore `manifest.json`; there is no solution file and no shared code.

## The API this needs

A released InscryptionAPI; tested with 2.24.1, which `manifest.json` asks for. The API has custom totem tops (`TotemManager.NewTopPiece`) but **no custom totem bottoms**, so this mod has its own (`TotemBottoms`).

Until 2026-12-27 the mod needed an unreleased build of the API's `feature/TribeRulebook` branch for those. James then chose to have them in the mod instead. They were written anew, because the branch's `BuildPhase` patch is a long copy of the game's code.

The project references the API straight from the profile it builds for, and `Assembly-CSharp` from the game. **There is no `libs` folder, on purpose: do not add one.**

## Build

```
dotnet build                                    # also deploys to the Default profile and starts the game
dotnet build -p:DeployToThunderstore=false      # compile and package only
dotnet build -p:ThunderstoreProfile=MyProfile   # another profile
```

There are no tests and no linter. The csproj follows `ZergMod.csproj` (`E:\Git\InscryptionStarCraftMods\InscyptionZergMod`), so every successful build:

1. Creates `bin/Thunderstore`, whose contents are zipped to upload the mod. Every configuration writes there, so build a release with `-c Release`.
2. Copies the mod to the profile. **This force-closes a running Inscryption.**
3. Starts the game with that profile (`-p:LaunchInscryption=false` skips this).

**`bin/PlayTest` is for playing by hand** without touching the real save: a local, git-ignored folder laid out like a profile. `play.ps1` in it copies the last build there and starts the game. It holds copies of the `Default` profile's API, DebugMenu, JSONLoader and StarCraft mods (for their starter decks, page 2 of the deck screen), its own `Save` folder, and a plugin (`source/`) that makes every base the woodcarver offers a double sigil and opens the woodcarver with F8 on the map. The copies are not updated when those mods are. `old-api-2.13.1` in it is the same setup from before the bottoms moved into this mod, with the only fixed build of that API branch.

- `Assembly-CSharp` comes from the installed game (found through Steam's registry key; override with `-p:InscryptionDir=`) and is publicized at build time, so private game members are used directly.
- The version is in both `manifest.json` (`version_number`) and `Plugin.PluginVersion`.

## Testing in the game

`E:\Git\InscryptionMCP` is a harness that launches Inscryption and plays Kaycee's Mod through MCP tools. Read its `README.md` first. From this repo, call its tools with Git Bash:

```
/e/Git/InscryptionMCP/scripts/mcp.sh game_launch '{"plugins": ["JamesGames-MoreTotems"]}'
/e/Git/InscryptionMCP/scripts/mcp.sh test_event '{"event": "woodcarver"}'      # from the map: the event that offers totem pieces
/e/Git/InscryptionMCP/scripts/mcp.sh read_log '{}'
```

- It takes mods from the `Default` profile. To leave that alone, make a separate folder holding a `BepInEx` with that profile's `core`, `patchers`, `monomod/API_dev-API` and `plugins/API_dev-API`, and this mod, and point `INSCRYPTION_PROFILE_PATH` at it (with backslashes). `-p:ThunderstoreProfileDir=<folder>` deploys there. **Without `Assembly-CSharp.APIPatcher.mm.dll` in `monomod` nothing fails visibly, but modded cards and sigils never reach the game.**
- **Copy `core` from the current profile, not from an older BepInEx pack.** When BepInEx does not load, neither does the harness's save isolation, and the game runs on the player's real save.
- The woodcarver mixes the game's own bases with this mod's, so it can take several visits or seeds until a double sigil base is offered.
- The API puts custom challenges on the second page of the challenge screen, which `run_start` does not reach. Use `menu_click` instead: `NEW RUN`, `page right button`, `challenge: Double Sigils`, `continue button`. With a run in progress, option `2` confirms giving it up.
- The harness names a custom top by its number (`totem head: 1002`).
- The harness has no right-click. Raycast from the camera as `InteractionCursor` does to test one.
- Keys typed in another window can reach the game and move its view, also away from the woodcarver's choices. Do not take that for a bug of this mod.
- The harness names a base by its first sigil only, and one without a sigil `None`. Use `screenshot`, or the sigils of a card in battle.
- Unity's own errors are in `%UserProfile%\AppData\LocalLow\Daniel Mullins Games\Inscryption\Player.log`, not in the BepInEx log.
- `Decompiled/Assembly-CSharp/DiskCardGame/` there has the game's code, one file per type (`TotemTriggerReceiver.cs`, `CompositeTotemPiece.cs`, `BuildTotemSequencer.cs`, `CardAbilityIcons.cs`...). It is copyrighted: read it, never copy it into this repo.

## Architecture

`Plugin.Awake` applies every `[HarmonyPatch]` class through `PatchAll`, then registers the bottoms (`CustomTotemBottoms()`, with `TotemBottoms.Add`), the tops (`CustomTotemTops()`, with `TotemTops.Add`) and the challenges (`CustomChallenges()`, with the API's `ChallengeManager.Add`).

Under `Scripts/`, the pieces themselves are apart from the code that makes custom pieces possible. **A new piece gets its own folder in `Tops` or `Bottoms`.** Every file has the namespace `MoreTotems`, whatever its folder: saves name the parameters class with it.

| Folder | Contents |
|---|---|
| `Tops/<name>` | `Blood`, `Bones` |
| `Bottoms/<name>` | `DoubleSigil` (its patches included), and the ones not registered: `GainBones`, `Duplicate`, `StatBuffs` (power and health) |
| `Totems`, `Effects` | What every piece builds on: `TotemTops`, `TotemBottoms`, the save (`SavedTotems`), and the base classes |
| `Challenges` | Kaycee's Mod challenges: `DoubleSigilChallenge` |
| `Patches` | Patches for custom pieces in general, and fixes for the game |
| `Rulebook` | The rulebook's totem pages and the right-click |

### Bottoms

A totem bottom is made of up to three parts, and `TotemBottoms.Add<Trigger, Effect, Piece>(guid, name, model)` takes all of them:

| Part | Base class | Role |
|---|---|---|
| Trigger | `TotemTriggerReceiver` | In battle: reacts when a card of the totem's tribe is drawn or placed on the player's side, and applies the effect |
| Effect | `TotemBottomEffect` | Outside battle: `GetAllOptions` generates the versions the player can be offered; `GetSigils` tells which sigils a version gives; `ModifyCardWithTotem` is what an opponent's card gets |
| Piece | `CompositeTotemPiece` | The 3D model: puts icons on it and makes them glow |

`TotemBottoms.Add<Trigger>(guid, name, description, icon)` is for a bottom with one version: a plain model (the bundle `totembottom_default`) with the icon on it (`TotemBottomIconPiece`), and a page in the rulebook with the description.

**Double sigil is the only registered bottom** and uses all three (`DoubleSigilTrigger`, `DoubleSigilEffect`, `DoubleSigilComponentPiece`), tied together by `DoubleSigilEffectParameters`, which adds `ability2` to the game's single `ability`. The game assumes one sigil per totem, so the rest is patched in:

- `DoubleSigilComponentPiece_Patches` repeats the emission and interactable calls of `CompositeTotemPiece` for the second icon.
- `DoubleSigil_TotemIcons_Patches` gives Act 1 cards a second totem icon. Both are shrunk only while both are shown, so ordinary one-sigil totems look as in the game.
- The model is the prefab `TotemBottomDoubleSigil` in the asset bundle `totembottom_doublesigil`, embedded in the DLL. Its icon objects must be named `IconRenderer1` and `IconRenderer2`.
- `Art/doublesigil_bottom.png` is not used. Double sigil has no rulebook page of its own: a right-click on one of its icons opens that sigil's page.

**The simpler pieces are written but not registered:** `GainBonesTrigger`, `DuplicateTrigger`, and `PowerBuffStatEffect` / `HealthBuffStatEffect` (both on `ABuffStatEffect`, triggers despite the name). Each needs one `TotemBottoms.Add<Trigger>` call with its icon from `Art/`. All four worked in the game on 2026-12-27.

How a custom bottom gets into the game (`TotemBottoms_Patches`):

- `TotemBottoms.InRun` gives the run's bottoms with the custom ones restored (see Saving). Use that, not the game's list.
- **Offers:** each kind of bottom is as likely as all of the game's one sigil bases together.
- **Models** are found by the game under `Prefabs/Items/TotemPieces/TotemBottom_<ID>`, registered with the API's `ResourceBankManager`.
- **Opponents:** the game gives their cards the one sigil without the trigger, so `ModifyOpponentCard` asks the effect instead.

### Tops

An ordinary top is a tribe: cards of it get what the bottom gives when they are drawn. A custom top goes by something else, in one of two ways:

```csharp
// By a condition: otherwise the same as a tribe. Without the last argument: the API's plain top
TotemTops.Add(guid, "Blood", "description shown in the rulebook", icon, card => card.BloodCost > 0, TotemTops.CostModel);

// By a trigger, which picks the moment and the card itself
TotemTops.Add<HunterTop>(guid, "Hunter", "description shown in the rulebook", icon);
public class HunterTop : TotemTopTrigger
```

**Blood** and **Bones** are the registered tops. Both go by a condition: the card costs blood, or bones. James decided on 2026-12-27 that they work like a tribe top. Before that they were triggers: Blood gave it to the card that was sacrificed for, Bones to the card bones were spent on.

- **A condition** answers the bottom's own question, `CardInfo.IsOfTribe`, for the top's tribe. So when a card gets the sigil is up to the bottom, exactly as with a tribe: drawn, or put on the board without being drawn.
- **A trigger** overrides any trigger of the game, or implements an interface of `InscryptionAPI.Triggers`, `IOnCardSacrificed` or `IOnBonesGained` (`TotemTopTriggerInterfaces.cs`; the game has no triggers for those two). It then calls `Give(card)`, for a card in the hand or on the board. Triggers are there for other mods; no top of this mod uses one.
- **James decided on 2026-12-26 that a top always gives the sigil to a card** and never fires the sigil's effect on the spot.
- **Every bottom works with every top, unchanged.** The top's saved ID is a `Tribe` value that no card has, so bottoms do nothing by themselves. A trigger's `Give` calls the bottom's own trigger methods, and `CardInfo.IsOfTribe` is true for that one card while the bottom is asked (`CardOfTotemTribe`).
- That ID is deliberately not registered with `TribeManager`, or other mods would treat it as a real tribe. The API's `CustomIconTotemTopPiece` needs a real tribe, so `TotemTopPiece` is used instead.
- `TotemTops_Patches` answers `IsOfTribe`, puts a top's trigger on the totem, mixes the tops into the woodcarver's offers (each about as likely as a tribe) and drops tops that no longer exist.
- `TotemTops.InRun` gives the run's tops with the custom ones restored (see Saving). Use that, not the game's list.
- With the API's `Top Types = Vanilla` the API loads no custom models, so no custom top is offered. A run that already has one on the table then gets a broken totem.
- **Tops that have to do with a cost share one model**, the coin `TotemTops.CostModel`: the prefab `TotemTop_Cost` in the bundle `totemtop_coin`, embedded in the DLL. `TotemTopPiece` puts the top's icon on its object `Icon`. Blood and Bones use it, with `Art/blood_top.png` and `Art/bones_top.png` (109x149, also embedded).
- A prefab made in the exported Unity project can have the game's own `CompositeTotemPiece` on it, as the coin does. The API then adds no other piece, so the top would have no icon, glow or description. `TotemTops.Add` removes it for that reason.

### Challenges

James decided on 2026-12-27 that challenge code goes through the API (`InscryptionAPI.Ascension.ChallengeManager`).

- **Double Sigils**: every bottom the woodcarver offers is a double sigil. Heads are offered as usual, and Leshy's totems keep their one sigil. `OfferCustomBottoms` in `TotemBottoms_Patches` then draws only from `DoubleSigil.Bottom`.
- It is worth 0 points, because two sigils make a run easier rather than harder.
- The title is part of its saved ID (`GuidManager`), so renaming it switches it off in runs in progress.
- The icons are `Art/doublesigil_challenge.png` and `_activated.png`: 49x49, white on transparent, both embedded. The game colours them; the second holds only what glows when the challenge is on.

### Saving

**The game's own save never holds a custom piece, only pieces the unmodded game knows.** Launching the game without mods uses the same save, and a top or base it does not know locks it at the woodcarver. James decided on 2026-12-27 to keep this simple: it only has to prevent a lock, so do not make the stand-ins smarter.

- **A custom piece the player chooses** goes into the game's list (`RunState.totemTops`, `totemBottoms`) as a random tribe or a random sigil of the game. Bottoms with a sigil of their own, like Double Sigil, do too.
- **The built totem** (`RunState.totems`) has the first top and the first bottom of those lists in place of a custom one. A piece of the game in it stays as it is.
- `SavedTotems` has the real pieces, each with its stand-in, as JSON text in the API's run save. `SavedTotems_Patches` puts them back where the game makes pieces from its own data: at the woodcarver and on the table.
- **A chosen piece is saved when it goes into the woodcarver's inventory** (`CreatePieceInSlot`), not when the offer ends: with James's Unlimited Inscryption the player can choose several.
- The game does not offer a tribe or sigil that is in its lists, so also not one that stands in for a custom piece.
- The API empties its run save when a new run starts in either mode. So starting a Kaycee's Mod run turns the custom pieces of a story run into their stand-ins.
- A run started without the API does not empty it. When the mod returns, a piece in that run can turn into a custom one of the run before, if it is the same as its stand-in.

### Rulebook

James decided on 2026-12-27 that hovering a piece shows no text. A right-click on it opens the rulebook at its page instead.

- `TotemRulebookPages` adds the sections "TOTEM BOTTOMS" and "TOTEM TOPS" at the end of the Act 1 rulebook, with the API's `RuleBookManager`. Bottoms use the look of ability pages (49x49 icon), tops that of boon pages (109x149 icon, on both sides). Pieces other mods add get a page by themselves.
- "TOTEM TOPS" starts with the tribes (`TotemRulebookPages.Tribes`): the game's six, and other mods' tribes that the woodcarver can offer (`tribeChoice`). They all have the same text. It speaks of the totem's owner because the totem of an opponent can have such a top too.
- Pages are looked up by the full ID, section included: the number alone is also the ID of some modded sigil.
- `TotemRulebookInteractable.AddTo` puts a click area around the whole model, on the layer `AlternateInteractable`. Left clicks ignore that layer, so choosing a piece still works. This mod's pieces call it themselves (`DescribedTotemPiece.OpenOnRightClick`); the tribe tops, which are the game's or the API's pieces, get it from `OpenTribePage` in `TotemTops_Patches`.
- For a finished totem the area is on only while the player can play cards, as the game does for its sigil icons (`SetIconInteractable`).

### Things to know when changing pieces

- Triggers mark their card modifications `fromTotem = true`, and most check `card.HasModFromTotem()` so a card is not modified twice (once drawn, once placed). `DoubleSigilTrigger` checks for the abilities instead.
- The flip animation plays once per card name per battle (`cardIdsThatHaveShownAnimation`, cleared in `OnBattleEnd`); later cards get the effect without it.
- A piece's name and the plugin's GUID are part of its saved ID (`GuidManager`), and saves name the parameters class with its namespace and assembly. Renaming any of these or no longer registering a piece loses that piece in runs in progress: its stand-in takes its place.
- A base of the game with another mod's sigil still locks the game when that mod is removed and this one is too.
- A base whose sigil no longer exists locks the game at the woodcarver. `RemoveMissingTotemBottoms_Patch` prevents that: it drops such bases just before the woodcarver lays the pieces out. One that is already on the table stays there and gives nothing.
- The save also remembers every learned sigil, and `GenerateTotemChoices` throws on one whose mod was removed. The API prevents that (`FixMissingAbilityInfo` in its `TotemManager`), but leaves such sigils in the list the game counts. With fewer real ones left than bottoms to offer (up to three), the method's `while` loop never ends and **the game freezes**. That takes a save with few learned sigils, so mostly an early story one. `MissingLearnedSigils_Patch` hides the missing ones while it runs and puts the save's list back after, so nothing is lost if the mod returns. Still needed with API 2.24.1: checked on 2026-12-27 by running the method outside the game, not in it. It can go once the API takes them out of the list itself.
- An exception in the woodcarver's coroutines (`BuildTotemSequencer`) shows in two ways. In `FillInventorySlots` it kills the coroutine and **the game is locked**. So does one in a prefix of `BuildTotem`. In `NewPiecePhase`, `GetAllOptions` included, it is swallowed without a log line and the woodcarver just leaves without offering anything.
- `TotemSlotsFull_Patch` fixes a hard lock of the base game: with all seven slots full the woodcarver gives a card, placed relative to its table, and opening the deck view moves that table away. Looking at the deck while it talks put the card off screen. Nothing is logged when this happens.
- Never shuffle with `List.Sort` and a random comparer: the game's Mono throws on some seeds. `DoubleSigilEffect` uses a seeded shuffle.
