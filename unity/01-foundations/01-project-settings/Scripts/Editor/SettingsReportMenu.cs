using UnityEditor;
using UnityEngine;

namespace Code101.ProjectSetup
{
    /// <summary>Menu entry that prints the settings report to the Console.</summary>
    public static class SettingsReportMenu
    {
        /// <summary>Logs <see cref="SettingsReportBuilder.Build"/> as one Console message.</summary>
        [MenuItem("Code101/Project Setup/Print Settings Report")]
        public static void PrintSettingsReport()
        {
            Debug.Log(SettingsReportBuilder.Build());
        }
    }
}
