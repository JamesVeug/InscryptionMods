Make and edit cards, sigils, tribes, starter decks, encounters and items inside the game, and see every change at once. Pick **Editor** in the menu of Kaycee's Mod. Your runs and your save are not touched.

Everything is saved as [JSONLoader](https://thunderstore.io/c/inscryption/p/MADH95Mods/JSONCardLoader/) files. Players need JSONLoader to use them, but not this editor.

## Start

1. Fill in the **short name** of your mod on the first page. It goes in front of the names of what you make, so they never clash with those of other mods.
2. Pick **Cards**, **Sigils**, **Tribes**, **Starter Decks**, **Encounters** or **Items**.
3. Start with **New**, or **Open...** any that is in the game. Those of the game and of mods open as a copy, the original stays as it is.
4. **Save**. It is in the game right away. The lists in the other menus have your own at the top, also what is open and not saved yet: picking that saves it.

| Key | |
|---|---|
| Tab | Put the book away, or take it out again |
| Ctrl + Z | Undo |
| Ctrl + Y | Redo |
| Ctrl + S | Save |
| Mouse wheel | Turn the page. Next to the book: the size of the pencil |
| Shift + arrow on a slider | Larger steps |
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
- **Leshy**: what he says the first time that the card is offered.
- **Changes**: what it evolves into, leaves behind or has inside. Picking a card adds the sigil it needs for that.

### Portraits

- A portrait is a PNG of 114x94 with a see-through background. With 125x190 it covers the whole card, under the name, the cost and the numbers. Others are made to fit.
- The game shows every portrait as black ink: only the opacity counts, not the color. **Turn into ink** on the Draw page makes ink of a picture in color.
- The emission has the same size and does show its colors. Most cards of the game use white, which the game makes a little green. Dark colors hardly glow, and neither does what has little opacity.
- The Draw page has black and white at 100, 75, 50 and 25%, and any other color. **Pick** takes a color from the picture or from any card on the table.
- **Mirror** repeats what you draw on the other side: X is left and right, Y is top and bottom, XY is both.

### Giant cards

**Giant card** on the Kind page makes one card over Leshy's whole side of the board, like The Moon. It adds everything the game needs for that, and Omni Strike to attack all your cards.

- **The game does not show its portrait yet.** That needs a newer version of the API than 2.24.1. You can already draw or import it, in 256x100, or 275x190 over the whole card, and it is kept in the file.
- Only Leshy can play it, from an encounter, and it has to go in his first slot. So it is not offered, shows no cost, tribe or decals, and always starts on his side in a test battle.
- The Moon and The Limoncello have a moving portrait. A file can only have a picture, so a copy of them needs one of its own.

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
- **Use**: where it can be found, how strong it is, and how much blood or which gems a click on it costs. For bones and energy, use the page Effect: a click only if you have enough, and then less than 0 of them.
- **Leshy**: what he says the first time that the sigil does something, and the lines in its effect: when they are said, by whom, and with which emotion. **Hear it** says a line now.
- **Icons** and **Draw**: draw the icon, or import a PNG of 49x49. Cards of Act 2 have a small one of 17x17, or 22x10 for a sigil that you click. The card shows an icon in black.
- **Sandbox**: a table with the card and a button for everything that can happen to it: draw, play, attack, be hit, die, be sacrificed, a turn that starts or ends, a click. Next to it stands when the sigil did something.
- **Try it**: a battle with the sigil on a card, like that of a card.

Any sigil of a mod that is made with JSONLoader opens as a copy with all it does. Sigils of the game, and those that a mod has in code, can't be read: they only give their name, text and icon.

You can pick the sigil for your cards on their Sigils page.

## Tribes

A card with the icon and the card back lie on the table, both large and as small as in the game, next to the top of the tribe's totem.

- **Tribe**: name, and whether it is offered in a choice between tribes. Cards know the tribe by its name, so it stays once the tribe is saved.
- **Pictures** and **Draw**: draw the icon and the card back, or use your own PNG. The sheet for the icon is 88x142, exactly what fits on a card, so you can use all of it. Your own PNG needs a see-through background, and is moved and made smaller until it fits. The saved icon is 109x149 like those of the game, with an empty edge. The card back is made from the icon until you draw on it: only the middle, which is as large as the icon, or with **Whole card** all of its 125x190, with the frame. Your own PNG of 125x190 is the whole back, any other goes in the middle.
- **Cards**: which of your own cards have the tribe. They change when you save it. You can also pick the tribe for a card on its Kind page in **Cards**.
- **Try it**: a choice that offers the tribe, or a battle with its totem and a deck of cards that have it. Cards of the game can have the tribe only in the test.

The game only offers a tribe in a choice when one of its cards can be found in card choices.

## Starter Decks

The cards of the deck lie on the table. Above them is what players see when they pick a deck for a run: the icon and the small cards of that screen.

- **Deck**: name, and the challenge level that unlocks it. The game only asks for a deck once a player has unlocked a second one of its own.
- **Cards**: any cards of the game and of mods. Click one in the list to add another one of it. Cards of a mod that a player does not have are left out for them.
- **Icon** and **Draw**: draw it, import a picture, or start from the icon of another deck. It is 35x44, and only its shape counts, because the game has one color for all icons.
- **Hands**: ten opening hands, and which cards in them can be played in the first turn. Below that, how often that goes well with each deck of the game.
- **Try it**: a battle of the first region with the deck, plus the pelts or cards and the items that the game adds to a new run. Play the same battle with another deck to compare the results.

The start screen shows cards with their picture for Act 2. A card without one is empty there.

## Encounters

What Leshy plays in the battles of the map. The table shows the plan: a column for every turn, with what can happen to each card below it.

- **Encounter**: its name, and the regions that have it. Leshy picks one of the encounters of the region for each battle.
- **Turns**: the cards of each turn. For every card: the chance that a random card comes instead, and what happens to it when it gets harder: it stays, another card replaces it, or it is left out.
- **Random**: the cards that come by chance.
- **Totem**: the tribe of Leshy's totem in battles where he has one, and the sigils that it never has.
- **Preview**: how strong the encounter is at each difficulty, against what the game expects. Pick a difficulty to see what Leshy plays there. The game says how strong a card is, but not how it adds them up, so the power of an encounter is that of all its cards together.
- **Try it**: a battle against it, saved or not, at any difficulty, with one of the 10 decks or your own, and with a totem if you like. The same seed gives the same cards as the preview.

## Items

What you carry in your pack: an item with an effect, or a card in a bottle. It stands on the table with its model, above its page of the rulebook.

- **Item**: name, which of the two it is, and what the rulebook says.
- **Effect**: what happens when you use it, made of the same parts as a sigil. An item is not a card, so to do something to a card, let it happen for each of your cards, of Leshy's, or of a tribe, or for a random card. The player can't pick a slot for it yet: JSONLoader 2.7.2 stops with an error there. For a bottle: the card in it.
- **Leshy**: what he says when you find it for the first time, and the lines in its effect. **Hear it** says a line now.
- **Use**: whether it is only found in some regions, how rare it is, and its sounds.
- **Look** and **Draw**: one of three stones, and the icon on it. Draw that, or import a PNG of 100x150.
- **Try it**: a battle with the item in your pack. You get it back each time you have used it, and nobody wins or loses. A panel has buttons to use it and to put cards on the table, and says when it did something.

Any item of a mod that is made with JSONLoader opens as a copy with all it does, and so do the bottles of the game. Of other items only the name, texts, icon, sounds and numbers can be copied.

## Your own pictures

Put them in `BepInEx/plugins/MyMod/Import`. The book has buttons that open the folder. Save a picture again in your paint program and it changes while you watch.

## Share your mod

Everything is in `BepInEx/plugins/MyMod`: `Cards`, `Sigils`, `Tribes`, `StarterDecks`, `Encounters` and `Items`. Put those in the plugins folder of your mod and add JSONLoader to its dependencies. `Import` and `TestDecks` are only for you.

Sigils, tribes and cards of other mods are used by name, so add those mods to the dependencies too.

## AI agents

With [InscryptionMCP](https://github.com/JamesVeug/UnityBuildMCP/tree/inscryption) the editor adds tools (`editor_...`) that open, change, try and save all of this. Without it they do nothing.
