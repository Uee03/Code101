using System;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Code101.Interfaces
{
    /// <summary>
    /// Builds the Interfaces demo scene by code: a launcher, three targets that all implement
    /// <see cref="IDamageable"/> differently, and an IMGUI panel. Menu: Code101 > Demo Scenes > Interfaces.
    /// </summary>
    public static class InterfacesDemoSceneBuilder
    {
        public const string DefaultScenePath = "Assets/Code101/Interfaces/Demo/InterfacesDemo.unity";

        private const string MenuPath = "Code101/Demo Scenes/Interfaces";
        private const float ProjectileDamage = 10f;

        [MenuItem(MenuPath)]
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

        /// <summary>Creates (or overwrites) the demo scene and its materials and returns the saved scene path.</summary>
        public static string Build(string scenePath = null)
        {
            string path = string.IsNullOrEmpty(scenePath) ? DefaultScenePath : scenePath;
            string folder = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(folder);

            Material crateMaterial = GetMaterial(folder, "DemoCrate", new Color(0.65f, 0.45f, 0.2f));
            Material enemyMaterial = GetMaterial(folder, "DemoEnemy", new Color(0.85f, 0.2f, 0.2f));
            Material playerMaterial = GetMaterial(folder, "DemoPlayer", new Color(0.2f, 0.75f, 0.3f));
            Material projectileMaterial = GetMaterial(folder, "DemoProjectile", new Color(1f, 0.9f, 0.2f));
            Material launcherMaterial = GetMaterial(folder, "DemoLauncher", new Color(0.5f, 0.55f, 0.65f));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();

            // Targets stay on the Default layer. The projectile sits on Ignore Raycast so it never hits other shots.
            HealthBehaviour crate = CreateTarget(
                PrimitiveType.Cube, "Crate", new Vector3(0f, 0.5f, 6f), crateMaterial, 20f, 0f);
            HealthBehaviour enemy = CreateTarget(
                PrimitiveType.Capsule, "Enemy", new Vector3(3f, 1f, 6f), enemyMaterial, 20f, 0f);
            HealthBehaviour player = CreateTarget(
                PrimitiveType.Capsule, "Player", new Vector3(-3f, 1f, 6f), playerMaterial, 30f, 5f);

            SetModifiers(crate);
            SetModifiers(enemy, CreateArmor(2f), new TypeResistance(DamageType.Physical, 0.5f));
            SetModifiers(player);

            HealthWatcher watcher = player.gameObject.AddComponent<HealthWatcher>();
            SetProperty(watcher, "_health._target", property => property.objectReferenceValue = player);

            GameObject template = CreateProjectileTemplate(projectileMaterial);
            GameObject launcherObject = CreatePrimitive(
                PrimitiveType.Cube,
                "Launcher",
                new Vector3(0f, 0.05f, 0f),
                new Vector3(1.2f, 0.1f, 1.2f),
                launcherMaterial);
            UnityEngine.Object.DestroyImmediate(launcherObject.GetComponent<Collider>());

            GameObject panelObject = new("Demo Panel");
            InterfacesDemoPanel panel = panelObject.AddComponent<InterfacesDemoPanel>();
            ConfigurePanel(panel, crate, enemy, player);

            InterfacesDemoLauncher launcher = launcherObject.AddComponent<InterfacesDemoLauncher>();
            SetProperty(launcher, "_projectileTemplate", property => property.objectReferenceValue = template);
            SetProperty(launcher, "_crate", property => property.objectReferenceValue = crate);
            SetProperty(launcher, "_enemy", property => property.objectReferenceValue = enemy);
            SetProperty(launcher, "_player", property => property.objectReferenceValue = player);
            SetProperty(launcher, "_panel", property => property.objectReferenceValue = panel);

            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new InvalidOperationException("Could not save the demo scene to " + path);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return path;
        }

        private static void CreateCamera()
        {
            GameObject cameraObject = new("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.AddComponent<AudioListener>();
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.09f, 0.12f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 50f;

            // Looks straight down the Y axis so +Z (the shots' direction) points up the screen.
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 10f, 3f), Quaternion.Euler(90f, 0f, 0f));
        }

        private static HealthBehaviour CreateTarget(
            PrimitiveType type,
            string targetName,
            Vector3 position,
            Material material,
            float maxHealth,
            float regenerationPerSecond)
        {
            GameObject target = CreatePrimitive(type, targetName, position, Vector3.one, material);
            HealthBehaviour health = target.AddComponent<HealthBehaviour>();
            SetProperty(health, "_maxHealth", property => property.floatValue = maxHealth);
            SetProperty(health, "_regenerationPerSecond", property => property.floatValue = regenerationPerSecond);
            return health;
        }

        private static GameObject CreateProjectileTemplate(Material material)
        {
            GameObject template = CreatePrimitive(
                PrimitiveType.Sphere, "Projectile Template", new Vector3(0f, 0.5f, 0f), Vector3.one * 0.3f, material);
            template.layer = LayerMask.NameToLayer("Ignore Raycast");
            template.GetComponent<Collider>().isTrigger = true;

            Rigidbody body = template.AddComponent<Rigidbody>();
            body.useGravity = false;

            template.AddComponent<Projectile>();
            DamageOnTouch damage = template.AddComponent<DamageOnTouch>();
            SetProperty(damage, "_amount", property => property.floatValue = ProjectileDamage);
            SetProperty(damage, "_damageType", property => property.intValue = (int)DamageType.Physical);
            SetProperty(damage, "_targetLayers", property => property.intValue = 1 << 0);

            template.SetActive(false);
            return template;
        }

        private static void ConfigurePanel(
            InterfacesDemoPanel panel,
            HealthBehaviour crate,
            HealthBehaviour enemy,
            HealthBehaviour player)
        {
            string[] lines =
            {
                "Fire a projectile at each target. It deals 10 Physical damage and only knows IDamageable.",
                "Crate: 20 HP, no modifiers. Enemy: 20 HP, flat armor 2, then Physical x0.5.",
                "Player: 30 HP, regenerates 5 HP per second. Fire quickly to outpace it.",
                "Dead crates and enemies disappear. Reset restores everything."
            };
            SetProperty(panel, "_title", property => property.stringValue = "Interfaces demo");
            SetProperty(panel, "_lines", property =>
            {
                property.arraySize = lines.Length;
                for (int i = 0; i < lines.Length; i++)
                {
                    property.GetArrayElementAtIndex(i).stringValue = lines[i];
                }
            });

            string[] labels = { "Crate", "Enemy", "Player" };
            HealthBehaviour[] subjects = { crate, enemy, player };
            SetProperty(panel, "_rows", property =>
            {
                property.arraySize = subjects.Length;
                for (int i = 0; i < subjects.Length; i++)
                {
                    SerializedProperty row = property.GetArrayElementAtIndex(i);
                    row.FindPropertyRelative("_label").stringValue = labels[i];
                    row.FindPropertyRelative("_health._target").objectReferenceValue = subjects[i];
                }
            });
        }

        private static FlatArmor CreateArmor(float reduction)
        {
            FlatArmor armor = new();
            string reductionText = reduction.ToString("0.###", CultureInfo.InvariantCulture);
            JsonUtility.FromJsonOverwrite("{\"_reduction\":" + reductionText + "}", armor);
            return armor;
        }

        private static void SetModifiers(HealthBehaviour health, params IDamageModifier[] modifiers)
        {
            SerializedObject serialized = new(health);
            SerializedProperty list = serialized.FindProperty("_modifiers");
            list.arraySize = modifiers.Length;
            for (int i = 0; i < modifiers.Length; i++)
            {
                list.GetArrayElementAtIndex(i).managedReferenceValue = modifiers[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetProperty(UnityEngine.Object target, string path, Action<SerializedProperty> assign)
        {
            SerializedObject serialized = new(target);
            SerializedProperty property = serialized.FindProperty(path);
            if (property == null)
            {
                throw new InvalidOperationException($"{target.GetType().Name} has no serialized field '{path}'.");
            }

            assign(property);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreatePrimitive(
            PrimitiveType type,
            string objectName,
            Vector3 position,
            Vector3 scale,
            Material material)
        {
            GameObject primitive = ObjectFactory.CreatePrimitive(type);
            primitive.name = objectName;
            primitive.transform.SetPositionAndRotation(position, Quaternion.identity);
            primitive.transform.localScale = scale;
            primitive.GetComponent<Renderer>().sharedMaterial = material;
            return primitive;
        }

        private static Material GetMaterial(string folder, string materialName, Color color)
        {
            string path = folder + "/" + materialName + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Unlit/Color");
                if (shader == null)
                {
                    shader = Shader.Find("Sprites/Default");
                }

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            int slash = folder.LastIndexOf('/');
            string parent = folder.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1));
        }
    }
}
