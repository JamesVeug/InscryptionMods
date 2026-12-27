---
name: region-create
description: Create a new Inscryption region (map) from a theme or idea - design it, draw its map and props, choose light, fog, fights, cards and Leshy's lines, and build it in the region editor. Use when the user asks for a new or themed region, map or biome.
---

# Create a region

Open the editor first (skill `region-open`). `T` is the script from there.

## 1. Decide

Write down one line for each, then start. Ask the user only for what the theme leaves open and matters.

| Part | Decide |
|---|---|
| Name | Also the name of its folder and files. Leshy does not say it by himself |
| Colors | Two or three for the map, one for the light on the table, one for the light on cards |
| Props | One or two that fill the space, two to four landmarks that are rare |
| Fights | Bosses, 4 to 8 encounters, the encounter before the boss |
| Cards | 1 to 3 tribes, likely cards, terrain, items |
| Leshy | 2 to 4 short lines for the first visit, 2 or more later visits |

Names of cards, encounters and so on come from `region_editor_list`, never from memory.

```bash
$T call region_editor_new '{"name":"Sunken Reef"}'
```

## 2. Draw the map

A PNG of 1024x1024, made with Python and Pillow.

- **Only x 690 to 1020 and y 230 to 640 lie flat on the table.** The rolled up ends show what is above and below that. Put details inside, and let the background go on to every edge.
- The path starts at the lower edge (y 640) and goes up. Icons and path are black: keep the middle light enough to read them, without fine black lines.
- The picture stays in place while the path moves on, so do not draw places that belong to one step of it.
- The lamp is dim and falls off to the sides. Draw lighter and with more contrast than you want to see.
- A glow is a second picture of the same size: black where nothing glows.

```bash
$T call region_editor_picture '{"path":"C:/full/path/map.png"}'
$T call region_editor_picture '{"path":"C:/full/path/glow.png","glow":true}'
```

After that, saving the same file again changes the map in the game within a second.

## 3. Make the props

- The game has 35 (`region_editor_list '{"what":"props"}'`): trees, cliffs, mountains, ferns, a palm tree, a treasure chest. Use them where they fit.
- Your own are PNGs with a see-through background, cropped to the drawing, 256 to 512 pixels high. They stand up on the map and lean back a little. Bold shapes and a dark outline read best; they are about 100 pixels high on the screen.

```bash
$T call region_editor_import '{"path":"C:/full/path/coral.png"}'     # answers with the prop's name: "Sunken Reef/coral"
```

**Draw everything yourself.** Do not download pictures, and do not trace or copy official art of a brand: a fan theme gets original drawings.

## 4. Put it together

Send it all with `region_editor_set` (skill `region-edit` has the fields). Leave out `minScale` and `maxScale` for the first try: each prop then gets a size that fits.

```bash
$T call region_editor_set '{"region":{
  "boardLightColor":"#7FD8FF","cardsLightColor":"#5FA8D0",
  "scarceScenery":[{"prefabNames":["Sunken Reef/coral"],"minInstances":6,"maxInstances":10,"radius":0.12}],
  "fillerScenery":[{"prefabNames":["Fern_1"],"radius":0.09}],
  "bosses":["AnglerBoss"]
}}'
```

`unknownNames` in the answer has to be empty.

## 5. Look and correct

Take pictures with the book away, for at least three seeds and at `progress` 0 and 0.6. Check:

- Can you read the path and every icon? If not, make the map lighter or `radius` larger.
- Do props hide the path, or stand far too large or small?
- Does it look like the theme at first sight? The light changes more than anything else.
- Does it still look good next to the red and black of the table?

Two or three rounds are normal. Then save it with the skill `region-save`, which also tests it in a run.
