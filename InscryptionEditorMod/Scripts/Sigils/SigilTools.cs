using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using JLPlugin.Data;

namespace InscryptionEditorMod.Sigils
{
    /// <summary>
    /// What agents can do with a sigil. They get and send the file as it is.
    /// </summary>
    internal class SigilTools : EffectTools<SigilDocument>
    {
        protected override Type DataType => typeof(SigilData);
        protected override string NameField => "name";
        protected override string[] Texts { get; } = { "name", "description" };
        protected override string[] FileFields { get; } = { "texture", "pixelTexture" };

        public SigilTools(Func<SigilDocument> getDocument) : base(getDocument)
        {
        }

        public override string SetPicture(AgentArguments arguments)
        {
            string id = arguments.Has("slot") ? arguments.Text("slot") : "icon";
            bool small = string.Equals(id, "pixel", StringComparison.OrdinalIgnoreCase);
            if (!small && !string.Equals(id, "icon", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"A sigil has no picture {id}. It has icon and pixel");
            }

            EditorPicture picture = null;
            if (!arguments.Flag("remove"))
            {
                string path = CheckFile(arguments.Text("path"));
                picture = EditorPicture.Load(path, small ? Document.PixelSize : SigilDocument.IconSize) ?? throw new ArgumentException($"{path} is not a PNG or JPG");
            }
            if (small)
            {
                Document.SetPixelIcon(picture);
            }
            else
            {
                Document.SetIcon(picture);
            }
            return picture == null ? null : $"{id}, {picture.Texture.width} x {picture.Texture.height}";
        }

        public override void AddStatus(Dictionary<string, object> status)
        {
            status["pictures"] = new[] { ("icon", Document.Icon), ("pixel", Document.PixelIcon) }.Where(a => a.Item2 != null).Select(a => a.Item1).ToList();
            status["testCard"] = Document.TestCard;
            if (Document.Missing != null)
            {
                status["missing"] = Document.Missing;
            }
            if (Document.Problem != null)
            {
                status["problem"] = Document.Problem;
            }
        }
    }
}
