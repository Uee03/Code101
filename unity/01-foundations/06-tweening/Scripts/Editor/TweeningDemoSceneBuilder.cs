using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Code101.Tweening
{
    /// <summary>Builds the Tweening demo scene from code. Menu: Code101 > Demo Scenes > Tweening.</summary>
    public static class TweeningDemoSceneBuilder
    {
        private const string DemoFolder = "Assets/Code101/Tweening/Demo";
        private const string DefaultScenePath = DemoFolder + "/TweeningDemo.unity";
        private const string SquareSpriteName = "UI/Skin/UISprite.psd";
        private const string CircleSpriteName = "UI/Skin/Knob.psd";
        private const string SpriteMaterialName = "Sprites-Default.mat";

        private static readonly Ease[] _rowEases =
        {
            Ease.Linear,
            Ease.InOutQuad,
            Ease.OutCubic,
            Ease.OutExpo,
            Ease.OutBack,
            Ease.OutElastic,
            Ease.OutBounce,
        };

        private static readonly string[] _panelLines =
        {
            "Top row: seven squares drop the same distance in the same time, each with the ease named above it.",
            "Bottom left: the white dot orbits; green chases it with ExpDecay, orange with SpringDamper.",
            "Bottom right: the yellow square pops (scale, OutBack); the blue panel top right fades in and out.",
            "Replay restarts the row and the pop. Toggle unscaled time makes the row ignore Time.timeScale.",
            "Pause sets Time.timeScale 0/1: pop, row (scaled) and followers freeze.",
        };

        /// <summary>Creates the demo scene, saves it and returns the scene path. Replaces the open scene.</summary>
        public static string Build(string scenePath = null)
        {
            string path = string.IsNullOrEmpty(scenePath) ? DefaultScenePath : scenePath;
            EnsureFolder(DemoFolder);
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            Sprite square = LoadSprite(SquareSpriteName);
            Sprite circle = LoadSprite(CircleSpriteName);
            Material material = AssetDatabase.GetBuiltinExtraResource<Material>(SpriteMaterialName);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();

            Transform row = new GameObject("EaseRow").transform;
            Transform[] squares = new Transform[_rowEases.Length];
            for (int i = 0; i < _rowEases.Length; i++)
            {
                float x = 1.5f + (i - 3) * 1.4f;
                Color color = Color.HSVToRGB(i / (float)_rowEases.Length, 0.5f, 0.95f);
                Vector3 position = new(x, 1.8f, 0f);
                squares[i] = CreateSprite("Square_" + _rowEases[i], square, material, color, position, 0.8f, row);
            }

            Transform popButton = CreateSprite(
                "PopButton", square, material, new Color(0.95f, 0.8f, 0.3f), new Vector3(5f, -3.2f, 0f), 1.6f, null);
            Vector3 orbitCenter = new(-1f, -3f, 0f);
            Transform target = CreateSprite("Target", circle, material, Color.white, orbitCenter, 0.3f, null);
            Transform decayFollower = CreateSprite(
                "DecayFollower", circle, material, new Color(0.35f, 0.9f, 0.45f), orbitCenter, 0.7f, null);
            Transform springFollower = CreateSprite(
                "SpringFollower", circle, material, new Color(1f, 0.55f, 0.2f), orbitCenter, 0.7f, null);
            CanvasGroup fadePanel = CreateFadePanel();

            GameObject demoObject = new("TweenDemo");
            TweenDemo demo = demoObject.AddComponent<TweenDemo>();
            SerializedObject demoData = new(demo);
            SetObject(demoData, "_button", popButton);
            SetObject(demoData, "_panel", fadePanel);
            SetObject(demoData, "_target", target);
            SetObject(demoData, "_decayFollower", decayFollower);
            SetObject(demoData, "_springFollower", springFollower);
            demoData.FindProperty("_orbitRadius").floatValue = 1.8f;
            demoData.FindProperty("_orbitSpeed").floatValue = 1.2f;
            demoData.ApplyModifiedPropertiesWithoutUndo();

            TweenEaseRow easeRow = row.gameObject.AddComponent<TweenEaseRow>();
            SerializedObject rowData = new(easeRow);
            SerializedProperty squaresProperty = rowData.FindProperty("_squares");
            SerializedProperty easesProperty = rowData.FindProperty("_eases");
            squaresProperty.arraySize = squares.Length;
            easesProperty.arraySize = squares.Length;
            for (int i = 0; i < squares.Length; i++)
            {
                squaresProperty.GetArrayElementAtIndex(i).objectReferenceValue = squares[i];
                easesProperty.GetArrayElementAtIndex(i).enumValueIndex = (int)_rowEases[i];
            }

            rowData.ApplyModifiedPropertiesWithoutUndo();

            GameObject panelObject = new("DemoPanel");
            TweenDemoPanel panel = panelObject.AddComponent<TweenDemoPanel>();
            panel.Configure("Tweening demo", _panelLines);
            TweenDemoControls controls = new GameObject("DemoControls").AddComponent<TweenDemoControls>();
            SerializedObject controlsData = new(controls);
            SetObject(controlsData, "_row", easeRow);
            SetObject(controlsData, "_demo", demo);
            SetObject(controlsData, "_panel", panel);
            controlsData.ApplyModifiedPropertiesWithoutUndo();
            AddButton(panel, "Replay", controls.Replay);
            AddButton(panel, "Toggle unscaled time", controls.ToggleUnscaledTime);
            AddButton(panel, "Pause (timeScale 0/1)", controls.TogglePause);
            EditorUtility.SetDirty(panel);

            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        [MenuItem("Code101/Demo Scenes/Tweening")]
        private static void BuildFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Leave Play mode before building the Tweening demo scene.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            string path = Build();
            SceneAsset asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
            EditorSceneManager.OpenScene(path);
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
            camera.backgroundColor = new Color(0.08f, 0.09f, 0.12f);
            cameraObject.AddComponent<AudioListener>();
        }

        private static Transform CreateSprite(
            string name,
            Sprite sprite,
            Material material,
            Color color,
            Vector3 position,
            float size,
            Transform parent)
        {
            GameObject gameObject = new(name);
            Transform transform = gameObject.transform;
            transform.SetParent(parent, false);
            transform.position = position;
            // Built-in sprites are not 1 unit wide, so scale from the real sprite size.
            float scale = sprite != null ? size / sprite.bounds.size.x : size;
            transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.color = color;
            return transform;
        }

        private static CanvasGroup CreateFadePanel()
        {
            GameObject canvasObject = new("FadeCanvas", typeof(Canvas));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            GameObject panelObject = new("FadePanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rect = panelObject.GetComponent<RectTransform>();
            rect.SetParent(canvasObject.transform, false);
            rect.anchorMin = Vector2.one;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-20f, -20f);
            rect.sizeDelta = new Vector2(260f, 120f);
            panelObject.GetComponent<Image>().color = new Color(0.25f, 0.55f, 0.95f, 0.9f);
            CanvasGroup group = panelObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            return group;
        }

        private static void AddButton(TweenDemoPanel panel, string label, UnityAction action)
        {
            UnityEvent clicked = panel.AddButton(label);
            UnityEventTools.AddVoidPersistentListener(clicked, action);
        }

        private static void SetObject(SerializedObject data, string field, UnityEngine.Object value)
        {
            data.FindProperty(field).objectReferenceValue = value;
        }

        private static Sprite LoadSprite(string builtinName)
        {
            Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(builtinName);
            return sprite != null ? sprite : LoadFallbackSprite();
        }

        private static Sprite LoadFallbackSprite()
        {
            string path = DemoFolder + "/WhiteSquare.png";
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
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
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 4f;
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
