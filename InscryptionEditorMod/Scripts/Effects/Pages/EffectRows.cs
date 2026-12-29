using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using JLPlugin.Data;
using TMPro;
using UnityEngine;

namespace InscryptionEditorMod.Effects.Pages
{
    /// <summary>
    /// The rows for the fields of one part of an effect. A click gives the ready-made values, and the button at the end shows what is in the file, to type anything.
    /// </summary>
    internal class EffectRows
    {
        private const float Indent = 0.5f;
        private const float ValueLeft = 6.4f;
        private const float ButtonWidth = 1.5f;
        private const float RowHeight = 1.1f;
        private const float RawTextSize = 0.62f;
        private const int MaxTextLength = 5000;

        private readonly PageContent content;
        private readonly EditorBook book;
        private readonly EffectDocument document;
        private readonly EffectGuide guides;

        /// <summary>What expressions can use here.</summary>
        private readonly HashSet<string> variables;

        public EffectRows(PageContent content, EditorBook book, EffectDocument document, HashSet<string> variables)
        {
            this.content = content;
            this.book = book;
            this.document = document;
            guides = document.Owner.Guide;
            this.variables = variables;
        }

        #region Fields

        /// <summary>
        /// All fields of an object. What JSONLoader does not know comes last.
        /// </summary>
        /// <param name="key">Tells this object from others, to remember what is open.</param>
        public void AddFields(Dictionary<string, object> node, Type type, string key, int depth)
        {
            List<EffectField> fields = EffectFields.Of(type);
            foreach (EffectField field in fields.Where(a => guides.IsUsed(type, a) || node.Get(a.Name) != null))
            {
                AddField(node, field, guides.GetField(type, field), $"{key}/{field.Name}", depth);
            }
            foreach (string unknown in node.Keys.Where(a => !fields.Exists(b => string.Equals(a, b.Name, StringComparison.OrdinalIgnoreCase))).ToList())
            {
                content.Item($"{unknown}: {JsonTree.ToText(node[unknown])}", () => Change(() => node.Set(unknown, null)), "JSONLoader does not know this, so it does nothing. It may be a typing error");
            }
        }

        public void AddField(Dictionary<string, object> node, EffectField field, EffectFieldGuide guide, string key, int depth)
        {
            void Set(object value) => Change(() => node.Set(field.Name, value));

            switch (field.Kind)
            {
                case EffectFieldKind.Object:
                    AddObject(node.Get(field.Name), field.Type, guide, key, depth, Set);
                    break;
                case EffectFieldKind.Objects:
                    AddObjects(node, field, guide, key, depth);
                    break;
                case EffectFieldKind.Texts:
                    AddTexts(node, field, guide, depth);
                    break;
                case EffectFieldKind.Flag:
                    AddRow(guide.Label, node.GetFlag(field.Name) == true ? "Yes" : "No", depth, guide.Hint, () => Set(node.GetFlag(field.Name) == true ? null : (object)true));
                    break;
                case EffectFieldKind.CustomActions:
                    AddCustomActions(node.GetObject(field.Name) ?? new Dictionary<string, object>(), key, depth);
                    break;
                default:
                    AddText(node.Get(field.Name), guide, key, depth, a => Set(field.Kind == EffectFieldKind.Number && int.TryParse(a as string, out int number) ? number : a));
                    break;
            }
        }

        private void AddText(object value, EffectFieldGuide guide, string key, int depth, Action<object> set)
        {
            string text = JsonTree.ToText(value);
            bool hasChoices = guide.Presets != null || guide.Names != null || guide.IsPicture;
            string shown = guides.DescribeValue(guide, value);

            // What has no words of its own is shown as it is in the file, on lines of its own because it is often long
            bool isRaw = !string.IsNullOrEmpty(text) && shown == text && (!hasChoices || EffectGuide.IsExpression(text));
            bool open = isRaw || book.IsExpanded(key);
            AddRow(guide.Label, isRaw ? hasChoices ? "Your own" : string.Empty : shown, depth, guide.Hint, hasChoices ? () => ShowChoices(guide, value, set) : (Action)(() => book.ToggleExpanded(key)),
                isRaw ? null : () => book.ToggleExpanded(key));
            if (open)
            {
                AddRawText(text, depth, a => set(string.IsNullOrEmpty(a) ? null : a));
            }
        }

        private void AddObject(object value, Type type, EffectFieldGuide guide, string key, int depth, Action<object> set)
        {
            Dictionary<string, object> node = value as Dictionary<string, object>;
            AddRow(guide.Label, guides.DescribeValue(guide, value), depth, guide.Hint, () => ShowChoices(guide, value, set), () =>
            {
                if (node == null && !book.IsExpanded(key))
                {
                    set(new Dictionary<string, object>());
                }
                book.ToggleExpanded(key);
            });
            if (node != null && book.IsExpanded(key))
            {
                AddFields(node, type, key, depth + 1);
            }
        }

