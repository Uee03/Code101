using UnityEditor;
using UnityEngine;

namespace Code101.ProjectSetup
{
    /// <summary>Menu entry that builds the default folder tree.</summary>
    public static class ProjectFolderMenu
    {
        /// <summary>Creates the folders from <see cref="ProjectFolderPlan"/> under Assets.</summary>
        [MenuItem("Code101/Project Setup/Create Folders")]
        public static void CreateFolders()
        {
            int total = ProjectFolderPlan.Folders.Count;
            int created = ProjectFolderCreator.Create(Application.dataPath, ProjectFolderPlan.Folders);
            AssetDatabase.Refresh();
            Debug.Log($"Code101 Project Setup: {created} of {total} planned folders were new. "
                + "Existing folders and files were left untouched.");
        }
    }
}
