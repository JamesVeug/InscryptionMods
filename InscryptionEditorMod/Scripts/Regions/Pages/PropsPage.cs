using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using UnityEngine;

namespace InscryptionEditorMod.Regions.Pages
{
    /// <summary>
    /// What grows and lies around on the map, and the values its random places and sizes come from.
    /// </summary>
    public class PropsPage : BookPage<RegionDocument>
    {
        // The game never finishes placing props with no space for them, and freezes for a while with too many
        private const float MinRadius = 0.03f;
        private const float MinFillerRadius = 0.04f;
        private const float MaxRadius = 0.4f;
        private const int MaxCount = 100;

        // Lists change when undoing, so the open one is remembered by its place
        private int openScarce = -1;
        private int openFiller = -1;

        public override string Title => "Props";

        public override void Build(PageContent content)
        {
            content.Heading("Here and there");
            List<ScarceSceneryEntrySerializedInfo> scarce = Document.Info.scarceScenery;
            for (int i = 0; i < scarce.Count; i++)
            {
                AddGroup(content, scarce, i, openScarce);
            }
            content.Button("Add props here and there...", () => ShowNew(true), "A few of them, at random places");

            content.Heading("Everywhere else");
            List<SceneryEntrySerializedInfo> filler = Document.Info.fillerScenery;
            for (int i = 0; i < filler.Count; i++)
            {
                AddGroup(content, filler, i, openFiller);
            }
            content.Button("Add props everywhere...", () => ShowNew(false), "Fills all the space that is left, like a forest");

            if (Document.Info.predefinedScenery.Count > 0)
            {
                content.Heading("At fixed places");
                content.Note($"{Document.Info.predefinedScenery.Count} props of the original always stand at the same place.");
                content.Button("Remove them", () => Change(() => Document.Info.predefinedScenery.Clear()));
            }
        }

        private void AddGroup<T>(PageContent content, List<T> list, int index, int open) where T : SceneryEntrySerializedInfo
        {
            T scenery = list[index];
            bool isOpen = open == index;
            string name = scenery.prefabNames.Count == 0 ? "Nothing" : string.Join(", ", scenery.prefabNames.Select(Names.OfProp));

            bool isScarce = scenery is ScarceSceneryEntrySerializedInfo;
            content.Item((isOpen ? "- " : "+ ") + name, () =>
            {
                SetOpen(isScarce, -1);
                Change(() => list.RemoveAt(index));
            }, "Show its values", () =>
            {
                SetOpen(isScarce, isOpen ? -1 : index);
                Book.Rebuild();
            });

            if (isOpen)
            {
                AddValues(content, scenery);
                content.Space();
            }
        }

        private void SetOpen(bool scarce, int index)
        {
            if (scarce)
            {
                openScarce = index;
            }
            else
            {
                openFiller = index;
            }
        }

