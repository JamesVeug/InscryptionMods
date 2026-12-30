Make and edit cards, sigils, tribes, starter decks, encounters, items, masks, bosses and regions inside the game, and see every change at once. Pick **Editor** in the menu of Kaycee's Mod. Your runs and your save are not touched.

Everything is saved as [JSONLoader](https://thunderstore.io/c/inscryption/p/MADH95Mods/JSONCardLoader/) files. Players need JSONLoader 2.8.0 or later to use them, but not this editor.

## Start

1. Fill in the **short name** of your mod on the first page. It goes in front of the names of what you make, so they never clash with those of other mods.
2. Pick **Regions**, **Cards**, **Sigils**, **Tribes**, **Starter Decks**, **Encounters**, **Items**, **Masks** or **Bosses**.
3. Start with **New**, or **Open...** any that is in the game. Those of the game and of mods open as a copy, the original stays as it is.
4. **Save**. It is in the game right away.

| Key | |
|---|---|
| Tab | Put the book away, or take it out again |
| Ctrl + Z | Undo |
| Ctrl + Y | Redo |
| Ctrl + S | Save |
| Mouse wheel | Turn the page. Next to the book: the size of the brush or pencil, in regions the way along the map, or the size of the mask |
| Shift + arrow on a slider | Larger steps |
| R | Regions: another random map |
| F8 | Stop a test battle |

**Save**, **Undo** and **Redo** are also at the top of every page.

Click a number to type it.

## Cards

The card lies on the table. Next to it you always see how it looks with an added sigil, without its tail and with its second portrait, and the cards it evolves into, leaves behind and has inside. When a sigil is missing for one of those, it says which.

- **Card**: name, and where it is found.
- **Stats**: power, health and cost.
- **Sigils** and **Kind**: sigils, hidden abilities, tribes, traits and [giant cards](#giant-cards). The lists to pick from tell what each does, and the boxes at the top show or hide those of the game and those of mods.
- **Pictures**: portrait, emission (what glows when the card gets a sigil), decals and the style of the card.
- **Draw**: draw the portrait and the emission pixel by pixel, or import an image and go on with that.
- **Face** and **Lines**: for a [talking card](#talking-cards).
- **Leshy**: what he says the first time that the card is offered.
- **Changes**: what it evolves into, leaves behind or has inside. Picking a card adds the sigil it needs for that.

### Portraits

- A portrait is a PNG of 114x94 with a see-through background. With 125x190 it covers the whole card, under the name, the cost and the numbers. Others are made to fit.
- The game shows every portrait as black ink: only the opacity counts, not the color. **Turn into ink** on the Draw page makes ink of a picture in color.
- The emission has the same size and does show its colors. Most cards of the game use white, which the game makes a little green. Dark colors hardly glow, and neither does what has little opacity.
- The Draw page has black and white at 100, 75, 50 and 25%, and any other color. **Pick** takes a color from the picture or from any card on the table.
- **Mirror** repeats what you draw on the other side: X is left and right, Y is top and bottom, XY is both.

### Talking cards

**Make it talk** on the Face page gives a card a face that moves instead of a portrait. The card on the table blinks and says its lines while you edit it.

- The face is made of PNGs of 114x94 that lie over each other: the face, the eyes open and closed, the mouth open and closed, and two emissions. Import them, or draw them on the Draw page, where you see the other parts too. Unlike a portrait, a face shows its own colors.
- **Emotions** are other faces. They only need the pictures that are different, for example the eyes. `[e:Anger]` in a line changes to that face.
- **Voice**: one of the game, or a short sound of your own (OGG, WAV or MP3) in the import folder. It plays for every letter.
- **Lines**: pick when it talks: drawn, played, attacked, sacrificed, picked for an event on the map, or drawn against one of the bosses. **Hear it** says the lines now. "The next time" is for when it happens again.
- In a battle with a boss, a card that is drawn only says what it has for that boss.
- The game remembers what a card has said before, also in later runs. The first lines come once, then those of the next times.
- It is saved in a second file, `<name>_talk.jldr2`, next to the one of the card. Comments in a file that you wrote yourself stay until you change something about the talking.
- A copy of the Stoat or another talking card has its faces, its voice and its lines. Conversations between two cards are left out.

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

A sigil is a list of *when this happens, do that*. It lies on the table on a card, with its page of the rulebook. Next to it you see how it looks when a card gets it from the sacrificial stones or a totem, on the totem itself, and on a card of Act 2.

- **Sigil**: name, what the rulebook says, and what kind it is: a sigil, a hidden ability, or a number that changes in the game like that of the Ant.
- **Effect**: pick when something happens, for which cards, and what the sigil does then: give cards, damage a slot, change power and health, move, attack, let the player pick a slot... Every field has ready-made choices. **( )** next to it takes any expression, like `([BaseCard.Attack] * 2)`, and there is a list of what can be in one.
- **Use**: where it can be found, how strong it is, and what a click on it costs.
- **Leshy**: what he says the first time that the sigil does something, and the lines in its effect: when they are said, by whom, and with which emotion. **Hear it** says a line now.
- **Icons** and **Draw**: draw the icon, or import a PNG of 49x49. Cards of Act 2 have a small one of 17x17, or 22x10 for a sigil that you click. The card shows an icon in black.
- **Sandbox**: a table with the card and a button for everything that can happen to it: draw, play, attack, be hit, die, be sacrificed, a turn that starts or ends, a click. Next to it stands what the sigil did, which condition was not true, and what each expression gave.
- **Try it**: a battle with the sigil on a card, like that of a card.

Any sigil of a mod that is made with JSONLoader opens as a copy with all it does. Sigils of the game, and those that a mod has in code, can't be read: they only give their name, text and icon.

A saved sigil can be picked for your cards on their Sigils page.

## Tribes

A card with the icon and the card back lie on the table, both large and as small as in the game, next to the top of the tribe's totem.

- **Tribe**: name, and whether it is offered in a choice between tribes and as a totem top. You can always change the name. The id is what cards know the tribe by, so it stays once the tribe is saved.
- **Pictures** and **Draw**: draw the icon and the card back, or use your own PNG. The sheet for the icon is 88x142, exactly what fits on a card, so you can use all of it. Your own PNG needs a see-through background, and is moved and made smaller until it fits. The saved icon is 109x149 like those of the game, with an empty edge. The card back is made from the icon until you draw on it: only the middle, which is as large as the icon, or with **Whole card** all of its 125x190, with the frame. Your own PNG of 125x190 is the whole back, any other goes in the middle.
- **Cards**: which of your own cards have the tribe. They change when you save it. You can also pick the tribe for a card on its Kind page in **Cards**.
- **Try it**: a choice that offers the tribe, or a battle with its totem and a deck of cards that have it. Cards of the game can have the tribe only in the test.

The game only offers a tribe in a choice when one of its cards can be found in card choices.

## Starter Decks

The cards of the deck lie on the table. Above them is what players see when they pick a deck for a run: the icon and the small cards of that screen.

- **Deck**: name, and the challenge level that unlocks it.
- **Cards**: any cards of the game and of mods. Click one in the list to add another one of it. Cards of a mod that a player does not have are left out for them.
- **Icon** and **Draw**: draw it, import a picture, or start from the icon of another deck. It is 35x44, and only its shape counts, because the game has one color for all icons.
- **Hands**: ten opening hands, and which cards in them can be played in the first turn. Below that, how often that goes well with each deck of the game.
- **Try it**: a battle of the first region with the deck, plus the pelts or cards and the items that the game adds to a new run. Play the same battle with another deck to compare the results.

The start screen shows cards with their picture for Act 2. A card without one is empty there.

## Regions

- **Map**: the picture on the scroll, its tint and brightness, and what glows in the dark. Use the map of another region or your own PNG, or paint on the map.
- **Look**: the light on the table and on cards, fog, dust, particles and sound.
- **Props**: what stands on the map, and the values its random places and sizes come from. Use props of the game, of your mods, or your own.
- **Fights**: which bosses and encounters can appear, and the last battle before the boss.
- **Cards**: tribes, likely cards, terrain and items.
- **Leshy**: what he says when you arrive from another region, the first time and later. **Hear it** says the lines now.

## Encounters

What Leshy plays in the battles of the map. The table shows the plan: a column for every turn, with what can happen to each card below it.

- **Encounter**: its name, and the regions that have it. Leshy picks one of the encounters of the region for each battle.
- **Turns**: the cards of each turn. For every card: from and up to which difficulty it comes, the chance that a random card comes instead, and what replaces it when it gets harder.
- **Random**: the cards that come by chance.
- **Totem**: the tribe of Leshy's totem in battles where he has one, and the sigils that it never has.
- **Rare**: cards that have to be unlocked first, and what only Act 3 uses.
- **Preview**: how strong the encounter is at each difficulty, against what the game expects. Pick a difficulty to see what Leshy plays there. The game says how strong a card is, but not how it adds them up, so the power of an encounter is that of all its cards together.
- **Try it**: a battle against it, saved or not, at any difficulty, with one of the 10 decks or your own, and with a totem if you like. The same seed gives the same cards as the preview.

A saved encounter can also be picked on the page Fights of a region.

## Bosses

The boss at the end of a region. The table shows what players see: the mask, the candles, the light, what stands around the table, and the cards at the start.

- **Boss**: its name, its icon as it moves on the map, and the regions that have it. The icon is one or more PNGs of 49x49 that follow each other. Only their shape counts.
- **Look**: for each phase the mask, the music and a second loop below it, the light, the fog, and light like under water. In a later phase everything is as before until you change it.
- **Props**: for each phase what stands or hangs around the table: something of the game, like the trees of the Prospector, and as many props of your own as you like. Draw one or import a PNG, then set its place, its size, how it is turned, and from where it comes in when the phase starts.
- **Draw**: draw the pictures of the icon and watch it move. Click on one at the bottom to draw it, with the one before showing through. Or draw a prop, and see it on the table below the sheet.
- **Phases**: one to three candles. Each phase has its own encounter, or goes on with the one before. Below it is what happens when the phase starts, from top to bottom: clear the board, clear the cards behind Leshy's, replace cards, add cards, or change the scales.
- **Cards**: what lies on the table when the battle starts.
- **Leshy**: what he says before the mask is on, at the start, when a candle goes out, when the new phase is ready, and when you lose or win, for the first fight and for later ones. **Hear it** says the lines now.
- **Try it**: the whole battle, from any phase, only the introduction, or only the change to a phase. With one of the 10 decks or your own, as large as it is at that point of a run.

The Prospector, the Angler, and the Trapper and the Trader open as a copy that is as close as these parts allow. What the game has only for them stays with them: the pickaxe, the hooks that take your cards, and the trade. Leshy, Royal and bosses that a mod has in code can't be copied.

To meet a boss in a run, save it and pick it on the page **Fights** of a region. Runs that you have already started keep the bosses they have. The last boss of a run is always one of the game.

## Items

What you carry in your pack: an item with an effect, or a card in a bottle. It stands on the table with its model, above its page of the rulebook.

- **Item**: name, which of the two it is, and what the rulebook says.
- **Effect**: what happens when you use it, made of the same parts as a sigil. An item is not a card, so to do something to a card, let the player pick a slot, or let it happen for each of your cards, of Leshy's, or of a tribe. For a bottle: the card in it.
- **Leshy**: what he says when you find it for the first time, and the lines in its effect. **Hear it** says a line now.
- **Use**: whether it is only found in some regions, how rare it is, and its sounds.
- **Look** and **Draw**: one of three stones, and the icon on it. Draw that, or import a PNG of 100x150.
- **Try it**: a battle with the item in your pack. You get it back each time you have used it, and nobody wins or loses. A panel has buttons to use it and to put cards on the table, and says what the item did, step by step.

Any item of a mod that is made with JSONLoader opens as a copy with all it does, and so do the bottles of the game. Of other items only the name, texts, icon, sounds and numbers can be copied.

A saved item can be picked on the page Cards of a region.

## Masks

What Leshy puts on his face for a fight or an event. The mask hangs above the table: hold the mouse button next to the book to turn it, and use the mouse wheel to make it larger.

- **Mask**: its name, whose mask it is instead of, and how often he wears it:
  - **Always** replaces the mask of the game. When more masks do that for the same one, only the one that is loaded last is seen.
  - **Sometimes**: each time he picks one of the mask of the game and all masks that are worn sometimes. If another mask always replaces it, this one never comes.
  - **Only from code** is a new mask next to those of the game. Nothing puts it on by itself, and no JSONLoader file can: that takes a mod with code, see below.
- **Look**: a flat mask, or the carved model of one of the game's masks.
- **Draw**: the mask as you see it from the front, so what you draw is where you see it. On a flat mask the eraser makes a hole, and with a low opacity it is see-through. On a model the eraser brings back the wood, with a low opacity its grain stays visible, and what you draw next to the mask is left out.
- **Try it**: Leshy puts it on, right across the table. Or play the fight or the event where he wears it, saved or not.

| Mask | Worn |
|---|---|
| Prospector | In his fight, and when you choose a boulder |
| Angler | In his fight |
| Trapper, Trader | The first and the second half of the fight in the snow. Also when you buy or trade pelts, until you have won that fight |
| Woodcarver | When you build a totem |
| Doctor | The Mycologists, when they make one card of two |

### Pictures of masks

- For a flat mask, a PNG of 1000x1350 with a see-through background has the right shape. Another shape is stretched to it. Everything see-through is a hole, so leave holes for his eyes: a new mask has them in the right place. What is half see-through shows his face behind it.
- On the Draw page a flat mask is 222x300. You can also import a larger picture and draw on that: only what you change gets coarser.
- For a model, a picture that you import on the Draw page goes on the front of it. The sides and the back keep the wood.
- **Picture** on the Look page takes the whole texture of a model, for those who paint it in another program. Save a mask that you have drawn something on to get a PNG to start from.

### Masks for mods with code

JSONLoader puts its own name in front of that of a new mask. To have Leshy put on `MyMod_Clown`:

```csharp
var mask = GuidManager.GetEnumValue<LeshyAnimationController.Mask>("MADH.inscryption.JSONLoader", "MyMod_Clown");
LeshyAnimationController.Instance.PutOnMask(mask);
```

## Your own pictures and models

Put them in `BepInEx/plugins/MyMod/Import`. The book has buttons that open the folder. Save a picture again in your paint program and it changes while you watch.

- **Map**: a PNG of 1024x1024.
- **Props**: a PNG with a see-through background that stands up on the map, or an AssetBundle made with Unity 2019.4.
- **Music of a boss**: OGG, WAV or MP3.

## Share your mod

Everything is in `BepInEx/plugins/MyMod`: `Cards`, `Sigils`, `Tribes`, `StarterDecks`, `Encounters`, `Items`, `Masks`, `Bosses`, and a folder for each region in `Regions`. Put those in the plugins folder of your mod and add JSONLoader to its dependencies. `Import` and `TestDecks` are only for you.

Sigils, props, cards, encounters, masks and bosses of other mods are used by name, so add those mods to the dependencies too. A region, an encounter or a boss leaves out what is missing, with a warning in the log.

## AI agents

With [InscryptionMCP](https://github.com/JamesVeug/UnityBuildMCP/tree/inscryption) the editor adds tools (`editor_...`) that open, change, try and save all of this. Without it they do nothing.
