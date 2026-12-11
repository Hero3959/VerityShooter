#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using VerityShooter.Utils;

namespace VerityShooter.EditorTools
{
    /// <summary>
    /// Imports the real Lord Verity Sketchfab model (FBX + textures) into Resources/Models/LordVerity
    /// as a URP-material prefab that BossModelLoader can load at runtime.
    /// Run: Unity -batchmode -executeMethod VerityShooter.EditorTools.VerityLordVerityImporter.ImportFromCommandLine
    /// </summary>
    public static class VerityLordVerityImporter
    {
        private const string FbxPath = "Assets/Resources/Models/LordVerity/LordVerity.fbx";
        private const string TextureDir = "Assets/Resources/Models/LordVerity/Textures";
        private const string PrefabPath = "Assets/Resources/Models/LordVerity.prefab";

        public static void ImportFromCommandLine()
        {
            // 1. Ensure the FBX is imported.
            if (!File.Exists(FbxPath))
            {
                Debug.LogError("[LordVerityImporter] FBX not found at " + FbxPath);
                EditorApplication.Exit(1);
                return;
            }

            AssetDatabase.ImportAsset(FbxPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.Refresh();

            // 2. Load the model.
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (model == null)
            {
                Debug.LogError("[LordVerityImporter] Failed to load FBX model.");
                EditorApplication.Exit(1);
                return;
            }

            // 3. Load all textures.
            Dictionary<string, Texture2D> textures = LoadTextures();
            Debug.Log("[LordVerityImporter] Loaded " + textures.Count + " textures.");

            // 4. Build the instance with URP materials.
            GameObject instance = new GameObject("LordVerity");
            Transform modelRoot = Object.Instantiate(model.transform, instance.transform);
            modelRoot.localPosition = Vector3.zero;
            modelRoot.localRotation = Quaternion.identity;
            modelRoot.localScale = Vector3.one;

            ApplyUrpMaterials(modelRoot, textures);

            // Rotate the lying-flat model upright (around X)
            modelRoot.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            // 6. Save prefab.
            string dir = Path.GetDirectoryName(PrefabPath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            if (File.Exists(PrefabPath)) AssetDatabase.DeleteAsset(PrefabPath);
            PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            Object.DestroyImmediate(instance);

            AssetDatabase.Refresh();
            Debug.Log("[LordVerityImporter] Prefab saved to " + PrefabPath);
            EditorApplication.Exit(0);
        }

        private static Dictionary<string, Texture2D> LoadTextures()
        {
            Dictionary<string, Texture2D> result = new Dictionary<string, Texture2D>();
            if (!Directory.Exists(TextureDir)) return result;
            // Import everything in the texture folder first.
            AssetDatabase.ImportAsset(TextureDir, ImportAssetOptions.ForceUpdate);
            AssetDatabase.Refresh();

            // Find all Texture2D assets in the texture folder by GUID (most reliable).
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { TextureDir });
            for (int i = 0; i < guids.Length; i++)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                if (tex != null)
                {
                    string key = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
                    result[key] = tex;
                }
            }
            return result;
        }

        private static Texture2D FindTexture(Dictionary<string, Texture2D> textures, params string[] keywords)
        {
            foreach (string keyword in keywords)
            {
                string k = keyword.ToLowerInvariant();
                foreach (var pair in textures)
                {
                    if (pair.Key.Contains(k)) return pair.Value;
                }
            }
            return null;
        }

        private static void ApplyUrpMaterials(Transform root, Dictionary<string, Texture2D> textures)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            Dictionary<Material, Material> converted = new Dictionary<Material, Material>();

            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer renderer = renderers[r];
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < materials.Length; m++)
                {
                    Material source = materials[m];
                    if (source == null || source.shader == null) continue;

                    Material target;
                    if (!converted.TryGetValue(source, out target))
                    {
                        target = BuildUrpMaterial(source, textures);
                        converted[source] = target;
                    }
                    materials[m] = target;
                    changed = true;
                }
                if (changed) renderer.sharedMaterials = materials;
            }
        }

        private static Material BuildUrpMaterial(Material source, Dictionary<string, Texture2D> textures)
        {
            string sourceName = source.name.ToLowerInvariant();
            Material mat = new Material(MaterialFactory.LitShader) { name = "VerityLV_" + source.name };

            // Base color / albedo texture.
            Texture2D albedo = FindTexture(textures, sourceName, "body", "veritymon", "lordverity", "clothes", "shoes", "hat", "teeth", "gums", "nails");
            if (albedo != null)
            {
                mat.SetTexture("_BaseMap", albedo);
                mat.SetTexture("_MainTex", albedo);
            }
            else
            {
                Color color = source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
                MaterialFactory.SetColor(mat, color);
            }

            // Normal map.
            Texture2D normal = FindTexture(textures, "normal");
            if (normal != null && mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", normal);

            // Smoothness / metallic.
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.22f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.22f);

            mat.enableInstancing = true;
            return mat;
        }

        private static Bounds CalculateBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }
    }
}
#endif