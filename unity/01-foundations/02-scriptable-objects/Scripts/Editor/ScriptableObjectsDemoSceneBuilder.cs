using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Code101.ScriptableObjects
{
    /// <summary>Builds the ScriptableObjects demo scene and its assets from code.</summary>
    public static class ScriptableObjectsDemoSceneBuilder
    {
        /// <summary>Where <see cref="Build"/> saves the scene when no path is given.</summary>
        public const string DefaultScenePath = DemoFolder + "/ScriptableObjectsDemo.unity";

        private const string DemoFolder = "Assets/Code101/ScriptableObjects/Demo";
        private const string MenuPath = "Code101/Demo Scenes/Scriptable Objects";

        // Values of UnityEventCallState and PersistentListenerMode as serialized in m_CallState and m_Mode.
        private const int CallStateRuntimeOnly = 2;
        private const int ModeEventDefined = 0;
        private const int ModeVoid = 1;

        private static readonly Color _backgroundColor = new(0.08f, 0.09f, 0.12f, 1f);

        /// <summary>Creates the assets and the scene, saves it and returns the scene path.</summary>
        /// <param name="scenePath">Where to save the scene, or null for <see cref="DefaultScenePath"/>.</param>
        public static string Build(string scenePath = null)
        {
            string path = string.IsNullOrEmpty(scenePath) ? DefaultScenePath : scenePath;
            EnsureFolder(DemoFolder);
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Load the assets after the new scene exists: replacing the scene unloads assets that nothing holds,
            // which would leave the C# references null and write empty references into the scene.
            GameEventChannel toggleChannel = LoadOrCreate<GameEventChannel>("DoorToggleRequested");
            Int32EventChannel pressChannel = LoadOrCreate<Int32EventChannel>("PressCounted");
            Int32Variable pressCounter = LoadOrCreate<Int32Variable>("PressCount");
            TransformRuntimeSet memberSet = LoadOrCreate<TransformRuntimeSet>("DemoMembers");
            ItemDefinition itemDefinition = LoadOrCreate<ItemDefinition>("IronSword");
            ConfigureAssets(toggleChannel, pressChannel, itemDefinition);

            Sprite square = LoadBuiltinSprite("UI/Skin/UISprite.psd");
            Sprite circle = LoadBuiltinSprite("UI/Skin/Knob.psd");
            Material material = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");

            CreateCamera();
            Door door = CreateDoor(square, material);
            CreateDoorWiring(door, toggleChannel);
            CreateCounterWiring(pressChannel, pressCounter);
            CreateMembers(circle, material, memberSet);
            ItemHolder holder = CreateItemHolder(square, material, itemDefinition);
            CreatePanel(toggleChannel, pressChannel, pressCounter, memberSet, holder, itemDefinition);

            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.SaveAssets();
            return path;
        }

        [MenuItem(MenuPath)]
        private static void OpenDemoScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            string path = Build();
            SceneAsset sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            Selection.activeObject = sceneAsset;
            EditorGUIUtility.PingObject(sceneAsset);
            EditorSceneManager.OpenScene(path);
        }

        private static void ConfigureAssets(
            GameEventChannel toggleChannel,
            Int32EventChannel pressChannel,
            ItemDefinition itemDefinition)
        {
            SetString(toggleChannel, "_description", "Raised by the panel's Toggle door button. The door listens.");
            SetString(pressChannel, "_description", "Raised with 1 per press. A listener adds it to PressCount.");
            SetString(itemDefinition, "_displayName", "Iron Sword");
            SetInt(itemDefinition, "_maxStack", 1);
            SetInt(itemDefinition, "_maxDurability", 100);
            SetInt(itemDefinition, "_baseValue", 50);
            SetFloat(itemDefinition, "_weight", 3f);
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
            camera.backgroundColor = _backgroundColor;
            cameraObject.AddComponent<AudioListener>();
        }

        private static Door CreateDoor(Sprite sprite, Material material)
        {
            GameObject doorObject = CreateSprite(
                "Door",
                sprite,
                material,
                new Color(0.65f, 0.42f, 0.2f, 1f),
                new Vector3(-2f, -1f, 0f),
                new Vector3(1.5f, 3f, 1f));
            return doorObject.AddComponent<Door>();
        }

        private static void CreateDoorWiring(Door door, GameEventChannel toggleChannel)
        {
            GameObject wiring = new("Door Wiring");
            DemoDoorToggle toggle = wiring.AddComponent<DemoDoorToggle>();
            SetReference(toggle, "_door", door);

            GameEventListener listener = wiring.AddComponent<GameEventListener>();
            SetReference(listener, "_channel", toggleChannel);
            SetSinglePersistentCall(listener, "_response", toggle, nameof(DemoDoorToggle.Toggle), ModeVoid);
        }

        private static void CreateCounterWiring(Int32EventChannel pressChannel, Int32Variable pressCounter)
        {
            GameObject wiring = new("Counter Wiring");
            Int32EventListener listener = wiring.AddComponent<Int32EventListener>();
            SetReference(listener, "_channel", pressChannel);
            SetSinglePersistentCall(listener, "_response", pressCounter, nameof(Int32Variable.Add), ModeEventDefined);
        }

        private static void CreateMembers(Sprite sprite, Material material, TransformRuntimeSet memberSet)
        {
            for (int i = 0; i < 3; i++)
            {
                GameObject member = CreateSprite(
                    $"Set Member {i + 1}",
                    sprite,
                    material,
                    new Color(0.3f, 0.75f, 0.45f, 1f),
                    new Vector3(1f + (2f * i), -3f, 0f),
                    Vector3.one);
                TransformSetMember setMember = member.AddComponent<TransformSetMember>();
                SetReference(setMember, "_set", memberSet);
            }
        }

        private static ItemHolder CreateItemHolder(Sprite sprite, Material material, ItemDefinition definition)
        {
            GameObject holderObject = CreateSprite(
                "Item Holder",
                sprite,
                material,
                new Color(0.9f, 0.8f, 0.3f, 1f),
                new Vector3(4f, 1f, 0f),
                Vector3.one);
            ItemHolder holder = holderObject.AddComponent<ItemHolder>();
            SetReference(holder, "_definition", definition);
            return holder;
        }

        private static void CreatePanel(
            GameEventChannel toggleChannel,
            Int32EventChannel pressChannel,
            Int32Variable pressCounter,
            TransformRuntimeSet memberSet,
            ItemHolder holder,
            ItemDefinition definition)
        {
            GameObject panelObject = new("Demo Panel");
            ScriptableObjectsDemoPanel panel = panelObject.AddComponent<ScriptableObjectsDemoPanel>();
            SetString(panel, "_title", "ScriptableObjects demo");
            SetStrings(
                panel,
                "_instructions",
                new[]
                {
                    "Toggle door raises a channel asset; the door never references the button.",
                    "Count a press raises an Int32 channel; a listener adds 1 to an Int32Variable.",
                    "Destroy one set member and watch the TransformRuntimeSet count drop.",
                    "Use item lowers the ItemInstance durability; the ItemDefinition asset stays unchanged.",
                });

            ScriptableObjectsDemoController controller = panelObject.AddComponent<ScriptableObjectsDemoController>();
            SetReference(controller, "_panel", panel);
            SetReference(controller, "_toggleDoorChannel", toggleChannel);
            SetReference(controller, "_pressChannel", pressChannel);
            SetReference(controller, "_pressCounter", pressCounter);
            SetReference(controller, "_memberSet", memberSet);
            SetReference(controller, "_itemHolder", holder);
            SetReference(controller, "_itemDefinition", definition);
        }

        private static GameObject CreateSprite(
            string objectName,
            Sprite sprite,
            Material material,
            Color color,
            Vector3 position,
            Vector3 scale)
        {
            GameObject spriteObject = new(objectName);
            spriteObject.transform.position = position;
            spriteObject.transform.localScale = scale;
            SpriteRenderer spriteRenderer = spriteObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sharedMaterial = material;
            spriteRenderer.color = color;
            return spriteObject;
        }

        private static Sprite LoadBuiltinSprite(string resourceName)
        {
            Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(resourceName);
            if (sprite == null)
            {
                Debug.LogError($"Built-in sprite '{resourceName}' was not found; the demo objects will be invisible.");
            }

            return sprite;
        }

        private static T LoadOrCreate<T>(string assetName) where T : ScriptableObject
        {
            string assetPath = $"{DemoFolder}/{assetName}.asset";
            T asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, assetPath);
            return asset;
        }

        private static void EnsureFolder(string folderPath)
        {
            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }

        private static void SetReference(Object target, string propertyName, Object value)
        {
            SerializedObject serialized = new(target);
            SerializedProperty property = FindProperty(serialized, propertyName);
            property.objectReferenceValue = value;
            Apply(serialized, target);
        }

        private static void SetString(Object target, string propertyName, string value)
        {
            SerializedObject serialized = new(target);
            FindProperty(serialized, propertyName).stringValue = value;
            Apply(serialized, target);
        }

        private static void SetInt(Object target, string propertyName, int value)
        {
            SerializedObject serialized = new(target);
            FindProperty(serialized, propertyName).intValue = value;
            Apply(serialized, target);
        }

        private static void SetFloat(Object target, string propertyName, float value)
        {
            SerializedObject serialized = new(target);
            FindProperty(serialized, propertyName).floatValue = value;
            Apply(serialized, target);
        }

        private static void SetStrings(Object target, string propertyName, string[] values)
        {
            SerializedObject serialized = new(target);
            SerializedProperty array = FindProperty(serialized, propertyName);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                array.GetArrayElementAtIndex(i).stringValue = values[i];
            }

            Apply(serialized, target);
        }

        // Writes the same data the UnityEvent inspector writes, so the call survives saving and loading the scene.
        private static void SetSinglePersistentCall(
            Object owner,
            string eventPropertyName,
            Object callTarget,
            string methodName,
            int mode)
        {
            SerializedObject serialized = new(owner);
            SerializedProperty calls = FindProperty(serialized, eventPropertyName + ".m_PersistentCalls.m_Calls");
            calls.arraySize = 1;
            SerializedProperty call = calls.GetArrayElementAtIndex(0);
            System.Type targetType = callTarget.GetType();
            call.FindPropertyRelative("m_Target").objectReferenceValue = callTarget;
            call.FindPropertyRelative("m_TargetAssemblyTypeName").stringValue =
                $"{targetType.FullName}, {targetType.Assembly.GetName().Name}";
            call.FindPropertyRelative("m_MethodName").stringValue = methodName;
            call.FindPropertyRelative("m_Mode").intValue = mode;
            call.FindPropertyRelative("m_CallState").intValue = CallStateRuntimeOnly;
            call.FindPropertyRelative("m_Arguments").FindPropertyRelative("m_ObjectArgumentAssemblyTypeName")
                .stringValue = "UnityEngine.Object, UnityEngine";
            Apply(serialized, owner);
        }

        private static SerializedProperty FindProperty(SerializedObject serialized, string propertyName)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new System.InvalidOperationException(
                    $"{serialized.targetObject.GetType().Name} has no serialized property '{propertyName}'.");
            }

            return property;
        }

        private static void Apply(SerializedObject serialized, Object target)
        {
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }
    }
}
