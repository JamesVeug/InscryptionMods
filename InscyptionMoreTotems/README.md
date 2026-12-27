Adds more custom totem pieces to modify the game. Right-click a piece to read in the rulebook what it does. That works for the tops of the tribes too.

## Totem tops

- **Blood**: your cards that cost blood gain the power of the totem when you draw them.
- **Bones**: your cards that cost bones gain the power of the totem when you draw them.

## Totem bottoms

- **Double Sigil**: gives two sigils.

## Kaycee's Mod challenges

- **Double Sigils**: the woodcarver only offers totem bottoms with two sigils.

## Removing the mod

A run in progress goes on without the mod. Each custom top turns into the top of a random tribe, and each custom bottom into one with a random sigil.

## Add your own totem top

Reference `MoreTotems.dll`, then decide which cards get the power of the totem. They get it when they are drawn, as with the game's own tops. It works with every totem bottom.

```csharp
// In your plugin's Awake. The description is shown in the rulebook. The icon is 109x149, dark on transparent.
// You can also pass a model: your own, or TotemTops.CostModel, a coin for tops that have to do with a cost
TotemTops.Add(PluginGuid, "Giant", "Your cards with 5 or more health gain the power of the totem.", icon, card => card.Health >= 5);
```

A top can also pick the moment itself:

```csharp
TotemTops.Add<HunterTop>(PluginGuid, "Hunter", "When a card of yours kills, it gains the power of the totem.", icon);

public class HunterTop : TotemTopTrigger
{
    public override bool RespondsToOtherCardDie(PlayableCard card, CardSlot deathSlot, bool fromCombat, PlayableCard killer)
    {
        return CanGive(killer);
    }

    public override IEnumerator OnOtherCardDie(PlayableCard card, CardSlot deathSlot, bool fromCombat, PlayableCard killer)
    {
        yield return Give(killer);
    }
}
```

## Add your own totem bottom

This one gives a card 1 health. `ABuffStatEffect` picks the moment; extend `TotemTriggerReceiver` to pick it yourself.

```csharp
// In your plugin's Awake. The description is shown in the rulebook. The icon is 49x49, dark on transparent
TotemBottoms.Add<ToughBottom>(PluginGuid, "Tough", "The card gains 1 health.", icon);

public class ToughBottom : ABuffStatEffect
{
    protected override void AddModToCard(PlayableCard card)
    {
        card.AddTemporaryMod(new CardModificationInfo(0, 1) { fromTotem = true });
    }
}
```

The other `TotemBottoms.Add` is for a bottom with its own model, or one that comes in different versions like Double Sigil.
