using System.Collections.Generic;

namespace Code101.ProjectSetup
{
    /// <summary>The default folder tree that "Code101/Project Setup/Create Folders" builds under Assets.</summary>
    public static class ProjectFolderPlan
    {
        private static readonly string[] _folders =
        {
            "_Project/Animations",
            "_Project/Art/Materials",
            "_Project/Art/Models",
            "_Project/Art/Sprites",
            "_Project/Art/Textures",
            "_Project/Audio/Music",
            "_Project/Audio/Sfx",
            "_Project/Data",
            "_Project/Prefabs",
            "_Project/Scenes",
            "_Project/Scripts/Editor",
            "_Project/Scripts/Runtime",
            "_Project/UI",
            "_Sandbox",
            "ThirdParty",
        };

        /// <summary>Leaf folders relative to Assets, with forward slashes. Parents are created on the way.</summary>
        public static IReadOnlyList<string> Folders => _folders;
    }
}