        private void AddObjects(Dictionary<string, object> node, EffectField field, EffectFieldGuide guide, string key, int depth)
        {
            List<object> list = node.GetList(field.Name) ?? new List<object>();
            EffectField first = EffectFields.Of(field.Type)[0];

            // A list of sigils shows the names, a list of slots shows the slots
            EffectFieldGuide item = guide.Presets != null ? guide : guides.GetField(field.Type, first);
            for (int i = 0; i < list.Count; i++)
            {
                int index = i;
                string itemKey = $"{key}/{i}";
                Dictionary<string, object> itemNode = list[i] as Dictionary<string, object> ?? new Dictionary<string, object>();
                string label = guide.Presets != null ? guides.DescribeValue(guide, itemNode)
                    : guides.DescribeValue(item, itemNode.Get(first.Name)) is string name && name != item.Empty ? name : "A list";
                AddItem($"{guide.Label}: {label}", depth, () => Change(() =>
                {
                    list.RemoveAt(index);
                    node.Set(field.Name, list.Count == 0 ? null : list);
                }), "Click for everything about it", () => book.ToggleExpanded(itemKey));
                if (book.IsExpanded(itemKey))
                {
                    AddFields(itemNode, field.Type, itemKey, depth + 1);
                }
            }

            void Add(object value) => Change(() =>
            {
                list.Add(guide.Presets != null ? value : new Dictionary<string, object> { [first.Name] = value });
                node.Set(field.Name, list);
            });
            AddRow(list.Count == 0 ? guide.Label : string.Empty, "Add...", depth, guide.Hint, () => ShowChoices(item, null, Add));
        }

        private void AddTexts(Dictionary<string, object> node, EffectField field, EffectFieldGuide guide, int depth)
        {
            List<object> list = node.GetList(field.Name) ?? new List<object>();
            for (int i = 0; i < list.Count; i++)
            {
                int index = i;
                AddItem($"{guide.Label}: {JsonTree.ToText(list[i])}", depth, () => Change(() =>
                {
                    list.RemoveAt(index);
                    node.Set(field.Name, list.Count == 0 ? null : list);
                }));
            }
            AddRow(list.Count == 0 ? guide.Label : string.Empty, "Add...", depth, guide.Hint, () => ShowChoices(guide, null, a => Change(() =>
            {
                list.Add(a);
                node.Set(field.Name, list);
            })));
        }

        /// <summary>Actions that other mods have added, each with a list of what it is done with.</summary>
        public void AddCustomActions(Dictionary<string, object> node, string key, int depth)
        {
            foreach (string name in node.Keys.ToList())
            {
                List<object> list = node[name] as List<object> ?? new List<object>();
                List<string> known = JSONLoader.API.JSONLoaderAPI.customActionList.Find(a => a.actionName == name)?.fields;
                AddItem(known == null ? $"{name} (its mod is missing)" : name, depth, () => Change(() => node.Set(name, null)));
                foreach (Dictionary<string, object> item in list.OfType<Dictionary<string, object>>())
                {
                    foreach (string field in (known ?? new List<string>()).Union(item.Keys).ToList())
                    {
                        EffectFieldGuide guide = new EffectFieldGuide { Label = Names.Spaced(field), Hint = $"A field of {name}" };
                        AddText(item.Get(field), guide, $"{key}/{name}/{list.IndexOf(item)}/{field}", depth + 1, a => Change(() => item.Set(field, a)));
                    }
                }
            }
            if (JSONLoader.API.JSONLoaderAPI.customActionList.Count == 0 && node.Count == 0)
            {
                content.Note("None of the installed mods has added an action to JSONLoader.");
                return;
            }
            AddRow(string.Empty, "Add...", depth, "Everything that installed mods have added", () => book.Show(new Picker
            {
                Title = "Something of another mod",
                Options = JSONLoader.API.JSONLoaderAPI.customActionList.Select(a => new PickerOption(a.actionName, Names.Spaced(a.actionName), string.Join(", ", a.fields ?? new List<string>()))).ToList(),
                Pick = option => Change(() =>
                {
                    List<object> list = node.GetList(option.Id) ?? new List<object>();
                    list.Add(new Dictionary<string, object>());
                    node.Set(option.Id, list);
                })
            }));
        }

        #endregion

        #region Choices

