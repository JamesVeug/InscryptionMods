using System.Linq;
using InscryptionEditorMod.Book;

namespace InscryptionEditorMod.Bosses.Pages
{
    /// <summary>
    /// The row to pick a phase, the same on every page that is about one.
    /// </summary>
    internal static class PhaseButtons
    {
        public static void Add(PageContent content, EditorBook book, BossDocument document)
        {
            if (document.Info.phases.Count == 1)
            {
                return;
            }
            content.Buttons(Enumerable.Range(0, document.Info.phases.Count).Select(i => new PageButton($"Phase {i + 1}", () =>
            {
                document.PickPhase(i);
                book.Rebuild();
            }, i == 0 ? "From the start" : i == 1 ? "When the first candle is out" : "When two candles are out")
            {
                Active = i == document.PickedPhase
            }).ToArray());
        }
    }
}
