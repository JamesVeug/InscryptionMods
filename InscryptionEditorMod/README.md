Make and edit cards and regions inside the game, and see every change at once. Pick **Editor** in the menu of Kaycee's Mod. Your runs and your save are not touched.

Everything is saved as [JSONLoader](https://thunderstore.io/c/inscryption/p/MADH95Mods/JSONCardLoader/) files. Players need JSONLoader 2.8.0 or later to use them, but not this editor.

## Start

1. Fill in the **short name** of your mod on the first page. It goes in front of the names of your cards, so they never clash with those of other mods.
2. Pick **Regions** or **Cards**.
3. Start with **New**, or **Open...** any that is in the game. Those of the game and of mods open as a copy, the original stays as it is.
4. **Save**. It is in the game right away.

| Key | |
|---|---|
| Tab | Put the book away, or take it out again |
| Ctrl + Z | Undo |
| Ctrl + S | Save |
| Mouse wheel | Turn the page. Next to the book: the size of the brush or pencil, or in regions the way along the map |
| Shift + arrow on a slider | Larger steps |
| R | Regions: another random map |
| F8 | Stop a test battle |

Click a number to type it.

## Cards

The card lies on the table. Next to it you always see how it looks with an added sigil, without its tail and with its second portrait, and the cards it evolves into, leaves behind and has inside. When a sigil is missing for one of those, it says which.

- **Card**: name, what Leshy says, and where it is found.
- **Stats**: power, health and cost.
- **Sigils** and **Kind**: sigils, hidden abilities, tribes, traits and [giant cards](#giant-cards). The lists to pick from tell what each does, and the boxes at the top show or hide those of the game and those of mods.
- **Pictures**: portrait, emission (what glows when the card gets a sigil), decals and the style of the card.
- **Draw**: draw the portrait and the emission pixel by pixel, or import an image and go on with that.
- **Changes**: what it evolves into, leaves behind or has inside. Picking a card adds the sigil it needs for that.

### Portraits

- A portrait is a PNG of 114x94 with a see-through background. With 125x190 it covers the whole card, under the name, the cost and the numbers. Others are made to fit.
- The game shows every portrait as black ink: only the opacity counts, not the color. **Turn into ink** on the Draw page makes ink of a picture in color.
- The emission has the same size and does show its colors. Most cards of the game use white, which the game makes a little green. Dark colors hardly glow, and neither does what has little opacity.
- The Draw page has black and white at 100, 75, 50 and 25%, and any other color. **Pick** takes a color from the picture or from any card on the table.
- **Mirror** repeats what you draw on the other side: X is left and right, Y is top and bottom, XY is both.

### Giant cards

**Giant card** on the Kind page makes one card over Leshy's whole side of the board, like The Moon. It adds everything the game needs for that, and Omni Strike to attack all your cards.

- Its portrait is 256x100, or 275x190 over the whole card.
- Only Leshy can play it, from an encounter or a boss, and it has to go in his first slot. So it is not offered, shows no cost, tribe or decals, and always starts on his side in a test battle.
- A copy of The Moon or The Limoncello keeps its moving portrait until you give it a picture of its own.

### Try it

Plays a battle with the card as it is now, saved or not. No candle is lost, and nothing of it is kept.

- The card starts in your hand with what it costs, on your side of the board, on Leshy's side, or already evolved.
- Play against dummies (a wall, attackers, fliers, killers) or any encounter of the game and your mods.
- Use only this card, one of 10 decks, or your own. Each deck has a version for every region and for the final boss.
- The same seed draws the same cards, to compare two versions of a card.

## Sigils

A sigil is a list of *when this happens, do that*. It lies on the table on a card, with its page of the rulebook. Next to it you see how it looks when a card gets it from the sacrificial stones or a totem, and after the Mycologists have put two cards together.

- **Sigil**: name, what the rulebook says, and what kind it is: a sigil, a hidden ability, or a number that changes in the game like that of the Ant.
- **Effect**: pick when something happens, for which cards, and what the sigil does then: give cards, damage a slot, change power and health, move, attack, let the player pick a slot... Every field has ready-made choices. **( )** next to it takes any expression, like `([BaseCard.Attack] * 2)`, and there is a list of what can be in one.
- **Use**: where it can be found, how strong it is, and what a click on it costs.
- **Icons** and **Draw**: draw the icon, or import a PNG of 49x49. Cards of Act 2 have a small one of 17x17, or 22x10 for a sigil that you click. The card shows an icon in black.
- **Sandbox**: a table with the card and a button for everything that can happen to it: draw, play, attack, be hit, die, be sacrificed, a turn that starts or ends, a click. Next to it stands what the sigil did, which condition was not true, and what each expression gave.
- **Try it**: a battle with the sigil on a card, like that of a card.

Any sigil of a mod that is made with JSONLoader opens as a copy with all it does. Sigils of the game, and those that a mod has in code, can't be read: they only give their name, text and icon.

A saved sigil can be picked for your cards on their Sigils page.

## Regions

- **Map**: the picture on the scroll, its tint and brightness, and what glows in the dark. Use the map of another region or your own PNG, or paint on the map.
- **Look**: the light on the table and on cards, fog, dust, particles and sound.
- **Props**: what stands on the map, and the values its random places and sizes come from. Use props of the game, of your mods, or your own.
- **Fights**: which bosses and encounters can appear, and the last battle before the boss.
- **Cards**: tribes, likely cards, terrain and items.
- **Leshy**: what he says when you arrive from another region.

## Your own pictures and models

Put them in `BepInEx/plugins/MyMod/Import`. The book has buttons that open the folder. Save a picture again in your paint program and it changes while you watch.

- **Map**: a PNG of 1024x1024.
- **Props**: a PNG with a see-through background that stands up on the map, or an AssetBundle made with Unity 2019.4.

## Share your mod

Everything is in `BepInEx/plugins/MyMod`: `Cards`, `Sigils`, and a folder for each region in `Regions`. Put those in the plugins folder of your mod and add JSONLoader to its dependencies. `Import` and `TestDecks` are only for you.

Sigils, props, cards, encounters and bosses of other mods are used by name, so add those mods to the dependencies too. A region leaves out what is missing, with a warning in the log.

## AI agents

With [InscryptionMCP](https://github.com/JamesVeug/UnityBuildMCP/tree/inscryption) the editor adds tools (`editor_...`) that open, change, try and save all of this. Without it they do nothing.
