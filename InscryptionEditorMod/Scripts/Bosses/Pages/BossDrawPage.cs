using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;
using UnityEngine;

namespace InscryptionEditorMod.Bosses.Pages
{
    /// <summary>
    /// Draws the pictures of the icon on the map, which are next to each other below the sheet to pick one, and the props of a phase.
    /// A prop is on the table while it is drawn, and the camera shows it below the sheet.
    /// </summary>
    public class BossDrawPage : DrawPage
    {
        private const string IconId = "icon";
        private const string PropId = "prop";

        private const int ButtonsPerRow = 6;

        /// <summary>How well the picture before can be seen below the one that is drawn.</summary>
        private const float BeforeStrength = 0.22f;

        /// <summary>The part of the height next to the book for the sheet of an icon.</summary>
        private const float IconPart = 0.62f;

        /// <summary>The same for a prop. The space below it is for the table.</summary>
        private const float PropPart = 0.55f;

        /// <summary>The space for the icon as it moves, if it fits next to the sheet.</summary>
        private const float MinMovingSize = 3f;

        private readonly List<DrawSlot> icons = new List<DrawSlot>();
        private readonly List<DrawSlot> props = new List<DrawSlot>();

        private bool showBefore = true;

        /// <summary>Everything next to the book, to know where the camera has to show the prop.</summary>
        private Vector2 boardSpace;

        private new BossDocument Document => (BossDocument)base.Document;

        private List<string> Icons => Document.Info.mapIcon;

        public override IReadOnlyList<DrawSlot> Slots
        {
            get
            {
                // One to begin with if there is none, and always a new prop
                Fill(icons, Mathf.Max(1, Icons.Count), CreateIconSlot);
                Fill(props, Document.GetProps().Count + 1, CreatePropSlot);
                return icons.Concat(props).ToList();
            }
        }

        private bool DrawsProps => props.Contains(Slot);

        /// <summary>Which picture of the icon or which prop is open.</summary>
        private int Index => DrawsProps ? props.IndexOf(Slot) : icons.IndexOf(Slot);

        private static void Fill(List<DrawSlot> slots, int count, System.Func<int, DrawSlot> create)
        {
            while (slots.Count < count)
            {
                slots.Add(create(slots.Count));
            }
            slots.RemoveRange(count, slots.Count - count);
        }

        /// <summary>
        /// Another phase can have fewer props. Then it is the last one of those, not the icon.
        /// </summary>
        protected override DrawSlot GetOther(string id) => id != null && id.StartsWith(PropId) ? props[Mathf.Max(0, Document.GetProps().Count - 1)] : base.GetOther(id);

        private DrawSlot CreateIconSlot(int index)
        {
            return new DrawSlot(GetId(IconId, index), $"Icon {index + 1}", BossIcon.Size, () => GetIcon(index), a => Document.SetIcon(index, a))
            {
                Hint = "On the map. The game only looks at the shape",
                Folder = () => BossStorage.Folder,
                InkOnly = true,
                Load = BossIcon.LoadInto,
                Read = BossIcon.Load,
                DrawBelow = (board, rect) => DrawBefore(board, rect, index)
            };
        }

        private DrawSlot CreatePropSlot(int index)
        {
            Vector2Int GetSize() => PropPicture.GetSheetSize(Document.GetPropPicture(index)?.Texture);
            return new DrawSlot(GetId(PropId, index), $"Prop {index + 1}", GetSize, () => Document.GetPropPicture(index),
                a => Document.SetPropPicture(index, a == null ? null : PropPicture.MakeSolid(a)))
            {
                Hint = "Stands or hangs around the table in the fight",
                Folder = () => BossStorage.Folder,
                Load = (canvas, picture) => PropPicture.LoadInto(canvas, picture, GetSize()),
                Read = PropPicture.Load
            };
        }

        private static string GetId(string start, int index) => index == 0 ? start : start + (index + 1);

        private EditorPicture GetIcon(int index) => index < Icons.Count ? Document.GetPicture(Icons[index]) : null;

        /// <summary>
        /// Goes to this page with one of the pictures of the icon.
        /// </summary>
        public void OpenIcon(int index) => Open(GetId(IconId, index));

        /// <param name="index">One more than there are is a new one.</param>
        public void OpenProp(int index) => Open(GetId(PropId, index));

        #region On the page

        protected override void AddSlots(PageContent content)
        {
            content.Buttons(
                new PageButton("Icon on the map", () => OpenIcon(0), "Its pictures follow each other on the map") { Active = !DrawsProps },
                new PageButton("Props", () => OpenProp(0), "What stands or hangs around the table in the fight, like the trees of the Prospector") { Active = DrawsProps });
            if (DrawsProps)
            {
                PhaseButtons.Add(content, Book, Document);
                AddPropsRows(content);
            }
            else
            {
                AddIconRows(content);
            }
        }

