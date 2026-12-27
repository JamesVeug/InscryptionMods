Make and edit regions inside the game, next to the map they are shown on. Pick **Region Editor** in the menu of Kaycee's Mod. Your runs and your save are not touched.

Regions are saved as [JSONLoader](https://thunderstore.io/c/inscryption/p/MADH95Mods/JSONCardLoader/) files. Players need JSONLoader 2.8.0 or later to use them, but not this editor.

## What you can change

- **Map**: the picture on the scroll, its tint and brightness, and what glows in the dark. Use the map of another region or your own PNG, or paint on the map.
- **Look**: the light on the table and on cards, fog, dust, particles and sound.
- **Props**: what stands on the map, and the values its random places and sizes come from. Use props of the game, of your mods, or your own.
- **Fights**: which bosses and encounters can appear, and the last battle before the boss.
- **Cards**: tribes, likely cards, terrain and items.
- **Leshy**: what he says when you arrive from another region.

## Make a region

1. Start with **New**, or **Open...** any region. Regions of the game and of mods open as a copy, the original stays as it is.
2. Change it. The map shows everything at once.
3. Press R to see other random maps, or type a seed on the Region page to get the same one again.
4. **Save**. The region can appear in your next run.

| Key | |
|---|---|
| Tab | Put the book away, or take it out again |
| R | Random seed |
| Ctrl + Z | Undo |
| Ctrl + S | Save |
| Mouse wheel | Turn the page, move along the map, or change the size of the brush |
| Shift + arrow on a slider | Larger steps |

Click a number to type it.

## Your own pictures and models

Put them in `BepInEx/plugins/MyRegions/Import`. The Import page has a button that opens the folder.

- **Map**: a PNG of 1024x1024. Save it again in your paint program and the map changes while you watch.
- **Pictures that stand up**: a PNG with a see-through background.
- **Models and particles**: an AssetBundle made with Unity 2019.4.

## Share a region

Every region has its own folder in `BepInEx/plugins/MyRegions`, with everything it needs. Put that folder in the plugins folder of your mod and add JSONLoader to its dependencies.

Props, cards, encounters and bosses of other mods are used by name. Without such a mod the region still works: what is missing is left out, with a warning in the log.

## AI agents

With [InscryptionMCP](https://github.com/JamesVeug/UnityBuildMCP/tree/inscryption) the editor adds tools (`region_editor_...`) that open, change and save regions. Without it they do nothing.
