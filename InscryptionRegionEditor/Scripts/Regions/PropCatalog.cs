using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Regions;
using UnityEngine;

namespace InscryptionRegionEditor.Regions
{
    /// <summary>
    /// Every prop a region can use, from the game and from mods.
    /// </summary>
    public static class PropCatalog
    {
        /// <summary>Pictures lean back, because the map is seen from above.</summary>
        private const float FlatPropLean = 30f;

        /// <summary>How large a prop is made on the map if no region shows how large it should be.</summary>
        private const float UnknownPropSize = 1.4f;

        // Things in the same folder that are not props
        private static readonly string[] Hidden = { "EmptyScenery" };

        public static List<string> GetNames()
        {
            string root = SceneryData.PREFABS_ROOT;
            IEnumerable<string> gameProps = Resources.LoadAll<GameObject>(root.TrimEnd('/')).Select(a => a.name);
            IEnumerable<string> modProps = ResourceBank.instance.resources
                .Where(a => a.asset is GameObject && a.path.StartsWith(root)).Select(a => a.path.Substring(root.Length));
            return gameProps.Concat(modProps).Except(Hidden).Distinct().OrderBy(a => a).ToList();
        }

        public static GameObject GetPrefab(string name) => ResourceBank.Get<GameObject>(SceneryData.PREFABS_ROOT + name);

        /// <summary>
        /// Props come in very different sizes, so new ones get the values of a region that already uses the prop.
        /// </summary>
        public static void CopyUsualValues(string prop, SceneryEntrySerializedInfo scenery)
        {
            SceneryData known = RegionManager.AllRegionsCopy
                .SelectMany(a => a.scarceScenery.Select(b => b.data).Concat(a.fillerScenery.Select(b => b.data)))
                .FirstOrDefault(a => a.prefabNames.Contains(prop));
            if (known != null)
            {
                scenery.minScale = known.minScale;
                scenery.maxScale = known.maxScale;
                scenery.radius = known.radius;
                scenery.perlinNoiseHeight = known.perlinNoiseHeight;
                scenery.baseEulers = known.baseEulers;
                return;
            }

            GameObject prefab = GetPrefab(prop);
            float scale = UnknownPropSize / Mathf.Max(MeasureSize(prefab), 0.001f);
            scenery.minScale = new Vector2(scale, scale) * 0.8f;
            scenery.maxScale = new Vector2(scale, scale) * 1.2f;
            scenery.radius = 0.08f;
            scenery.perlinNoiseHeight = false;
            scenery.baseEulers = prefab.GetComponent<FlatProp>() != null ? new Vector3(FlatPropLean, 0f, 0f) : prefab.transform.localEulerAngles;
        }

        private static float MeasureSize(GameObject prefab)
        {
            float size = 0f;
            foreach (MeshFilter mesh in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mesh.sharedMesh != null)
                {
                    Vector3 scale = mesh.transform == prefab.transform ? Vector3.one : mesh.transform.localScale;
                    size = Mathf.Max(size, Vector3.Scale(mesh.sharedMesh.bounds.size, scale).magnitude);
                }
            }
            return size;
        }
    }
}
