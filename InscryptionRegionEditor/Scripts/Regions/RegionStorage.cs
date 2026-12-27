using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Regions;

namespace InscryptionRegionEditor.Regions
{
    /// <summary>
    /// The folder with the player's regions, and the one they put their own images and AssetBundles in.
    /// </summary>
    public static class RegionStorage
    {
        private const string FileSuffix = "_region.jldr2";
        private static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg" };

        // Written by Unity at the start of every AssetBundle
        private const string BundleSignature = "UnityFS";

        // Part of the game's files, but not a region a run can go to
        private const string TestRegion = "!TEST_PART3";

        /// <summary>Every region of the game and of mods.</summary>
        public static List<RegionData> AllRegions => RegionManager.AllRegionsCopy.FindAll(a => a.name != TestRegion);

        public static string ImportFolder
        {
            get
            {
                string path = Path.Combine(Plugin.RegionFolder, "Import");
                Directory.CreateDirectory(path);
                return path;
            }
        }

        public static string GetDirectory(string regionName) => Path.Combine(Plugin.RegionFolder, regionName);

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
        /// The name is used for the folder and the files, and in the names of props.
        /// </summary>
        public static string ToValidName(string text)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            return new string(text.Where(a => !invalid.Contains(a)).ToArray()).Trim().TrimEnd('.');
        }

        /// <summary>
        /// Images the player can use: from the import folder and from the region itself.
        /// </summary>
        public static List<string> GetImages(string regionName)
        {
            return GetFiles(regionName).Where(IsImage).ToList();
        }

        public static bool IsImage(string path) => ImageExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());

        public static List<string> GetAssetBundles(string regionName) => GetFiles(regionName).Where(IsAssetBundle).ToList();

        public static bool IsSameFile(string a, string b)
        {
            return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        }

        private static IEnumerable<string> GetFiles(string regionName)
        {
            IEnumerable<string> files = Directory.GetFiles(ImportFolder, "*", SearchOption.AllDirectories);
            string own = GetDirectory(regionName);
            return Directory.Exists(own) ? files.Concat(Directory.GetFiles(own)) : files;
        }

        private static bool IsAssetBundle(string path)
        {
            using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            byte[] start = new byte[BundleSignature.Length];
            return stream.Read(start, 0, start.Length) == start.Length && System.Text.Encoding.ASCII.GetString(start) == BundleSignature;
        }
    }
}
