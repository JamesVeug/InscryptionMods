using System.Collections.Generic;
using System.Linq;
using InscryptionAPI.Card;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Session;

namespace InscryptionEditorMod.Cards
{
    /// <summary>
    /// What other menus can do with the player's own cards. They are the only ones that can change, because everything else belongs to the game or to a mod.
    /// </summary>
    public static class OwnCards
    {
        public static List<PickerOption> GetOptions() => GameLists.GetCards().FindAll(a => CardStorage.IsOwnCard(a.Id));

        public static List<string> GetWithTribe(string tribe)
        {
            return CardManager.AllCardsCopy.Where(a => CardStorage.IsOwnCard(a.name) && a.tribes.Exists(b => RegionSerializeInfo.EnumToString(b) == tribe)).Select(a => a.name).ToList();
        }

        /// <summary>
        /// Gives a tribe to cards and takes it from others, in their files and in the game.
        /// </summary>
        public static void ChangeTribe(string tribe, IEnumerable<string> give, IEnumerable<string> take)
        {
            foreach (string card in give.ToList())
            {
                SetTribe(card, tribe, true);
            }
            foreach (string card in take.ToList())
            {
                SetTribe(card, tribe, false);
            }
        }

        private static void SetTribe(string name, string tribe, bool has)
        {
            if (!CardStorage.IsOwnCard(name))
            {
                Plugin.Log.LogWarning($"There is no card {name} anymore, so its tribes did not change");
                return;
            }

            CardDocument card = CardDocument.Open(name);
            card.SetTribe(tribe, has);
            card.Save();

            // It can also be open in its own menu, with changes that are not saved
            EditorType menu = EditorSession.Types.FirstOrDefault(a => a is CardEditor && a.IsOpen);
            if (menu?.Document.Name == name)
            {
                ((CardDocument)menu.Document).SetTribe(tribe, has);
            }
        }
    }
}
