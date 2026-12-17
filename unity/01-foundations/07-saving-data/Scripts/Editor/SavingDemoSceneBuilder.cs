using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Code101.Saving
{
    /// <summary>Builds the Saving demo scene by code: one camera and one object with the trigger and the panel.</summary>
    public static class SavingDemoSceneBuilder
    {
        /// <summary>Where <see cref="Build"/> saves the scene when no path is given.</summary>
        public const string DefaultScenePath = "Assets/Code101/Saving/Demo/SavingDemo.unity";

        private const string MenuPath = "Code101/Demo Scenes/Saving Data";
        private const float DemoIntervalSeconds = 5f;

        /// <summary>Creates the demo scene, saves it and returns the path. Adds nothing to Build Settings.</summary>
        public static string Build(string scenePath = null)
        {
            string path = string.IsNullOrEmpty(scenePath) ? DefaultScenePath : scenePath.Replace('\\', '/');
            if (!path.StartsWith("Assets/", StringComparison.Ordinal)
                || !path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Use an Assets/... path ending in .unity.", nameof(scenePath));
            }

            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            CreateDemoObject();
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new InvalidOperationException("Could not save the scene to " + path);
            }

            return path;
        }

        [MenuItem(MenuPath)]
        private static void BuildAndOpen()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            string path = Build();
            SceneAsset asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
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
            cameraObject.AddComponent<AudioListener>();
        }

        private static void CreateDemoObject()
        {
            GameObject demoObject = new("SavingDemo");
            AutoSaveTrigger trigger = demoObject.AddComponent<AutoSaveTrigger>();
            SavingDemoPanel panel = demoObject.AddComponent<SavingDemoPanel>();

            SerializedObject triggerObject = new(trigger);
            triggerObject.FindProperty("_intervalSeconds").floatValue = DemoIntervalSeconds;
            triggerObject.FindProperty("_minimumGapSeconds").floatValue = 0f;
            triggerObject.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject panelObject = new(panel);
            panelObject.FindProperty("_autoSave").objectReferenceValue = trigger;
            panelObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
