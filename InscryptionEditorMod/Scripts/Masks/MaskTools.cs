using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Drawing;
using JSONLoader.V2Code;

namespace InscryptionEditorMod.Masks
{
    /// <summary>
    /// What agents can do with a mask.
    /// </summary>
    internal class MaskTools : DocumentTools<MaskDocument, MaskData>
    {
        private const string FrontSlot = "front";
        private const string PictureSlot = "picture";

        private readonly MaskTable table;
        private readonly Action<bool> showOnLeshy;

        protected override string[] FileFields { get; } = { nameof(MaskData.texturePath) };

        protected override string NameField => nameof(MaskData.maskName);

        public MaskTools(Func<MaskDocument> getDocument, MaskTable table, Action<bool> showOnLeshy) : base(getDocument)
        {
            this.table = table;
            this.showOnLeshy = showOnLeshy;
        }

        protected override IEnumerable<(string Field, string Catalog, IEnumerable<string> Names)> GetNames()
        {
            yield return (nameof(MaskData.maskType), "masks", new[] { Document.Info.maskType });
            yield return (nameof(MaskData.modelType), "maskModels", new[] { Document.Info.modelType });
        }

        protected override void Prepare(Dictionary<string, object> sent, MaskData values)
        {
            string[] types = Enum.GetNames(typeof(MaskData.AdditionType));
            if (values.type != null && !types.Contains(values.type))
            {
                throw new ArgumentException($"type has to be {string.Join(", ", types)}");
            }
        }

        protected override object Merge(FieldInfo field, object old, object value, object sent)
        {
            if (field.Name == nameof(MaskData.modelType))
            {
                Document.SwitchLook((string)value);
            }
            return value;
        }

        public override string SetPicture(AgentArguments arguments)
        {
            string slot = arguments.Has("slot") ? arguments.Text("slot") : Document.Shape.IsFlat ? PictureSlot : FrontSlot;
            bool isFront = SameName(slot, FrontSlot);
            if (!isFront && !SameName(slot, PictureSlot))
            {
                throw new ArgumentException($"A mask has no picture {slot}. It has {FrontSlot} (as seen from the front) and {PictureSlot} (cut up like the one of the model)");
            }
            if (arguments.Flag("remove"))
            {
                Document.SetPicture(null);
                return null;
            }

            string path = CheckFile(arguments.Text("path"));
            bool whole = !isFront || Document.Shape.IsFlat;
            EditorPicture picture = EditorPicture.Load(path, whole ? MaskDocument.MaxSize : Document.Shape.SheetSize) ?? throw new ArgumentException($"{path} is not a PNG or JPG");
            if (whole)
            {
                Document.SetPicture(picture);
            }
            else if (Document.Shape.Problem != null)
            {
                throw new InvalidOperationException(Document.Shape.Problem);
            }
            else
            {
                Document.SetPaint(picture);
            }
            return $"{slot}, {picture.Texture.width} x {picture.Texture.height}";
        }

        public override void AddStatus(Dictionary<string, object> status)
        {
            status["picture"] = Document.Paint != null ? "Drawn here" : Document.Picture == null && !Document.Shape.IsFlat ? "The one of the model" : EditorPicture.Describe(Document.Picture, Document.Info.texturePath);
            status["sheet"] = $"{Document.Shape.SheetSize.x} x {Document.Shape.SheetSize.y}";
            status["when"] = Document.IsNew ? "Only when a mod with code puts it on" : MaskCatalog.GetWhere(Document.Info.maskType);
            status["onLeshy"] = table.Worn && !table.TakingOff;
            List<string> others = Document.IsNew ? new List<string>() : MaskCatalog.GetReplacing(Document);
            if (others.Count > 0)
            {
                status["alsoReplacedBy"] = others;
            }
        }

        public override void View(AgentArguments arguments)
        {
            if (arguments.Has("onLeshy"))
            {
                showOnLeshy(arguments.Flag("onLeshy"));
            }
            if (arguments.Has("angle") || arguments.Has("tilt"))
            {
                table.SetAngles(arguments.Has("angle") ? arguments.Number("angle") : 0f, arguments.Has("tilt") ? arguments.Number("tilt") : 0f);
            }
        }
    }
}
