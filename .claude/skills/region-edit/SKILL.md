---
name: region-edit
description: Change an Inscryption region (map) that is open in the region editor - its props and their random values, map picture, light, fog, particles, sound, bosses, encounters, cards, items or Leshy's lines. Use when the user wants something about a region different.
---

# Edit a region

Open it first (skill `region-open`). `T` is the script from there.

## The loop

1. `region_editor_get '{"fields":["scarceScenery"]}'`: read what you are going to change.
2. `region_editor_list '{"what":"props","search":"tree"}'`: names that exist. Lists: regions, props, particles, fog, sounds, encounters, bosses, cards, terrain, tribes, items.
3. `region_editor_set '{"region":{...}}'`: only the fields you change.
4. Read `unknownNames` in the answer. Then look: `region_editor_view '{"book":false}'` and `$T shot`.

**A list replaces the whole old list.** To add one boss, send all of them. `region_editor_undo` takes back one call.

For long JSON, write it to a file and send `"$(cat change.json)"`.

## Fields

| Field | What it does |
|---|---|
| `boardLightColor`, `cardsLightColor` | The lamp over map and board, and the light on cards in battles. `"#FFB060"` |
| `mapEmissionColor` | Color of the glow. The glow's picture is separate, see below |
| `atmosphere` | `fogEnabled`, `fogProfile`, `fogAlpha` (0 to 1), `dustParticlesDisabled`, `silenceCabinAmbience`. Here you may send only some |
| `mapParticles`, `ambientLoopId` | Snow and the like (a list); the sound of the region (one name) |
| `scarceScenery` | Props in limited numbers: `prefabNames` (one is picked for each place), `minInstances`, `maxInstances`, `radius` |
| `fillerScenery` | Props that fill all space that is left: `prefabNames`, `radius`. A smaller `radius` is more props; below 0.04 is slow |
| `predefinedScenery` | Props at fixed places. Send `[]` to remove those of a copied region |
| `bosses` | One of these waits at the end. `LeshyBoss` and `PirateSkullBoss` are made for the end of a run |
| `encounters`, `bossPrepEncounter` | The battles, and the last one before the boss |
| `dominantTribes`, `likelyCards` | What card choices offer more often |
| `terrainCards` | Boulders and the like on the board. They need the trait Terrain, so only from the list `terrain` |
| `consumableItems` | Items found here |
| `dialogueEvent` | `{"mainLines":["..."],"repeatLines":[["..."],["..."]]}`: the first visit, and one list for each later visit |
| `addToPool` | `false` keeps the region out of runs |
| `name` | Renames it, also in the names of its own props. It has to be free |

**For all props:** `minScale` and `maxScale` (`{"x":width,"y":height}`), `perlinNoiseHeight` (`true`: tall ones stand together), `baseEulers` (turns the model; `x` leans a picture back). Leave both scales out to get the usual size of that prop: from there, multiply. Sizes differ a hundredfold between props, so never copy them from another one.

`tier` does nothing in current versions of the API.

## Pictures and own props

```bash
$T call region_editor_picture '{"path":"C:/full/path/map.png"}'                 # the map. "glow":true for the glow
$T call region_editor_picture '{"tint":"#C0E0FF","brightness":1.2}'             # only change how it looks
$T call region_editor_import '{"path":"C:/full/path/rock.png"}'                 # a prop: PNG, or an AssetBundle of Unity 2019.4
```

- What part of the map picture is visible is in the skill `region-create`, step 2.
- Importing a file with the same name again replaces that prop.
- An AssetBundle that an installed mod has loaded cannot be imported. Name the prop of that mod instead.

Changes are only in the editor until you save (skill `region-save`).
