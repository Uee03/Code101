using System.Collections.Generic;
using System.IO;

namespace Code101.ProjectSetup
{
    /// <summary>Creates folders on disk without overwriting anything and adds ".gitkeep" to empty ones.</summary>
    public static class ProjectFolderCreator
    {
        /// <summary>Placeholder file name. Unity ignores files that start with a dot, so it gets no .meta.</summary>
        public const string PlaceholderFileName = ".gitkeep";

        /// <summary>Creates every missing folder and a placeholder in each empty one. Safe to run repeatedly.</summary>
        /// <param name="assetsPath">Absolute path of the Assets folder.</param>
        /// <param name="relativeFolders">Folders relative to <paramref name="assetsPath"/>.</param>
        /// <returns>How many folders did not exist before the call.</returns>
        public static int Create(string assetsPath, IReadOnlyList<string> relativeFolders)
        {
            int created = 0;
            for (int i = 0; i < relativeFolders.Count; i++)
            {
                string folderPath = Path.Combine(assetsPath, relativeFolders[i]);
                if (!Directory.Exists(folderPath))
                {
                    Directory.CreateDirectory(folderPath);
                    created++;
                }

                AddPlaceholderIfEmpty(folderPath);
            }

            return created;
        }

        private static void AddPlaceholderIfEmpty(string folderPath)
        {
            if (Directory.GetFileSystemEntries(folderPath).Length > 0)
            {
                return;
            }

            File.WriteAllText(Path.Combine(folderPath, PlaceholderFileName), string.Empty);
        }
    }
}
