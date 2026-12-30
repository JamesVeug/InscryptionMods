using InscryptionEditorMod.Book;
using InscryptionEditorMod.Effects.Pages;

namespace InscryptionEditorMod.Items.Pages
{
    /// <summary>
    /// What Leshy says when the item is found, and the lines in its effect.
    /// </summary>
    internal class ItemLeshyPage : EffectLeshyPage
    {
        private new ItemDocument Document => (ItemDocument)base.Document;

        public override void Build(PageContent content)
        {
            AddField(content, ItemDocument.LeshysText, "First time found", "Said when you find the item for the first time");

            // The file of a bottle does not get the effect
            if (Document.BottledCard == null)
            {
                AddEffectLines(content);
            }
        }
    }
}
