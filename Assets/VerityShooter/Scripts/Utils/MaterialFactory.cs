using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VerityShooter.Utils
{
    /// <summary>
    /// Creates materials that work in URP when it is active and fall back to the
    /// built-in pipeline otherwise. Everything is created at runtime so the project
    /// has no binary material dependencies.
    /// </summary>
    public static class MaterialFactory
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        private static Shader _lit;
        private static Shader _unlit;

        /// <summary>True when a Scriptable Render Pipeline (URP) is assigned in Graphics settings.</summary>
        public static bool SrpActive
        {
            get
            {
                RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
                return pipeline != null && pipeline.GetType().Name.IndexOf("Universal", System.StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }

        public static Shader LitShader
        {
            get
            {
                if (_lit != null) return _lit;
                if (SrpActive)
                {
                    _lit = Shader.Find("Universal Render Pipeline/Lit");
                    if (_lit == null) _lit = Shader.Find("Standard");
                }
                else
                {
                    _lit = Shader.Find("Standard");
                    if (_lit == null) _lit = Shader.Find("Universal Render Pipeline/Lit");
                }
                return _lit;
            }
        }

        public static Shader UnlitShader
        {
            get
            {
                if (_unlit != null) return _unlit;
                _unlit = SrpActive ? Shader.Find("Universal Render Pipeline/Unlit") : Shader.Find("Unlit/Color");
                if (_unlit == null) _unlit = Shader.Find("Universal Render Pipeline/Unlit");
                if (_unlit == null) _unlit = Shader.Find("Unlit/Color");
                return _unlit;
            }
        }

        private static Shader UnlitFor(bool textured, bool transparent)
        {
            if (SrpActive)
            {
                Shader urp = Shader.Find("Universal Render Pipeline/Unlit");
                if (urp != null) return urp;
            }
            if (textured) return Shader.Find(transparent ? "Unlit/Transparent" : "Unlit/Texture");
            return Shader.Find(transparent ? "Unlit/Transparent" : "Unlit/Color");
        }

        public static Material Lit(string key, Color color, float smoothness = 0.18f, float metallic = 0f)
        {
            string id = "lit:" + key + ":" + ColorUtility.ToHtmlStringRGBA(color) + ":" + smoothness + ":" + metallic;
            if (Cache.TryGetValue(id, out Material cached) && cached != null) return cached;

            Material mat = new Material(LitShader) { name = "Verity_" + key };
            SetColor(mat, color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            mat.enableInstancing = true;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
            Cache[id] = mat;
            return mat;
        }

        public static Material TexturedLit(string key, Texture2D texture, Color tint, float smoothness = 0.12f)
        {
            string id = "texlit:" + key + ":" + (texture != null ? texture.GetHashCode() : 0) + ":" + ColorUtility.ToHtmlStringRGBA(tint);
            if (Cache.TryGetValue(id, out Material cached) && cached != null) return cached;

            Material mat = new Material(LitShader) { name = "Verity_" + key };
            SetColor(mat, tint);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", texture);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            mat.enableInstancing = true;
            Cache[id] = mat;
            return mat;
        }

        public static Material Unlit(string key, Color color, bool transparent = false, bool doubleSided = false)
        {
            string id = "unlit:" + key + ":" + ColorUtility.ToHtmlStringRGBA(color) + ":" + transparent + ":" + doubleSided;
            if (Cache.TryGetValue(id, out Material cached) && cached != null) return cached;

            Material mat = new Material(UnlitFor(false, transparent)) { name = "Verity_Unlit_" + key };
            SetColor(mat, color);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
            if (doubleSided && mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            if (transparent) MakeTransparent(mat);
            mat.enableInstancing = true;
            Cache[id] = mat;
            return mat;
        }

        public static Material TexturedUnlit(string key, Texture2D texture, Color tint, bool transparent = false, bool doubleSided = false)
        {
            string id = "texunlit:" + key + ":" + (texture != null ? texture.GetHashCode() : 0) + ":" + ColorUtility.ToHtmlStringRGBA(tint) + ":" + transparent + ":" + doubleSided;
            if (Cache.TryGetValue(id, out Material cached) && cached != null) return cached;

            Material mat = new Material(UnlitFor(true, transparent)) { name = "Verity_UnlitTex_" + key };
            SetColor(mat, tint);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", texture);
            if (doubleSided && mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            if (transparent) MakeTransparent(mat);
            Cache[id] = mat;
            return mat;
        }

        public static Material UniqueTransparent(Color color)
        {
            Material mat = new Material(UnlitFor(false, true)) { name = "Verity_FX_Transparent" };
            SetColor(mat, color);
            MakeTransparent(mat);
            return mat;
        }

        public static void SetColor(Material mat, Color color)
        {
            if (mat == null) return;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", color * 0.15f);
            }
        }

        public static void SetEmission(Material mat, Color color, float strength)
        {
            if (mat == null) return;
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * Mathf.Max(0f, strength));
            }
        }

        public static void MakeTransparent(Material mat)
        {
            if (mat == null) return;

            // URP and the built-in Standard shader both read the blend state from
            // material properties, but they expect different bookkeeping. Set both
            // sets so transparent FX look identical under either pipeline.
            mat.SetOverrideTag("RenderType", "Transparent");
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_BlendOp")) mat.SetFloat("_BlendOp", (float)UnityEngine.Rendering.BlendOp.Add);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0f);
            if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 3f);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }
    }
}
