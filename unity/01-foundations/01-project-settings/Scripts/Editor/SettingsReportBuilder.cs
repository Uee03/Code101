using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace Code101.ProjectSetup
{
    /// <summary>Builds the text of the settings report that is compared with the checklist on the topic page.</summary>
    public static class SettingsReportBuilder
    {
        private const string ProjectSettingsAssetPath = "ProjectSettings/ProjectSettings.asset";
        private const string TemplateDefault = "template default";

        /// <summary>Reads the key settings from the open project and formats them one per line.</summary>
        /// <returns>Multi-line report text.</returns>
        public static string Build()
        {
            StringBuilder report = new();
            report.AppendLine("Code101 Project Setup report");
            report.AppendLine($"Unity version: {Application.unityVersion}");

            AppendPlayerSettings(report);
            AppendTimeAndPhysics(report);
            AppendQuality(report);
            AppendEditorSettings(report);
            return report.ToString();
        }

        private static void AppendPlayerSettings(StringBuilder report)
        {
            BuildTargetGroup group = EditorUserBuildSettings.selectedBuildTargetGroup;
            NamedBuildTarget target = NamedBuildTarget.FromBuildTargetGroup(group);
            report.AppendLine($"-- Player (build target: {target.TargetName})");
            AppendRow(report, "Company Name", PlayerSettings.companyName, "your own name, not a placeholder");
            AppendRow(report, "Product Name", PlayerSettings.productName, "the real game name");
            AppendRow(report, "Version", PlayerSettings.bundleVersion, "set per release");
            AppendRow(report, "Color Space", PlayerSettings.colorSpace, "Linear");
            AppendRow(report, "Active Input Handling", ReadActiveInputHandling(), "Input System Package (New)");
            AppendRow(report, "Scripting Backend", PlayerSettings.GetScriptingBackend(target),
                "Mono while iterating, IL2CPP for release where needed");
            AppendRow(report, "API Compatibility Level", PlayerSettings.GetApiCompatibilityLevel(target),
                ".NET Standard 2.1 unless a library needs .NET Framework");
            AppendRow(report, "Managed Stripping Level", PlayerSettings.GetManagedStrippingLevel(target),
                "template default; test a build before raising it");
        }

        private static void AppendTimeAndPhysics(StringBuilder report)
        {
            report.AppendLine("-- Time and physics");
            AppendRow(report, "Fixed Timestep", Time.fixedDeltaTime, "0.02 (template default)");
            AppendRow(report, "Maximum Allowed Timestep", Time.maximumDeltaTime, TemplateDefault);
            AppendRow(report, "Physics gravity", Physics.gravity, "(0, -9.81, 0) unless the game says otherwise");
            AppendRow(report, "Default Solver Iterations", Physics.defaultSolverIterations, TemplateDefault);
            AppendRow(report, "Default Solver Velocity Iterations", Physics.defaultSolverVelocityIterations,
                TemplateDefault);
            AppendRow(report, "Physics 2D gravity", Physics2D.gravity, "(0, -9.81) unless the game says otherwise");
            AppendRow(report, "Physics 2D Velocity Iterations", Physics2D.velocityIterations, TemplateDefault);
            AppendRow(report, "Physics 2D Position Iterations", Physics2D.positionIterations, TemplateDefault);
        }

        private static void AppendQuality(StringBuilder report)
        {
            report.AppendLine("-- Quality and rendering");
            string[] levelNames = QualitySettings.names;
            string activeLevel = levelNames[QualitySettings.GetQualityLevel()];
            AppendRow(report, "Active quality level", activeLevel, "a tier you chose");
            AppendRow(report, "VSync Count (active level)", QualitySettings.vSyncCount, "1 on desktop, see page");
            AppendRow(report, "Application.targetFrameRate", Application.targetFrameRate,
                "-1 default; set in code on mobile");
            AppendRow(report, "Graphics default pipeline asset", DescribeAsset(GraphicsSettings.defaultRenderPipeline),
                "one URP asset");
            for (int i = 0; i < levelNames.Length; i++)
            {
                AppendRow(report, $"Quality level '{levelNames[i]}' pipeline asset",
                    DescribeAsset(QualitySettings.GetRenderPipelineAssetAt(i)), "one URP asset per tier");
            }
        }

        private static void AppendEditorSettings(StringBuilder report)
        {
            report.AppendLine("-- Editor");
            bool optionsEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            EnterPlayModeOptions options = EditorSettings.enterPlayModeOptions;
            bool domainReloadOff = optionsEnabled && (options & EnterPlayModeOptions.DisableDomainReload) != 0;
            bool sceneReloadOff = optionsEnabled && (options & EnterPlayModeOptions.DisableSceneReload) != 0;
            AppendRow(report, "Enter Play Mode Options enabled", optionsEnabled, "False until you need speed");
            AppendRow(report, "Domain Reload disabled", domainReloadOff, "False unless statics are reset");
            AppendRow(report, "Scene Reload disabled", sceneReloadOff, "False");
        }

        private static string ReadActiveInputHandling()
        {
            // Not part of the PlayerSettings API: read the serialized field of ProjectSettings.asset.
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(ProjectSettingsAssetPath);
            if (assets == null || assets.Length == 0)
            {
                return "unknown (ProjectSettings.asset not readable)";
            }

            using (SerializedObject settings = new(assets[0]))
            {
                SerializedProperty property = settings.FindProperty("activeInputHandler");
                if (property == null)
                {
                    return "unknown (property activeInputHandler not found)";
                }

                return property.intValue switch
                {
                    0 => "Input Manager (Old)",
                    1 => "Input System Package (New)",
                    2 => "Both",
                    _ => $"unknown value {property.intValue}",
                };
            }
        }

        private static string DescribeAsset(Object asset)
        {
            return asset != null ? asset.name : "(none)";
        }

        private static void AppendRow(StringBuilder report, string name, object actual, string recommended)
        {
            report.AppendLine($"{name}: {actual}    [checklist: {recommended}]");
        }
    }
}
