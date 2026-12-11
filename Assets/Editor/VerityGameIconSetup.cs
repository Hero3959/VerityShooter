#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace VerityShooter.EditorTools
{
    /// <summary>Sets the game icon via serialized PlayerSettings so it saves to disk.</summary>
    public static class VerityGameIconSetup
    {
        private const string IconPath = "Assets/VerityShooter/Editor/VerityShooter_Icon.png";

        [MenuItem("Verity Shooter/Apply Game Icon")]
        public static void ApplyFromCommandLine()
        {
            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null) { Debug.LogError("[VerityIcon] Icon not found"); EditorApplication.Exit(1); return; }

            PlayerSettings.productName = "Verity Shooter";
            PlayerSettings.companyName = "Verity Fan Remake";
            PlayerSettings.bundleVersion = "1.0.0";

            // Use public API and force save
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Standalone, new[] { icon });

            // Force write ProjectSettings to disk with serialized object
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            foreach (var obj in settings)
            {
                var so = new SerializedObject(obj);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(obj);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[VerityIcon] Icon assigned: " + icon.width + "x" + icon.height);
            EditorApplication.Exit(0);
        }
    }
}
#endif