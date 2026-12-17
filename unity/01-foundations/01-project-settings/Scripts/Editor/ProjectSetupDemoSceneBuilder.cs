using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Code101.ProjectSetup
{
    /// <summary>Builds the Project Setup demo scene by code.</summary>
    public static class ProjectSetupDemoSceneBuilder
    {
        private const string DefaultScenePath = "Assets/Code101/ProjectSetup/Demo/ProjectSetupDemo.unity";
        private const string DemoTitle = "Project Settings demo: static state and Domain Reload";

        private static readonly string[] _instructions =
        {
            "1. Press Play: ScoreCounterDemo adds 1 point in Start, so the score is 1.",
            "2. Press \"Add 1 point\" a few times, then stop Play Mode.",
            "3. Edit > Project Settings > Editor > Enter Play Mode Settings: tick it, choose \"Do not reload Domain\".",
            "4. Press Play again: with StaticStateReset the score is 1 again. Comment out Register(Reset) in "
            + "ScoreCounter and the score keeps growing across sessions.",
            "5. The settings report is Editor-only: use the menu Code101 > Project Setup > Print Settings Report.",
        };

        /// <summary>Creates the folders and the scene, saves it and returns the saved scene path.</summary>
        /// <param name="scenePath">Asset path of the scene, or null for the default path.</param>
        /// <returns>The saved scene path.</returns>
        public static string Build(string scenePath = null)
        {
            string path = string.IsNullOrEmpty(scenePath) ? DefaultScenePath : scenePath;
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            CreateDemoObject();

            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        [MenuItem("Code101/Demo Scenes/Project Settings")]
        private static void BuildAndOpen()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            string path = Build();
            SceneAsset asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            EditorGUIUtility.PingObject(asset);
            Selection.activeObject = asset;
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }

        private static void CreateCamera()
        {
            GameObject cameraObject = new("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.09f, 0.12f, 1f);
        }

        private static void CreateDemoObject()
        {
            GameObject demoObject = new("Score Counter Demo");
            demoObject.AddComponent<ScoreCounterDemo>();
            ProjectSetupDemoPanel panel = demoObject.AddComponent<ProjectSetupDemoPanel>();
            demoObject.AddComponent<ScoreCounterDemoControls>();
            panel.Configure(DemoTitle, _instructions);
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folderPath).Replace('\\', '/');
            if (string.IsNullOrEmpty(parent))
            {
                throw new ArgumentException($"Folder path must start with Assets: {folderPath}", nameof(folderPath));
            }

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folderPath));
        }
    }
}