        /// <summary>
        /// The ready-made values that work with this trigger, and all the names.
        /// </summary>
        private void ShowChoices(EffectFieldGuide guide, object value, Action<object> set)
        {
            if (guide.IsPicture)
            {
                ShowPictures(guide, set);
                return;
            }

            EffectPreset[] presets = (guide.Presets ?? new EffectPreset[0]).Where(a => a.Needs == null || variables.Contains(a.Needs)).ToArray();
            List<PickerOption> options = presets.Select((a, i) => new PickerOption(i.ToString(), a.Label, null)
            {
                Details = a.IsNothing ? null : JsonTree.ToText(a.GetValue("..."))
            }).ToList();
            int count = options.Count;
            if (guide.Names != null)
            {
                options.AddRange(guide.Names());
            }

            Picker picker = new Picker
            {
                Title = guide.Label,
                Options = options,
                IsPicked = id => value != null && (JsonTree.ToText(value) == id || presets.ElementAtOrDefault(int.TryParse(id, out int index) ? index : -1)?.Describe(value) != null),
                Pick = option =>
                {
                    int index = options.IndexOf(option);
                    if (index >= count)
                    {
                        set(guide.FromName == null ? option.Id : guide.FromName(option.Id));
                    }
                    else if (presets[index].Names == null)
                    {
                        set(presets[index].GetValue());
                    }
                    else
                    {
                        ShowNames(presets[index], set);
                    }
                }
            };
            if (options.Count == 0)
            {
                picker.EmptyText = "Nothing yet. Let the player pick a slot first, or let this happen for each of some cards.";
            }
            book.Show(picker);
        }

        /// <summary>The second step for a value with a blank in it.</summary>
        private void ShowNames(EffectPreset preset, Action<object> set)
        {
            book.Show(new Picker
            {
                Title = preset.Label,
                Options = preset.Names(),
                Pick = option => set(preset.GetValue(option.Id))
            });
        }

        private void ShowPictures(EffectFieldGuide guide, Action<object> set)
        {
            Picker picker = OwnFiles.CreatePicker(guide.Label, EditorStorage.GetImages(document.Folder), true, path => set(document.AddActionPicture(path)));
            book.Show(picker);
        }

        #endregion

        #region Rows

        private void Change(Action change)
        {
            document.Change(Refresh.Contents, change);
            book.Rebuild();
        }

        /// <param name="raw">Shows the text of the file below it. Null for no button.</param>
        public void AddRow(string label, string value, int depth, string hint, Action click, Action raw = null)
        {
            content.Add(RowHeight, (page, y) =>
            {
                float left = PageContent.Left + depth * Indent;
                float right = PageContent.Right - (raw == null ? 0f : ButtonWidth);
                page.Text(label, new Rect(left, y, ValueLeft - left - 0.2f, 1f));
                page.Text(value, new Rect(ValueLeft, y, right - ValueLeft, 1f), alignment: TextAlignmentOptions.Right);
                page.Area(new Rect(left, y, right - left, 1f), hint, click).Highlight = click != null;
                if (raw != null)
                {
                    Rect button = new Rect(right + 0.2f, y, ButtonWidth - 0.2f, 1f);
                    page.Text("( )", button, alignment: TextAlignmentOptions.Right, color: PageSurface.FadedInk);
                    page.Area(button, "Type it yourself: a number, a name or an expression between ( )", raw);
                }
            });
        }

        private void AddItem(string label, int depth, Action remove, string hint = null, Action click = null)
        {
            content.Add(RowHeight, (page, y) =>
            {
                float left = PageContent.Left + depth * Indent;
                Rect rect = new Rect(left, y, PageContent.Right - 1.2f - left, 1f);
                page.Text(label, rect);
                if (click != null)
                {
                    page.Area(rect, hint, click);
                }
                Rect cross = new Rect(PageContent.Right - 1f, y, 1f, 1f);
                page.Text("X", cross, alignment: TextAlignmentOptions.Center);
                page.Area(cross, "Remove", remove);
            });
        }

        private void AddRawText(string text, int depth, Action<string> commit)
        {
            float left = PageContent.Left + (depth + 1) * Indent;
            float width = PageContent.Right - left;

            // With space for one more line than there is now
            float height = book.MeasureHeight(text + "\n ", width - 0.4f, RawTextSize) + 0.2f;
            content.Add(height + 0.2f, (page, y) =>
            {
                Rect rect = new Rect(left, y, width, height);
                page.Box(rect, new Color(1f, 0.95f, 0.8f, 0.16f));
                TextMeshPro shown = page.Text(text ?? string.Empty, new Rect(rect.x + 0.2f, rect.y + 0.1f, rect.width - 0.4f, rect.height - 0.2f), RawTextSize, TextAlignmentOptions.TopLeft, wrap: true);
                page.Area(rect, "Click to type. Enter keeps it, Escape does not. Ctrl + V works", () => book.Type(shown, text, commit, MaxTextLength));
            });
        }

        #endregion
    }
}
