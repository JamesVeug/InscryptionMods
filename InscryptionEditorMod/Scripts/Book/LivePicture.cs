using System;
using UnityEngine;

namespace InscryptionEditorMod.Book
{
    /// <summary>
    /// A picture on a page that something else keeps drawing again.
    /// </summary>
    public class LivePicture : MonoBehaviour
    {
        private Func<Texture> source;
        private Material material;

        public static LivePicture Create(Func<Texture> source, Color color)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            DestroyImmediate(quad.GetComponent<Collider>());

            LivePicture picture = quad.AddComponent<LivePicture>();
            picture.source = source;
            picture.material = quad.GetComponent<Renderer>().material = new Material(Shader.Find("Sprites/Default")) { color = color };
            picture.LateUpdate();
            return picture;
        }

        private void LateUpdate()
        {
            // The old picture is destroyed when there is a new one
            Texture texture = source();
            if (texture != null)
            {
                material.mainTexture = texture;
            }
        }

        private void OnDestroy() => Destroy(material);
    }
}
