using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using JLPlugin.Data;
using UnityEngine;

namespace InscryptionEditorMod.Bosses.Pages
{
    /// <summary>
    /// What stands and hangs around the table in a phase: something of the game, and the player's own props with their picture, place and rotation.
    /// </summary>
    public class BossPropsPage : BossPhasePage
    {
        private const float MaxSide = 14f;
        private const float MinHeight = -4f;
        private const float MaxHeight = 10f;
        private const float MaxDepth = 8f;
        private const float MinSize = 0.5f;
        private const float MaxSize = 12f;
        private const float Step = 0.1f;
        private const float AngleStep = 5f;

        private static readonly Dictionary<BossProp.Side, string> Sides = new Dictionary<BossProp.Side, string>
        {
            { BossProp.Side.Below, "Up from below" },
            { BossProp.Side.Above, "Down from above" },
            { BossProp.Side.Left, "From the left" },
            { BossProp.Side.Right, "From the right" },
            { BossProp.Side.Sides, "A half from each side" }
        };

        private readonly BossDrawPage drawPage;

        /// <summary>The prop that shows its values. By its place, because undo makes new lists.</summary>
        private int open;

        /// <summary>It was just opened, so the book has to turn to it.</summary>
        private bool turnToOpen;

        /// <summary>Everything next to the book, to know where the camera has to show the table.</summary>
        private Vector2 boardSpace;

        public override string Title => "Props";

        public BossPropsPage(BossTable table, BossDrawPage drawPage) : base(table)
        {
            this.drawPage = drawPage;
        }

        /// <summary>
        /// Shows the values of a prop.
        /// </summary>
        public void Open(int index)
        {
            open = index;
            turnToOpen = true;
        }

        public override void DrawBoard(PageSurface board, Vector2 space) => boardSpace = space;

        /// <returns>False if the table is shown as usual.</returns>
        public bool TryGetCamera(out Vector3 position, out Quaternion rotation)
        {
            // An undo can have taken away the prop that was open
            List<BossProp> props = Document.HasOwnProps ? Phase.props : null;
            float side = props != null && open >= 0 && open < props.Count ? props[open].position.x : 0f;
            BossTable.GetPropsCamera(side, BossTable.GetPlace(boardSpace * 0.5f, boardSpace.y), out position, out rotation);
            return boardSpace != Vector2.zero;
        }

        public override void Build(PageContent content)
        {
            PhaseButtons.Add(content, Book, Document);

            AddName(content, "Around the table", "Something of the game. Point at one to see it", BossCatalog.GetScenery, BossCatalog.GetSceneryName, a => a.scenery, (a, b) => a.scenery = b);

            content.Heading("Your own props");
            if (IsLater)
            {
                content.Choice("Props", new[] { AsBefore, "Other ones" }, Document.HasOwnProps ? 1 : 0, a => Document.SetOwnProps(a == 1),
                    "Other ones start as a copy of those in the phase before. What you leave as it is stays there when the phase starts");
            }
            if (Document.HasOwnProps)
            {
                for (int i = 0; i < Phase.props.Count; i++)
                {
                    AddProp(content, i);
                }
                content.Buttons(
                    new PageButton("Draw a new one", () => drawPage.OpenProp(Phase.props.Count), "Pixel by pixel"),
                    new PageButton("Add an image...", ShowImages, "A PNG with a see-through background is best. A pixel is solid or not there"));
            }

            List<PageButton> buttons = new List<PageButton> { new PageButton("Import folder", OwnFiles.OpenFolder, "Pictures that you put in here can be used") };
            if (Document.GetProps().Count > 0)
            {
                buttons.Insert(0, new PageButton("Watch them", Table.PlayProps, "They go away and come in again, as at the end and at the start of the fight. Tab closes the book"));
            }
            content.Buttons(buttons.ToArray());
        }

        private void AddProp(PageContent content, int index)
        {
            BossProp Prop() => Phase.props[index];

            bool isOpen = index == open;
            int firstRow = content.Rows.Count;
            EditorPicture picture = Document.GetPicture(Prop().image);
            content.Item($"{(isOpen ? "-" : "+")} Prop {index + 1}: {EditorPicture.Describe(picture, Prop().image)}", () =>
            {
                Document.RemoveProp(index);
                Book.Rebuild();
            }, "Show its values", () =>
            {
                if (isOpen)
                {
                    open = -1;
                }
                else
                {
                    Open(index);
                }
                Book.Rebuild();
            }, () => picture?.Texture, isOpen);
            if (!isOpen)
            {
                return;
            }

            content.Buttons(
                new PageButton("Draw", () => drawPage.OpenProp(index), "Pixel by pixel"),
                new PageButton("Image...", () => PictureFiles.Show(Book, "Picture of the prop", BossStorage.Folder, PropPicture.Load, null, a => Document.SetPropPicture(index, a)), "Another picture for this prop"),
                new PageButton("Copy", () =>
                {
                    Document.CopyProp(index);
                    Open(index + 1);
                    Book.Rebuild();
                }, "Puts the same one next to it"));
            content.Slider("Left and right", () => Prop().position.x, a => Prop().position.x = a, -MaxSide, MaxSide, Step, Refresh.Look, "0 is the middle of the table");
            content.Slider("Up and down", () => Prop().position.y, a => Prop().position.y = a, MinHeight, MaxHeight, Step, Refresh.Look, "0 stands on the table");
            content.Slider("Near and far", () => Prop().position.z, a => Prop().position.z = a, -MaxDepth, MaxDepth, Step, Refresh.Look, "0 is right behind the board. Less is closer to the player, more is closer to Leshy");
            content.Slider("Size", () => Prop().height ?? BossProp.DefaultHeight, a => Prop().height = a, MinSize, MaxSize, Step, Refresh.Look, "How high it is. The player sees 5.5 behind the board");
            content.Slider("Turn", () => Prop().rotation.y, a => Prop().rotation.y = a, -180f, 180f, AngleStep, Refresh.Look, "Around itself. 180 mirrors it");
            content.Slider("Lean sideways", () => Prop().rotation.z, a => Prop().rotation.z = a, -180f, 180f, AngleStep, Refresh.Look, "More than 0 is to the left");
            content.Slider("Lean forward", () => Prop().rotation.x, a => Prop().rotation.x = a, -90f, 90f, AngleStep, Refresh.Look, "Less than 0 is to the player, more is to Leshy");
            content.Choice("Comes in", Sides.Values.ToList(), (int)BossData.Parse<BossProp.Side>(Prop().from), a => Document.Change(Refresh.Look, () => Prop().from = ((BossProp.Side)a).ToString()),
                "When the phase starts. It goes away the same way. Click for the next choice");
            content.KeepTogether(firstRow, turnToOpen);
            content.Space();
            turnToOpen = false;
        }

        private void ShowImages()
        {
            PictureFiles.Show(Book, "Add a prop", BossStorage.Folder, PropPicture.Load, null, picture =>
            {
                Document.AddProp(picture);
                Open(Phase.props.Count - 1);
            });
        }
    }
}