        private void AddPropsRows(PageContent content)
        {
            int index = Index;
            int count = Document.GetProps().Count;
            List<PageButton> buttons = Enumerable.Range(0, count).Select(i => new PageButton((i + 1).ToString(), () => OpenProp(i), "A prop of this phase") { Active = i == index }).ToList();
            buttons.Add(new PageButton("New", () => OpenProp(count), "Another prop. It comes on the table when you draw something") { Active = index == count });
            for (int i = 0; i < buttons.Count; i += ButtonsPerRow)
            {
                content.Buttons(buttons.Skip(i).Take(ButtonsPerRow).ToArray());
            }

            if (index < count && Document.GetPropPicture(index) is EditorPicture picture)
            {
                List<Vector2Int> sheets = PropPicture.Sheets.ToList();
                Vector2Int size = Slot.Size;
                if (!sheets.Contains(size))
                {
                    sheets.Insert(0, size);
                }
                content.Choice("Sheet", sheets.Select(a => $"{a.x} x {a.y}").ToList(), sheets.IndexOf(size), a => SetSheet(index, picture, sheets[a]),
                    "How many pixels there are to draw on. What is drawn keeps its place and size on the table. Click for the next");
            }
        }

        private void SetSheet(int index, EditorPicture picture, Vector2Int size)
        {
            float height = Document.GetProps()[index].height ?? BossProp.DefaultHeight;
            EditorPicture moved = PropPicture.PutOnSheet(picture, size, out float scale);
            Document.SetPropPicture(index, moved, height * size.y * scale / picture.Texture.height);
        }

        private void AddIconRows(PageContent content)
        {
            int index = Index;
            List<PageButton> buttons = new List<PageButton>();
            if (Icons.Count > 0)
            {
                buttons.Add(new PageButton("Copy", () => AddIcon(GetIcon(index)), "Puts the same picture after this one, to change it a little. The icons of the game have four that differ by a few pixels"));
                buttons.Add(new PageButton("New", () => AddIcon(null), "Puts an empty picture after this one"));
                buttons.Add(new PageButton("Take out", RemoveIcon, "Takes this picture out of the icon"));
            }
            else
            {
                buttons.Add(new PageButton("Start with the usual one", StartWithUsual, "Its pictures, to change them. Or just draw on the empty sheet"));
            }
            content.Buttons(buttons.ToArray());
            if (index > 0)
            {
                content.ToolToggle("Picture before", showBefore, a => showBefore = a, "Shows it faintly on the sheet");
            }
        }

        private void AddIcon(EditorPicture picture)
        {
            int next = Index + 1;
            Document.AddIcon(picture ?? BossIcon.CreateEmpty(), next);
            OpenIcon(next);
        }

        private void RemoveIcon()
        {
            int index = Index;
            Document.RemoveIcon(index);
            OpenIcon(Mathf.Clamp(index, 0, Mathf.Max(0, Icons.Count - 1)));
        }

        private void StartWithUsual()
        {
            Document.SetIcons(BossIcon.Usual.Select(a => new EditorPicture(Pictures.Copy(a)) { Drawn = true }));
            Book.Rebuild();
        }

        #endregion

        #region Next to the book

        protected override Vector2 GetCanvasSpace(Vector2 space) => new Vector2(space.x - BoardMargin * 2f, space.y * (DrawsProps ? PropPart : IconPart) - BoardMargin);

        public override void DrawBoard(PageSurface board, Vector2 space)
        {
            boardSpace = space;
            base.DrawBoard(board, space);
            if (!DrawsProps)
            {
                DrawIcons(board, space);
            }
        }

        private void DrawBefore(PageSurface board, Rect rect, int index)
        {
            Texture2D before = index > 0 && showBefore ? GetIcon(index - 1)?.Texture : null;
            if (before != null)
            {
                board.Sprite(PageSurface.ToSprite(before), rect, new Color(1f, 1f, 1f, BeforeStrength), 1);
            }
        }

        /// <summary>
        /// All pictures of the icon below the sheet, to click on, and next to the sheet how they move on the map.
        /// </summary>
        private void DrawIcons(PageSurface board, Vector2 space)
        {
            Rect film = new Rect(BoardMargin, space.y * IconPart + BoardMargin, space.x - BoardMargin * 2f, space.y * (1f - IconPart) - BoardMargin * 2f);
            float left = BoardMargin * 2f + Mathf.Min(GetCanvasSpace(space).x, GetCanvasSpace(space).y);
            float size = space.x - BoardMargin - left;
            if (size >= MinMovingSize)
            {
                IconPreview.DrawMoving(board, new Rect(left, BoardMargin, size, size + IconPreview.LabelHeight), Document);
            }
            if (Icons.Count > 0)
            {
                IconPreview.DrawPictures(board, film, Document, Index, OpenIcon, () => AddIcon(null));
            }
        }

        /// <summary>
        /// While a prop is drawn it is in the middle of the space below the sheet. That is the only place where the table is seen.
        /// </summary>
        /// <returns>False if the table is shown as usual.</returns>
        public bool TryGetCamera(out Vector3 position, out Quaternion rotation)
        {
            if (!DrawsProps || boardSpace == Vector2.zero)
            {
                position = default;
                rotation = default;
                return false;
            }
            BossProp prop = Document.GetProps().ElementAtOrDefault(Index);
            Vector2 middle = new Vector2(boardSpace.x * 0.5f, boardSpace.y * (1f + PropPart) * 0.5f);
            BossTable.GetDrawCamera(prop, BossTable.GetPlace(middle, boardSpace.y), out position, out rotation);
            return true;
        }

        #endregion
    }
}
