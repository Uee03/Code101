using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Code101.Coroutines
{
    /// <summary>Builds the ready-to-play Coroutines demo scene: a sliding door and a hit-flash comparison.</summary>
    public static class CoroutinesDemoSceneBuilder
    {
        /// <summary>Default location of the generated scene.</summary>
        public const string DefaultScenePath = "Assets/Code101/Coroutines/Demo/CoroutinesDemo.unity";

        private const string WhiteSquareName = "WhiteSquare.png";
        private const int SquareTextureSize = 4;

        private static readonly Color _background = new Color(0.1f, 0.11f, 0.15f);
        private static readonly Color _tint = new Color(0.55f, 0.8f, 1f);
        private static readonly Color _flash = Color.red;

        /// <summary>Creates and saves the demo scene and returns its asset path.</summary>
        public static string Build(string scenePath = null)
        {
            string path = string.IsNullOrEmpty(scenePath) ? DefaultScenePath : scenePath;
            string folder = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(folder);

            Sprite sprite = GetOrCreateSquareSprite(folder);
            Material material = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();

            Transform player;
            CreateDoor(sprite, material, out player);

            HitFlashCoroutine scaledCoroutine;
            HitFlashAwaitable scaledAwaitable;
            HitFlashCoroutine unscaledCoroutine;
            HitFlashAwaitable unscaledAwaitable;
            CreateFlashRow(sprite, material, 1.5f, false, out scaledCoroutine, out scaledAwaitable);
            CreateFlashRow(sprite, material, -1.5f, true, out unscaledCoroutine, out unscaledAwaitable);

            CreateController(
                player,
                scaledCoroutine,
                scaledAwaitable,
                unscaledCoroutine,
                unscaledAwaitable);

            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new System.InvalidOperationException("Could not save the demo scene to " + path);
            }

            return path;
        }

        [MenuItem("Code101/Demo Scenes/Coroutines")]
        private static void BuildFromMenu()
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
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(3f, 0f, -10f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = _background;
            cameraObject.AddComponent<AudioListener>();
        }

        private static void CreateDoor(Sprite sprite, Material material, out Transform player)
        {
            GameObject zone = new GameObject("DoorZone");
            zone.transform.position = new Vector3(2.5f, -2.5f, 0f);
            BoxCollider trigger = zone.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(3f, 3f, 3f);

            CreateSprite(
                "ZoneMarker",
                zone.transform,
                Vector3.zero,
                new Vector3(3f, 3f, 1f),
                new Color(0.3f, 1f, 0.4f, 0.15f),
                -1,
                sprite,
                material);
            SpriteRenderer panel = CreateSprite(
                "DoorPanel",
                zone.transform,
                new Vector3(0f, 2.5f, 0f),
                new Vector3(2f, 3f, 1f),
                new Color(0.6f, 0.65f, 0.75f),
                0,
                sprite,
                material);

            SlidingDoor door = zone.AddComponent<SlidingDoor>();
            SerializedObject doorObject = new SerializedObject(door);
            doorObject.FindProperty("_panel").objectReferenceValue = panel.transform;
            doorObject.FindProperty("_closeDelay").floatValue = 0.2f;
            doorObject.ApplyModifiedPropertiesWithoutUndo();

            SpriteRenderer playerRenderer = CreateSprite(
                "Player",
                null,
                new Vector3(0f, -2.5f, 0f),
                new Vector3(0.8f, 0.8f, 1f),
                new Color(1f, 0.6f, 0.2f),
                1,
                sprite,
                material);
            BoxCollider playerCollider = playerRenderer.gameObject.AddComponent<BoxCollider>();
            playerCollider.size = new Vector3(1f, 1f, 1f);
            Rigidbody body = playerRenderer.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            player = playerRenderer.transform;
        }

        private static void CreateFlashRow(
            Sprite sprite,
            Material material,
            float y,
            bool unscaled,
            out HitFlashCoroutine coroutineFlash,
            out HitFlashAwaitable awaitableFlash)
        {
            string row = unscaled ? "Unscaled" : "Scaled";

            SpriteRenderer coroutineRenderer = CreateSprite(
                "Flash " + row + " Coroutine",
                null,
                new Vector3(6.5f, y, 0f),
                new Vector3(1.5f, 1.5f, 1f),
                _tint,
                0,
                sprite,
                material);
            coroutineFlash = coroutineRenderer.gameObject.AddComponent<HitFlashCoroutine>();
            ConfigureFlash(coroutineFlash, coroutineRenderer, unscaled);

            SpriteRenderer awaitableRenderer = CreateSprite(
                "Flash " + row + " Awaitable",
                null,
                new Vector3(9f, y, 0f),
                new Vector3(1.5f, 1.5f, 1f),
                _tint,
                0,
                sprite,
                material);
            awaitableFlash = awaitableRenderer.gameObject.AddComponent<HitFlashAwaitable>();
            ConfigureFlash(awaitableFlash, awaitableRenderer, unscaled);
        }

        private static void ConfigureFlash(Component flash, SpriteRenderer renderer, bool unscaled)
        {
            SerializedObject flashObject = new SerializedObject(flash);
            flashObject.FindProperty("_renderer").objectReferenceValue = renderer;
            flashObject.FindProperty("_flashColor").colorValue = _flash;
            flashObject.FindProperty("_duration").floatValue = 0.1f;
            flashObject.FindProperty("_useUnscaledTime").boolValue = unscaled;
            flashObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateController(
            Transform player,
            HitFlashCoroutine scaledCoroutine,
            HitFlashAwaitable scaledAwaitable,
            HitFlashCoroutine unscaledCoroutine,
            HitFlashAwaitable unscaledAwaitable)
        {
            GameObject host = new GameObject("DemoController");
            CoroutinesDemoPanel panel = host.AddComponent<CoroutinesDemoPanel>();
            CoroutinesDemoController controller = host.AddComponent<CoroutinesDemoController>();

            SerializedObject panelObject = new SerializedObject(panel);
            panelObject.FindProperty("_title").stringValue = "Coroutines demo: door and hit flash";
            string[] lines =
            {
                "Door: Walk in / Walk out move the orange Player into the green DoorZone; SlidingDoor opens "
                    + "and closes the grey panel. Rapid toggle changes direction every 0.35 s.",
                "Flash sprites: top row scaled time, bottom row unscaled time; left Coroutine, right Awaitable. "
                    + "They are light blue and must go back to light blue.",
                "Flash both 5x quickly: one flash per frame; each restarts the previous one.",
                "Time.timeScale 0: scaled flashes should stay red, unscaled ones should still finish.",
            };
            SerializedProperty linesProperty = panelObject.FindProperty("_lines");
            linesProperty.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                linesProperty.GetArrayElementAtIndex(i).stringValue = lines[i];
            }

            panelObject.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject controllerObject = new SerializedObject(controller);
            controllerObject.FindProperty("_panel").objectReferenceValue = panel;
            controllerObject.FindProperty("_player").objectReferenceValue = player;
            controllerObject.FindProperty("_outsidePosition").vector3Value = new Vector3(0f, -2.5f, 0f);
            controllerObject.FindProperty("_insidePosition").vector3Value = new Vector3(2.5f, -2.5f, 0f);
            controllerObject.FindProperty("_scaledCoroutineFlash").objectReferenceValue = scaledCoroutine;
            controllerObject.FindProperty("_scaledAwaitableFlash").objectReferenceValue = scaledAwaitable;
            controllerObject.FindProperty("_unscaledCoroutineFlash").objectReferenceValue = unscaledCoroutine;
            controllerObject.FindProperty("_unscaledAwaitableFlash").objectReferenceValue = unscaledAwaitable;
            controllerObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SpriteRenderer CreateSprite(
            string name,
            Transform parent,
            Vector3 position,
            Vector3 scale,
            Color color,
            int sortingOrder,
            Sprite sprite,
            Material material)
        {
            GameObject spriteObject = new GameObject(name);
            if (parent != null)
            {
                spriteObject.transform.SetParent(parent, false);
            }

            spriteObject.transform.localPosition = position;
            spriteObject.transform.localScale = scale;
            SpriteRenderer renderer = spriteObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        // A 4x4 white texture at 4 pixels per unit is exactly one world unit, so the scale is the size.
        private static Sprite GetOrCreateSquareSprite(string folder)
        {
            string path = folder + "/" + WhiteSquareName;
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null)
            {
                return existing;
            }

            Texture2D texture = new Texture2D(SquareTextureSize, SquareTextureSize, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[SquareTextureSize * SquareTextureSize];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(255, 255, 255, 255);
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            byte[] png = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            File.WriteAllBytes(Path.Combine(projectRoot, path), png);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = SquareTextureSize;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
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