        private void AddValues(PageContent content, SceneryEntrySerializedInfo scenery)
        {
            content.Button("Props to pick from...", () => ShowProps(scenery), "Each place gets one of these at random");

            if (scenery is ScarceSceneryEntrySerializedInfo scarce)
            {
                content.WholeSlider("At least", () => scarce.minInstances, a =>
                {
                    scarce.minInstances = a;
                    scarce.maxInstances = Mathf.Max(a, scarce.maxInstances);
                }, 0, MaxCount, Refresh.Scenery, "How many there are on the whole map");
                content.WholeSlider("At most", () => scarce.maxInstances, a =>
                {
                    scarce.maxInstances = a;
                    scarce.minInstances = Mathf.Min(a, scarce.minInstances);
                }, 0, MaxCount, Refresh.Scenery, "How many there are on the whole map");
                content.Slider("Space around", () => scarce.radius ?? 0f, a => scarce.radius = a, MinRadius, MaxRadius, 0.005f, Refresh.Scenery, "Keeps other props at a distance");
            }
            else
            {
                content.Slider("Space between", () => scenery.radius ?? 0f, a => scenery.radius = a, MinFillerRadius, MaxRadius, 0.005f, Refresh.Scenery, "Less space is more props");
            }

            // Some props are a hundred times larger than others, so the sliders go by the size it has now
            float max = Mathf.Max(scenery.minScale.x, scenery.minScale.y, scenery.maxScale.x, scenery.maxScale.y, 0.01f) * 2f;
            float step = GetStep(max);
            content.Slider("Smallest width", () => scenery.minScale.x, a => scenery.minScale.x = a, 0f, max, step, Refresh.Scenery, typedMax: max * 100f);
            content.Slider("Largest width", () => scenery.maxScale.x, a => scenery.maxScale.x = a, 0f, max, step, Refresh.Scenery, typedMax: max * 100f);
            content.Slider("Smallest height", () => scenery.minScale.y, a => scenery.minScale.y = a, 0f, max, step, Refresh.Scenery, typedMax: max * 100f);
            content.Slider("Largest height", () => scenery.maxScale.y, a => scenery.maxScale.y = a, 0f, max, step, Refresh.Scenery, typedMax: max * 100f);
            content.Toggle("Hills of height", () => scenery.perlinNoiseHeight ?? true, a => scenery.perlinNoiseHeight = a, Refresh.Scenery, "Tall ones stand together, instead of any height anywhere");

            scenery.baseEulers ??= Vector3.zero;
            content.Slider("Turn forward", () => ToSigned(scenery.baseEulers.x), a => scenery.baseEulers.x = a, -180f, 180f, 5f, Refresh.Scenery, "Some models lie down and need -90 here");
            content.Slider("Turn sideways", () => ToSigned(scenery.baseEulers.z), a => scenery.baseEulers.z = a, -180f, 180f, 5f, Refresh.Scenery);
        }

        private void ShowProps(SceneryEntrySerializedInfo scenery)
        {
            // Undo makes new lists, so find it by its place again
            int scarceIndex = Document.Info.scarceScenery.FindIndex(a => a == scenery);
            int fillerIndex = Document.Info.fillerScenery.IndexOf(scenery);
            Book.Show(Picker.ForList(Book, "Props", GetOptions(), () => scarceIndex >= 0
                ? Document.Info.scarceScenery[scarceIndex].prefabNames
                : Document.Info.fillerScenery[fillerIndex].prefabNames, Refresh.Scenery));
        }

        private void ShowNew(bool scarce)
        {
            Book.Show(new Picker
            {
                Title = "Add a prop",
                Options = GetOptions(),
                Pick = option => Change(() =>
                {
                    SceneryEntrySerializedInfo scenery = scarce
                        ? new ScarceSceneryEntrySerializedInfo { minInstances = 5, maxInstances = 10 }
                        : new SceneryEntrySerializedInfo();
                    scenery.prefabNames = new List<string> { option.Id };
                    PropCatalog.CopyUsualValues(option.Id, scenery);

                    if (scenery is ScarceSceneryEntrySerializedInfo scarceScenery)
                    {
                        Document.Info.scarceScenery.Add(scarceScenery);
                        openScarce = Document.Info.scarceScenery.Count - 1;
                    }
                    else
                    {
                        scenery.radius = Mathf.Max(scenery.radius ?? 0f, MinFillerRadius);
                        Document.Info.fillerScenery.Add(scenery);
                        openFiller = Document.Info.fillerScenery.Count - 1;
                    }
                })
            });
        }

        private List<PickerOption> GetOptions()
        {
            string own = Document.Info.name + "/";
            return PropCatalog.GetNames().OrderByDescending(a => a.StartsWith(own))
                .Select(a => new PickerOption(a, Names.OfProp(a), a.Contains("/") ? $"From {a.Substring(0, a.IndexOf('/'))}" : "From the game", preview: () => PropCatalog.GetPrefab(a))).ToList();
        }

        private void Change(System.Action change)
        {
            Document.Change(Refresh.Scenery, change);
            Book.Rebuild();
        }

        private static float ToSigned(float angle) => Mathf.DeltaAngle(0f, angle);

        private static float GetStep(float max) => Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(max)) - 1f) * 0.5f;
    }
}
