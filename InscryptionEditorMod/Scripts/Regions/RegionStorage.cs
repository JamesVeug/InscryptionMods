using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Regions;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Regions
{
    /// <summary>
    /// The folder with the player's regions. Every region has its own folder in there.
    /// </summary>
    public static class RegionStorage
    {
        private const string FileSuffix = "_region.jldr2";

        // Written by Unity at the start of every AssetBundle
        private const string BundleSignature = "UnityFS";

        private static string RegionFolder => Path.Combine(Plugin.ModFolder, "Regions");

        public static string GetDirectory(string regionName) => Path.Combine(RegionFolder, regionName);

        public static string GetFilePath(string regionName) => Path.Combine(GetDirectory(regionName), regionName + FileSuffix);

        public static bool IsOwnRegion(string regionName) => File.Exists(GetFilePath(regionName));

        /// <summary>
        /// Keeps a name from replacing a region of the game or of a mod.
        /// </summary>
        public static bool IsFree(string regionName)
        {
            return !IsOwnRegion(regionName) && !RegionManager.AllRegionsCopy.Exists(a => string.Equals(a.name, regionName, StringComparison.OrdinalIgnoreCase));
        }

        /// <returns>What is wrong with the name, or null if a new region can have it.</returns>
        public static string CheckNewName(string regionName)
        {
            if (regionName.Length == 0)
            {
                return "A region needs a name";
            }
            return IsFree(regionName) ? null : $"There is already a region called {regionName}";
        }

        public static string GetFreeName(string wanted)
        {
            string name = wanted;
            for (int i = 2; !IsFree(name); i++)
            {
                name = wanted + i;
            }
            return name;
        }

        /// <summary>
        /// Images the player can use: from the import folder and from the region itself.
        /// </summary>
        public static List<string> GetImages(string regionName) => EditorStorage.GetImages(GetDirectory(regionName));

        public static List<string> GetAssetBundles(string regionName)
        {
            return EditorStorage.GetFiles(GetDirectory(regionName)).Where(IsAssetBundle).ToList();
        }

        private static bool IsAssetBundle(string path)
        {
            using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            byte[] start = new byte[BundleSignature.Length];
            return stream.Read(start, 0, start.Length) == start.Length && System.Text.Encoding.ASCII.GetString(start) == BundleSignature;
        }
    }
}
