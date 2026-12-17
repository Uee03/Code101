using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Code101.Serialization
{
    /// <summary>
    /// Builds the ready-to-play demo scene for this topic. Fields are filled through <see cref="SerializedObject"/>
    /// so the Inspector shows exactly what a person would have typed.
    /// </summary>
    public static class SerializationDemoSceneBuilder
    {
        /// <summary>Default location of the generated scene.</summary>
        public const string DefaultScenePath = "Assets/Code101/Serialization/Demo/SerializationDemo.unity";

        private const string BuiltinSpritePath = "UI/Skin/UISprite.psd";
        private const string BuiltinMaterialPath = "Sprites-Default.mat";
        private const string MainCameraTag = "MainCamera";

        private static readonly string[] _instructions =
        {
            "Press Play, then select the objects in the Hierarchy and look at the Inspector.",
            "Hero: Damage and Heal change CharacterStats (armor 0.1, so 10 damage removes 9).",
            "Ability Loadout: its list holds a Damage Ability and a Heal Ability ([SerializeReference]).",
            "Serializable Dictionary Demo: Print dictionary logs the entries.",
            "Backpack A keeps records inside one component; Backpack B needs a GameObject per item.",
        };

        /// <summary>Creates the scene, saves it and returns the saved path.</summary>
        public static string Build(string scenePath = null)
        {
            string path = string.IsNullOrEmpty(scenePath) ? DefaultScenePath : scenePath;
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(BuiltinSpritePath);
            Material material = AssetDatabase.GetBuiltinExtraResource<Material>(BuiltinMaterialPath);

            CreateCamera();
            CharacterBehaviour hero = CreateHero(sprite, material);
            AbilityLoadout loadout = CreateLoadout(sprite, material, hero);
            SerializableDictionaryDemo dictionaryDemo = CreateDictionaryDemo(sprite, material);
            ItemRecordInventory recordInventory = CreateRecordInventory(sprite, material);
            ItemComponentInventory componentInventory = CreateComponentInventory(sprite, material);
            CreatePanel(hero, dictionaryDemo, loadout, recordInventory, componentInventory);

            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        [MenuItem("Code101/Demo Scenes/Serializable vs MonoBehaviour")]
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
            GameObject cameraObject = new("Main Camera") { tag = MainCameraTag };
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.09f, 0.12f, 1f);
        }

        private static CharacterBehaviour CreateHero(Sprite sprite, Material material)
        {
            GameObject hero = CreateBox("Hero (CharacterBehaviour)", null, new Vector3(0f, 2.5f, 0f), 4f,
                new Color(0.35f, 0.8f, 0.4f), sprite, material);
            return hero.AddComponent<CharacterBehaviour>();
        }

        private static AbilityLoadout CreateLoadout(Sprite sprite, Material material, CharacterBehaviour hero)
        {
            GameObject box = CreateBox("Ability Loadout (AbilityLoadout)", null, new Vector3(2.5f, 2.5f, 0f), 4f,
                new Color(0.65f, 0.4f, 0.85f), sprite, material);
            AbilityLoadout loadout = box.AddComponent<AbilityLoadout>();

            SerializedObject serialized = new(loadout);
            SerializedProperty abilities = Find(serialized, "_abilities");
            abilities.arraySize = 2;
            abilities.GetArrayElementAtIndex(0).managedReferenceValue = new DamageAbility();
            abilities.GetArrayElementAtIndex(1).managedReferenceValue = new HealAbility();
            Find(serialized, "_target").objectReferenceValue = hero;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return loadout;
        }

        private static SerializableDictionaryDemo CreateDictionaryDemo(Sprite sprite, Material material)
        {
            GameObject box = CreateBox("Serializable Dictionary Demo", null, new Vector3(5f, 2.5f, 0f), 4f,
                new Color(0.95f, 0.8f, 0.3f), sprite, material);
            SerializableDictionaryDemo demo = box.AddComponent<SerializableDictionaryDemo>();

            string[] keys = { "alice", "bob", "cara" };
            int[] values = { 120, 95, 140 };
            SerializedObject serialized = new(demo);
            SerializedProperty keyList = Find(serialized, "_scores._keys");
            SerializedProperty valueList = Find(serialized, "_scores._values");
            keyList.arraySize = keys.Length;
            valueList.arraySize = values.Length;
            for (int i = 0; i < keys.Length; i++)
            {
                keyList.GetArrayElementAtIndex(i).stringValue = keys[i];
                valueList.GetArrayElementAtIndex(i).intValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return demo;
        }

        private static ItemRecordInventory CreateRecordInventory(Sprite sprite, Material material)
        {
            GameObject box = CreateBox("Backpack A (ItemRecordInventory)", null, new Vector3(0f, -1.5f, 0f), 4f,
                new Color(0.35f, 0.6f, 0.95f), sprite, material);
            ItemRecordInventory inventory = box.AddComponent<ItemRecordInventory>();

            string[] ids = { "potion", "sword", "shield" };
            float[] weights = { 0.5f, 3f, 4f };
            int[] itemValues = { 25, 120, 80 };
            SerializedObject serialized = new(inventory);
            SerializedProperty items = Find(serialized, "_items");
            items.arraySize = ids.Length;
            for (int i = 0; i < ids.Length; i++)
            {
                FillItem(serialized, items.GetArrayElementAtIndex(i), ids[i], weights[i], itemValues[i]);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return inventory;
        }

        private static ItemComponentInventory CreateComponentInventory(Sprite sprite, Material material)
        {
            GameObject box = CreateBox("Backpack B (ItemComponentInventory)", null, new Vector3(4f, -1.5f, 0f), 4f,
                new Color(0.95f, 0.55f, 0.25f), sprite, material);
            ItemComponentInventory inventory = box.AddComponent<ItemComponentInventory>();

            string[] ids = { "potion", "sword", "shield" };
            float[] weights = { 0.5f, 3f, 4f };
            int[] itemValues = { 25, 120, 80 };
            SerializedObject inventorySerialized = new(inventory);
            SerializedProperty items = Find(inventorySerialized, "_items");
            items.arraySize = ids.Length;
            for (int i = 0; i < ids.Length; i++)
            {
                GameObject itemObject = CreateBox($"Item {ids[i]} (ItemComponent)", box.transform,
                    new Vector3(3f + i, -3.5f, 0f), 2f, new Color(1f, 0.75f, 0.5f), sprite, material);
                ItemComponent item = itemObject.AddComponent<ItemComponent>();
                SerializedObject itemSerialized = new(item);
                FillItem(itemSerialized, null, ids[i], weights[i], itemValues[i]);
                itemSerialized.ApplyModifiedPropertiesWithoutUndo();
                items.GetArrayElementAtIndex(i).objectReferenceValue = item;
            }

            inventorySerialized.ApplyModifiedPropertiesWithoutUndo();
            return inventory;
        }

        private static void CreatePanel(
            CharacterBehaviour hero,
            SerializableDictionaryDemo dictionaryDemo,
            AbilityLoadout loadout,
            ItemRecordInventory recordInventory,
            ItemComponentInventory componentInventory)
        {
            GameObject panelObject = new("Demo Panel (SerializationDemoPanel)");
            SerializationDemoPanel panel = panelObject.AddComponent<SerializationDemoPanel>();

            SerializedObject serialized = new(panel);
            SerializedProperty lines = Find(serialized, "_instructions");
            lines.arraySize = _instructions.Length;
            for (int i = 0; i < _instructions.Length; i++)
            {
                lines.GetArrayElementAtIndex(i).stringValue = _instructions[i];
            }

            Find(serialized, "_character").objectReferenceValue = hero;
            Find(serialized, "_dictionaryDemo").objectReferenceValue = dictionaryDemo;
            Find(serialized, "_loadout").objectReferenceValue = loadout;
            Find(serialized, "_recordInventory").objectReferenceValue = recordInventory;
            Find(serialized, "_componentInventory").objectReferenceValue = componentInventory;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateBox(
            string objectName,
            Transform parent,
            Vector3 position,
            float scale,
            Color color,
            Sprite sprite,
            Material material)
        {
            GameObject box = new(objectName);
            box.transform.SetParent(parent, false);
            box.transform.position = position;
            float parentScale = parent != null ? parent.lossyScale.x : 1f;
            float localScale = scale / parentScale;
            box.transform.localScale = new Vector3(localScale, localScale, 1f);
            SpriteRenderer renderer = box.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.color = color;
            return box;
        }

        // element is null when the fields sit directly on the serialized object (a component), not inside a list.
        private static void FillItem(SerializedObject serialized, SerializedProperty element, string id, float weight,
            int value)
        {
            SerializedProperty idProperty = element != null
                ? element.FindPropertyRelative("_id")
                : Find(serialized, "_id");
            SerializedProperty weightProperty = element != null
                ? element.FindPropertyRelative("_weight")
                : Find(serialized, "_weight");
            SerializedProperty valueProperty = element != null
                ? element.FindPropertyRelative("_value")
                : Find(serialized, "_value");
            idProperty.stringValue = id;
            weightProperty.floatValue = weight;
            valueProperty.intValue = value;
        }

        private static SerializedProperty Find(SerializedObject serialized, string propertyPath)
        {
            SerializedProperty property = serialized.FindProperty(propertyPath);
            if (property == null)
            {
                throw new InvalidOperationException(
                    $"Serialized field '{propertyPath}' not found on {serialized.targetObject.GetType().Name}.");
            }

            return property;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(folderPath).Replace('\\', '/');
            if (string.IsNullOrEmpty(parent) || string.Equals(parent, folderPath, StringComparison.Ordinal))
            {
                throw new ArgumentException($"Scene path must be under Assets: {folderPath}");
            }

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folderPath));
        }
    }
}
