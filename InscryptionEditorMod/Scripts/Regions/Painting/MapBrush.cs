using System;
using DiskCardGame;
using InscryptionEditorMod.Editing;
using UnityEngine;

namespace InscryptionEditorMod.Regions.Painting
{
    /// <summary>
    /// Paints on the scroll on the table with the mouse.
    /// </summary>
    public class MapBrush : MonoBehaviour
    {
        private const int RingPoints = 48;
        private const float RingHeight = 0.12f;
        private const float RingWidth = 0.035f;

        private Collider scroll;
        private LineRenderer ring;
        private Vector2 worldSize;
        private Vector2? lastPosition;
        private PaintCanvas painted;
        private Action<Color> pickColor;

        public Brush Brush { get; } = new Brush();

        /// <summary>Paint the parts that glow instead of the map itself.</summary>
        public bool PaintGlow { get; set; }

        /// <summary>The paint page is open.</summary>
        public bool Active { get; set; }

        public bool PickingColor => pickColor != null;

        public static MapBrush Create()
        {
            MapBrush brush = new GameObject("Editor Brush").AddComponent<MapBrush>();
            brush.Build(PaperGameMap.Instance.scrollRenderer as SkinnedMeshRenderer);
            return brush;
        }

        private void Build(SkinnedMeshRenderer map)
        {
            // The scroll as it lies on the table now. The renderer's own mesh is that of the rolled up one
            Mesh mesh = new Mesh();
            map.BakeMesh(mesh);

            GameObject surface = new GameObject("Scroll Surface") { layer = LayerMask.NameToLayer("NonInteractable") };
            surface.transform.SetParent(transform, false);
            surface.transform.SetPositionAndRotation(map.transform.position, map.transform.rotation);
            MeshCollider meshCollider = surface.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = mesh;
            scroll = meshCollider;
            worldSize = MeasureTexture(mesh, surface.transform);

            ring = new GameObject("Ring").AddComponent<LineRenderer>();
            ring.transform.SetParent(transform, false);
            ring.material = new Material(Shader.Find("Sprites/Default"));
            ring.positionCount = RingPoints;
            ring.loop = true;
            ring.widthMultiplier = RingWidth;
            ring.enabled = false;
        }

        /// <summary>
        /// How large the whole texture would be on the table, from two far apart corners of the mesh.
        /// </summary>
        private static Vector2 MeasureTexture(Mesh mesh, Transform transform)
        {
            Vector3[] vertices = mesh.vertices;
            Vector2[] uvs = mesh.uv;
            int low = 0;
            int high = 0;
            for (int i = 1; i < uvs.Length; i++)
            {
                if (uvs[i].x + uvs[i].y < uvs[low].x + uvs[low].y) low = i;
                if (uvs[i].x + uvs[i].y > uvs[high].x + uvs[high].y) high = i;
            }

            Vector3 distance = transform.TransformVector(vertices[high] - vertices[low]);
            Vector2 part = uvs[high] - uvs[low];
            return new Vector2(Mathf.Abs(distance.x / part.x), Mathf.Abs(distance.z / part.y));
        }

        /// <summary>
        /// Takes the color of the next place on the map that is clicked.
        /// </summary>
        public void PickColor(Action<Color> picked) => pickColor = picked;

        public void UpdateBrush(RegionDocument document, bool mouseOnBook, Ray ray)
        {
            PaintCanvas canvas = PaintGlow ? document.Glow : document.Map;
            RaycastHit hit = default;
            bool onMap = Active && !mouseOnBook && scroll.Raycast(ray, out hit, 100f);

            ShowRing(onMap, hit.point);

            if (painted != null && (!Input.GetMouseButton(0) || !Active))
            {
                EndStroke(document);
            }

            if (!onMap)
            {
                lastPosition = null;
                return;
            }

            if (Input.GetMouseButtonDown(0))
            {
                if (PickingColor)
                {
                    Action<Color> picked = pickColor;
                    pickColor = null;
                    picked(canvas.GetColor(hit.textureCoord));
                    return;
                }
                BeginStroke(canvas);
            }

            if (painted != null)
            {
                PaintTo(document, hit.textureCoord);
            }
        }

        public void BeginStroke(PaintCanvas canvas)
        {
            painted = canvas;
            lastPosition = null;
            canvas.BeginStroke();
        }

        public void PaintTo(RegionDocument document, Vector2 position)
        {
            if (lastPosition == position)
            {
                return;
            }

            bool wasEmpty = painted.IsEmpty;
            painted.Stroke(lastPosition ?? position, position, worldSize, Brush);
            lastPosition = position;

            // The first paint on the glow turns it on
            if (wasEmpty != painted.IsEmpty)
            {
                document.ShowGlow();
                document.Changed(Refresh.Textures);
            }
        }

        public void EndStroke(RegionDocument document)
        {
            PaintCanvas canvas = painted;
            Color32[] before = canvas.EndStroke();
            painted = null;
            lastPosition = null;
            document.Remember(() => canvas.RestorePaint(before), canvas.TakePaintSnapshot);
            document.Changed(Refresh.Textures);
        }

        private void ShowRing(bool shown, Vector3 center)
        {
            ring.enabled = shown;
            if (!shown)
            {
                return;
            }

            ring.startColor = ring.endColor = PickingColor || Brush.Mode == BrushMode.Erase ? Color.white : Brush.Color;
            float radius = PickingColor ? 0.08f : Brush.Radius;
            for (int i = 0; i < RingPoints; i++)
            {
                float angle = i * Mathf.PI * 2f / RingPoints;
                ring.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radius, RingHeight, Mathf.Sin(angle) * radius));
            }
        }
    }
}
