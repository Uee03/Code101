using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Code101.Inputs
{
    /// <summary>Builds the Input System demo scene by code: a top-down square wired to <see cref="InputReader"/>.</summary>
    public static class InputsDemoSceneBuilder
    {
        /// <summary>Default location of the generated scene.</summary>
        public const string DefaultScenePath = "Assets/Code101/Inputs/Demo/InputsDemo.unity";

        private const string SquareFileName = "Square.png";
        private const string MenuPath = "Code101/Demo Scenes/Input System";

        /// <summary>Creates the scene, saves it and returns its path. Nothing is added to Build Settings.</summary>
        public static string Build(string scenePath = null)
        {
#if !ENABLE_INPUT_SYSTEM
            Debug.LogWarning("Active Input Handling is 'Input Manager (Old)'. Set it to 'Input System Package (New)' "
                + "or 'Both' (Project Settings > Player > Other Settings) before playing the demo.");
#endif
            string path = string.IsNullOrEmpty(scenePath) ? DefaultScenePath : scenePath;
            string folder = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(folder);
            Sprite square = GetOrCreateSquareSprite(folder + "/" + SquareFileName);
            Material material = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            CreateFloor(square, material);
            InputReader reader = CreateReader();
            CreatePlayer(reader, square, material, out InputDemo demo);
            CreatePanel(reader, demo);

            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new InvalidOperationException("Could not save the demo scene to '" + path + "'.");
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
            if (asset != null)
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }

            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }

        private static void CreateCamera()
        {
            GameObject cameraObject = new("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 10f, 0f);
            cameraObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 30f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.07f, 0.08f, 0.11f, 1f);
            cameraObject.AddComponent<AudioListener>();
        }

        private static void CreateFloor(Sprite square, Material material)
        {
            CreateSprite("Floor", null, square, material, new Color(0.14f, 0.16f, 0.2f, 1f), -10, Vector3.down,
                new Vector3(16f, 8f, 1f));
        }

        private static InputReader CreateReader()
        {
            GameObject inputObject = new("Input");
            return inputObject.AddComponent<InputReader>();
        }

        private static void CreatePlayer(InputReader reader, Sprite square, Material material, out InputDemo demo)
        {
            GameObject player = new("Player");
            Transform root = player.transform;
            SpriteRenderer shadow = CreateSprite("Shadow", root, square, material, new Color(0f, 0f, 0f, 0.45f), 5,
                Vector3.zero, Vector3.one);
            SpriteRenderer ring = CreateSprite("Dash Ring", root, square, material, new Color(1f, 0.55f, 0.15f, 0f), 8,
                Vector3.zero, new Vector3(1.2f, 1.2f, 1f));
            SpriteRenderer body = CreateSprite("Body", root, square, material, new Color(0.35f, 0.85f, 1f, 1f), 10,
                Vector3.zero, Vector3.one);
            SpriteRenderer interact = CreateSprite("Interact Indicator", root, square, material,
                new Color(0.3f, 0.3f, 0.3f, 1f), 12, new Vector3(0.85f, 0f, 0.85f), new Vector3(0.35f, 0.35f, 1f));

            demo = player.AddComponent<InputDemo>();
            SetReference(demo, "_reader", reader);

            InputsDemoVisuals visuals = player.AddComponent<InputsDemoVisuals>();
            SetReference(visuals, "_reader", reader);
            SetReference(visuals, "_body", body.transform);
            SetReference(visuals, "_shadow", shadow.transform);
            SetReference(visuals, "_bodyRenderer", body);
            SetReference(visuals, "_dashRing", ring.transform);
            SetReference(visuals, "_dashRingRenderer", ring);
            SetReference(visuals, "_interactIndicator", interact);
        }

        private static void CreatePanel(InputReader reader, InputDemo demo)
        {
            GameObject panelObject = new("Demo Panel");
            InputsDemoPanel panel = panelObject.AddComponent<InputsDemoPanel>();
            SetReference(panel, "_reader", reader);
            SetReference(panel, "_demo", demo);
        }

        // Sprites lie in the XZ plane (rotated 90 degrees about X) because the camera looks straight down.
        private static SpriteRenderer CreateSprite(
            string name,
            Transform parent,
            Sprite sprite,
            Material material,
            Color color,
            int sortingOrder,
            Vector3 localPosition,
            Vector3 localScale)
        {
            GameObject spriteObject = new(name);
            Transform spriteTransform = spriteObject.transform;
            spriteTransform.SetParent(parent, false);
            spriteTransform.localPosition = localPosition;
            spriteTransform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            spriteTransform.localScale = localScale;
            SpriteRenderer spriteRenderer = spriteObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            if (material != null)
            {
                spriteRenderer.sharedMaterial = material;
            }

            spriteRenderer.color = color;
            spriteRenderer.sortingOrder = sortingOrder;
            return spriteRenderer;
        }

        private static void SetReference(Object target, string fieldName, Object value)
        {
            SerializedObject serializedObject = new(target);
            SerializedProperty property = serializedObject.FindProperty(fieldName);
            if (property == null)
            {
                throw new InvalidOperationException("Missing serialized field '" + fieldName + "' on " + target.name);
            }

            property.objectReferenceValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folderPath).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folderPath));
        }

        // A 4x4 white texture at 4 pixels per unit is exactly one world unit, so scales read as sizes.
        private static Sprite GetOrCreateSquareSprite(string assetPath)
        {
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            Texture2D texture = new(4, 4, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(255, 255, 255, 255);
            }

            texture.SetPixels32(pixels);
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            File.WriteAllBytes(Path.Combine(projectRoot, assetPath), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("Could not import '" + assetPath + "' as a texture.");
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 4f;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }
    }
}
