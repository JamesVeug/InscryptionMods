using UnityEngine;

namespace InscryptionRegionEditor.Book
{
    /// <summary>
    /// A closed stack of paper on a cover, with the looks of the rulebook. The rulebook itself is not used, because it is open and has curved pages.
    /// </summary>
    internal static class BookModel
    {
        private const string RulebookPath = "RuleBook/Anim/PageFlipper/BookOpen/";
        private const float PaperDepth = 0.7f;
        private const float CoverDepth = 0.6f;
        private const float CoverEdge = 1.3f;

        // Where things are in the textures of the rulebook. The empty page lies on its side
        private static readonly Rect PageUv = Rect.MinMaxRect(0.02f, 0.025f, 0.67f, 0.435f);
        private static readonly Rect PaperStackUv = Rect.MinMaxRect(0.02f, 0.84f, 0.38f, 0.97f);
        private static readonly Rect CoverUv = Rect.MinMaxRect(0.015f, 0.035f, 0.605f, 0.81f);
        private static readonly Rect CoverSideUv = Rect.MinMaxRect(0.57f, 0.89f, 0.96f, 0.99f);

        /// <param name="holder">The middle of the page.</param>
        public static void Build(Transform holder, Transform rulebook, int layer)
        {
            Vector2 page = new Vector2(EditorBook.PageWidth, EditorBook.PageHeight);
            Vector2 cover = page + Vector2.one * CoverEdge * 2f;
            AddBox("Paper", holder, 0f, new Vector3(page.x, page.y, PaperDepth), PageUv, true, PaperStackUv, rulebook.Find(RulebookPath + "Paper"), layer);
            AddBox("Cover", holder, PaperDepth, new Vector3(cover.x, cover.y, CoverDepth), CoverUv, false, CoverSideUv, rulebook.Find(RulebookPath + "BookCover03"), layer);
        }

        private static void AddBox(string name, Transform holder, float depth, Vector3 size, Rect frontUv, bool turned, Rect sideUv, Transform like, int layer)
        {
            GameObject box = new GameObject(name) { layer = layer };
            box.transform.SetParent(holder, false);
            box.transform.localPosition = new Vector3(0f, 0f, depth);
            box.AddComponent<MeshFilter>().mesh = CreateBox(size, frontUv, turned, sideUv);
            box.AddComponent<MeshRenderer>().sharedMaterial = like.GetComponent<MeshRenderer>().sharedMaterial;
        }

        /// <summary>
        /// A front and four sides. The back is never seen.
        /// </summary>
        private static Mesh CreateBox(Vector3 size, Rect frontUv, bool turned, Rect sideUv)
        {
            float x = size.x * 0.5f;
            float y = size.y * 0.5f;
            Vector3[] corners =
            {
                new Vector3(-x, -y), new Vector3(-x, y), new Vector3(x, y), new Vector3(x, -y)
            };

            Vector3[] vertices = new Vector3[20];
            Vector2[] uvs = new Vector2[20];
            int[] triangles = new int[30];
            Vector2[] front = GetCorners(frontUv);
            Vector2[] side = GetCorners(sideUv);
            Vector3 back = Vector3.forward * size.z;

            for (int i = 0; i < 4; i++)
            {
                vertices[i] = corners[i];
                uvs[i] = front[turned ? (i + 1) % 4 : i];

                int first = 4 + i * 4;
                Vector3 next = corners[(i + 1) % 4];
                vertices[first] = corners[i] + back;
                vertices[first + 1] = next + back;
                vertices[first + 2] = next;
                vertices[first + 3] = corners[i];
                uvs[first] = side[1];
                uvs[first + 1] = side[2];
                uvs[first + 2] = side[3];
                uvs[first + 3] = side[0];
            }
            for (int face = 0; face < 5; face++)
            {
                int[] order = { 0, 1, 2, 0, 2, 3 };
                for (int i = 0; i < order.Length; i++)
                {
                    triangles[face * 6 + i] = face * 4 + order[i];
                }
            }

            Mesh mesh = new Mesh { vertices = vertices, uv = uvs, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return mesh;
        }

        private static Vector2[] GetCorners(Rect rect)
        {
            return new[]
            {
                new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMin, rect.yMax), new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMax, rect.yMin)
            };
        }
    }
}
