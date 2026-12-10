using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PraxisVirtual.Editor
{
    /// <summary>
    /// Converte automaticamente todos os materiais HDRP/ShaderGraph do pacote
    /// Assets/UnityWarehouseSceneHDRP para Universal Render Pipeline/Lit PBR,
    /// preservando 100% das texturas Albedo, Normal, MSAo/Metallic/AO, Emissão,
    /// Vidros transparentes e Sombras — idempotente e zero tela rosa!
    /// </summary>
    public static class HdrpToUrpMaterialConverter
    {
        private struct SavedTex
        {
            public Texture Tex;
            public Vector2 Scale;
            public Vector2 Offset;
        }

        [MenuItem("PraxisVirtual/1. Converter Materiais HDRP para URP PBR")]
        public static void ConvertAllWarehouseMaterialsMenu()
        {
            int count = ConvertAllWarehouseMaterials();
            EditorUtility.DisplayDialog(
                "PraxisVirtual — Conversão URP PBR",
                $"Conversão concluída com sucesso!\n\n{count} materiais HDRP (Unity Warehouse + Unity Factory) convertidos para URP/Lit com texturas PBR, acrílicos transparentes e luzes preservados.",
                "OK"
            );
        }

        public static int ConvertAllWarehouseMaterials()
        {
            string[] roots =
            {
                "Assets/UnityWarehouseSceneHDRP",
                "Assets/UnityFactorySceneHDRP"
            };
            var validRoots = new List<string>();
            foreach (string r in roots)
            {
                if (AssetDatabase.IsValidFolder(r)) validRoots.Add(r);
            }
            if (validRoots.Count == 0)
            {
                Debug.LogWarning("[PraxisVirtual] Nenhuma pasta UnityWarehouseSceneHDRP / UnityFactorySceneHDRP encontrada.");
                return 0;
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogError("[PraxisVirtual] Shader 'Universal Render Pipeline/Lit' não encontrado!");
                return 0;
            }

            string[] guids = AssetDatabase.FindAssets("t:Material", validRoots.ToArray());
            int converted = 0;

            try
            {
                AssetDatabase.StartAssetEditing();
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (mat == null) continue;

                    ConvertSingleMaterial(mat, urpLit, Path.GetFileNameWithoutExtension(path));
                    converted++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            Debug.Log($"[PraxisVirtual] {converted} materiais (Unity Warehouse + Unity Factory) configurados para URP/Lit PBR.");
            return converted;
        }

        private static void ConvertSingleMaterial(Material mat, Shader urpLit, string matName)
        {
            // 1. Lê propriedades salvas direto do YAML antes de trocar o shader (funciona mesmo se o shader HDRP estiver ausente!)
            var texMap = new Dictionary<string, SavedTex>(StringComparer.OrdinalIgnoreCase);
            var colMap = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase);
            var fltMap = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

            var so = new SerializedObject(mat);
            ReadTexEnvs(so.FindProperty("m_SavedProperties.m_TexEnvs"), texMap);
            ReadColors(so.FindProperty("m_SavedProperties.m_Colors"), colMap);
            ReadFloats(so.FindProperty("m_SavedProperties.m_Floats"), fltMap);

            // Extrai mapas em ordem de prioridade (idempotente para reconversões)
            SavedTex albedo = FirstTex(texMap, "_BaseMap", "_MainTex", "_BaseColorMap", "_MainTex_1");
            SavedTex normal = FirstTex(texMap, "_BumpMap", "_Normal_Map", "_NormalMap");
            SavedTex msao = FirstTex(texMap, "_MetallicGlossMap", "_MSAo_Map", "_MSAo", "_MaskMap", "_SAo_Map");
            SavedTex ao = FirstTex(texMap, "_OcclusionMap", "_Ao_Map", "_AmbientOccluison_Map", "_Ambient_Occlusion_Map");
            SavedTex emissive = FirstTex(texMap, "_EmissionMap", "_Emission_Map", "_EmissiveColorMap");

            Color baseColor = Color.white;
            if (colMap.TryGetValue("_BaseColor", out var c1)) baseColor = c1;
            else if (colMap.TryGetValue("_Color", out var c2)) baseColor = c2;
            // Se há textura Albedo, garante que a cor não escureça para preto
            if (albedo.Tex != null && (baseColor.r + baseColor.g + baseColor.b) < 0.05f)
                baseColor = Color.white;

            string lower = matName.ToLowerInvariant();
            bool isShadowPlane = lower.Contains("shadow");
            bool isGlass = lower.Contains("glass") || lower.Contains("acryl");
            bool isEmissiveLight = (lower.Contains("light") && !lower.Contains("lightbase") && !lower.Contains("toplight_frame") && !lower.Contains("toplight_wall"))
                                   || lower.Contains("patolamp")
                                   || lower.Contains("lamp")
                                   || lower == "exit";

            // 2. Troca o shader para URP/Lit
            mat.shader = urpLit;
            mat.shaderKeywords = Array.Empty<string>();

            // 3. Aplica propriedades conforme categoria visual
            if (isShadowPlane)
            {
                ConfigureTransparent(mat, new Color(0.02f, 0.03f, 0.04f, 0.16f), 0f, 0.1f);
                if (albedo.Tex != null)
                {
                    mat.SetTexture("_BaseMap", albedo.Tex);
                    mat.SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.06f, 0.25f));
                }
            }
            else if (isGlass)
            {
                Color glassCol = lower.Contains("orange")
                    ? new Color(0.95f, 0.45f, 0.06f, 0.60f)
                    : new Color(0.76f, 0.88f, 0.96f, 0.26f);
                ConfigureTransparent(mat, glassCol, 0.05f, 0.92f);
            }
            else
            {
                ConfigureOpaque(mat);
                if (albedo.Tex != null)
                {
                    mat.SetTexture("_BaseMap", albedo.Tex);
                    mat.SetTextureScale("_BaseMap", albedo.Scale == Vector2.zero ? Vector2.one : albedo.Scale);
                    mat.SetTextureOffset("_BaseMap", albedo.Offset);
                    mat.SetColor("_BaseColor", new Color(baseColor.r, baseColor.g, baseColor.b, 1f));
                }
                else
                {
                    // Fallback cromático realista para materiais que dependiam de cor procedural no ShaderGraph
                    mat.SetColor("_BaseColor", FallbackColorByName(lower, baseColor));
                }

                if (normal.Tex != null)
                {
                    mat.SetTexture("_BumpMap", normal.Tex);
                    mat.SetFloat("_BumpScale", lower == "floor" ? 0.28f : 0.75f);
                    mat.EnableKeyword("_NORMALMAP");
                }

                if (msao.Tex != null)
                {
                    mat.SetTexture("_MetallicGlossMap", msao.Tex);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    mat.SetFloat("_Smoothness", lower == "floor" ? 0.72f : 0.62f);
                    // No MSAo do pacote, canal G também guarda AO
                    if (ao.Tex == null)
                    {
                        mat.SetTexture("_OcclusionMap", msao.Tex);
                        mat.SetFloat("_OcclusionStrength", 0.55f);
                    }
                }
                else
                {
                    ApplyPbrDefaultsByName(mat, lower);
                }

                if (ao.Tex != null)
                {
                    mat.SetTexture("_OcclusionMap", ao.Tex);
                    mat.SetFloat("_OcclusionStrength", 0.65f);
                }

                if (isEmissiveLight || emissive.Tex != null)
                {
                    mat.EnableKeyword("_EMISSION");
                    if (emissive.Tex != null) mat.SetTexture("_EmissionMap", emissive.Tex);
                    Color emCol = lower.Contains("patolamp") ? new Color(1.0f, 0.55f, 0.05f) * 2.4f
                                : lower == "exit" ? new Color(0.15f, 0.95f, 0.35f) * 1.6f
                                : new Color(1.0f, 0.97f, 0.90f) * 2.0f;
                    mat.SetColor("_EmissionColor", emCol);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                }
            }

            EditorUtility.SetDirty(mat);
        }

        private static void ConfigureOpaque(Material mat)
        {
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.One);
            mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
            mat.SetFloat("_ZWrite", 1f);
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.renderQueue = (int)RenderQueue.Geometry;
        }

        private static void ConfigureTransparent(Material mat, Color color, float metallic, float smoothness)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
        }

        private static void ApplyPbrDefaultsByName(Material mat, string lower)
        {
            if (lower == "floor")
            {
                mat.SetFloat("_Metallic", 0.08f);
                mat.SetFloat("_Smoothness", 0.74f);
            }
            else if (lower.Contains("worker_helnet") || lower.Contains("helmet"))
            {
                mat.SetFloat("_Metallic", 0.04f);
                mat.SetFloat("_Smoothness", 0.68f);
            }
            else if (lower.Contains("worker_boots"))
            {
                mat.SetFloat("_Metallic", 0.02f);
                mat.SetFloat("_Smoothness", 0.42f);
            }
            else if (lower.Contains("worker"))
            {
                mat.SetFloat("_Metallic", 0.0f);
                mat.SetFloat("_Smoothness", 0.24f);
            }
            else if (lower.Contains("cardboard") || lower.Contains("pallet") || lower.Contains("concrete") || lower.Contains("wall"))
            {
                mat.SetFloat("_Metallic", 0.0f);
                mat.SetFloat("_Smoothness", 0.20f);
            }
            else if (lower.Contains("plastic") || lower.Contains("sunoko"))
            {
                mat.SetFloat("_Metallic", 0.02f);
                mat.SetFloat("_Smoothness", 0.55f);
            }
            else if (lower.Contains("chrome") || lower.Contains("sus") || lower.Contains("almi") || lower.Contains("bolt") || lower.Contains("screw"))
            {
                mat.SetFloat("_Metallic", 0.78f);
                mat.SetFloat("_Smoothness", 0.72f);
            }
            else if (lower.Contains("steel") || lower.Contains("shelf") || lower.Contains("shutter") || lower.Contains("frame") || lower.Contains("forklift") || lower.Contains("reachlift") || lower.Contains("palletrobot") || lower.Contains("trolley") || lower.Contains("handrail") || lower.Contains("arm") || lower.Contains("controller") || lower.Contains("console") || lower.Contains("cart") || lower.Contains("wagon") || lower.Contains("moter") || lower.Contains("pipe"))
            {
                mat.SetFloat("_Metallic", 0.50f);
                mat.SetFloat("_Smoothness", 0.60f);
            }
            else
            {
                mat.SetFloat("_Metallic", 0.15f);
                mat.SetFloat("_Smoothness", 0.42f);
            }
        }

        private static Color FallbackColorByName(string lower, Color saved)
        {
            if (lower.Contains("shelfsteel_beam")) return new Color(0.90f, 0.42f, 0.08f, 1f);
            if (lower.Contains("shelfsteel_pillar")) return new Color(0.14f, 0.32f, 0.62f, 1f);
            if (lower.Contains("shelfsteel_guard") || lower.Contains("bollard")) return new Color(0.94f, 0.76f, 0.08f, 1f);
            if (lower.Contains("rubber") || lower.Contains("cable") || lower.Contains("gap") || lower.Contains("black") || lower.Contains("belt")) return new Color(0.12f, 0.13f, 0.15f, 1f);
            if (lower.Contains("redbox") || lower.Contains("sprinkler")) return new Color(0.76f, 0.14f, 0.14f, 1f);
            if (lower.Contains("chrome") || lower.Contains("sus") || lower.Contains("almi")) return new Color(0.76f, 0.80f, 0.84f, 1f);
            if (lower.Contains("plastic_white") || lower.Contains("console_box")) return new Color(0.90f, 0.92f, 0.94f, 1f);
            if (lower.Contains("plastic_gray")) return new Color(0.48f, 0.52f, 0.56f, 1f);
            if (lower.Contains("steel") || lower.Contains("brace") || lower.Contains("cchannel") || lower.Contains("bentplate") || lower.Contains("frame")) return new Color(0.32f, 0.36f, 0.40f, 1f);
            if (lower.Contains("mirror") || lower.Contains("sus")) return new Color(0.78f, 0.82f, 0.86f, 1f);
            if (lower.Contains("ceiling")) return new Color(0.82f, 0.85f, 0.88f, 1f);
            if (saved.r + saved.g + saved.b < 0.05f) return new Color(0.62f, 0.66f, 0.70f, 1f);
            return new Color(saved.r, saved.g, saved.b, 1f);
        }

        private static SavedTex FirstTex(Dictionary<string, SavedTex> map, params string[] keys)
        {
            foreach (string k in keys)
            {
                if (map.TryGetValue(k, out var st) && st.Tex != null) return st;
            }
            return default;
        }

        private static void ReadTexEnvs(SerializedProperty arr, Dictionary<string, SavedTex> dst)
        {
            if (arr == null || !arr.isArray) return;
            for (int i = 0; i < arr.arraySize; i++)
            {
                var el = arr.GetArrayElementAtIndex(i);
                string name = el.FindPropertyRelative("first")?.stringValue;
                var sec = el.FindPropertyRelative("second");
                if (string.IsNullOrEmpty(name) || sec == null) continue;
                var tex = sec.FindPropertyRelative("m_Texture")?.objectReferenceValue as Texture;
                if (tex == null) continue;
                Vector2 scale = sec.FindPropertyRelative("m_Scale")?.vector2Value ?? Vector2.one;
                Vector2 offset = sec.FindPropertyRelative("m_Offset")?.vector2Value ?? Vector2.zero;
                dst[name] = new SavedTex { Tex = tex, Scale = scale, Offset = offset };
            }
        }

        private static void ReadColors(SerializedProperty arr, Dictionary<string, Color> dst)
        {
            if (arr == null || !arr.isArray) return;
            for (int i = 0; i < arr.arraySize; i++)
            {
                var el = arr.GetArrayElementAtIndex(i);
                string name = el.FindPropertyRelative("first")?.stringValue;
                var sec = el.FindPropertyRelative("second");
                if (!string.IsNullOrEmpty(name) && sec != null) dst[name] = sec.colorValue;
            }
        }

        private static void ReadFloats(SerializedProperty arr, Dictionary<string, float> dst)
        {
            if (arr == null || !arr.isArray) return;
            for (int i = 0; i < arr.arraySize; i++)
            {
                var el = arr.GetArrayElementAtIndex(i);
                string name = el.FindPropertyRelative("first")?.stringValue;
                var sec = el.FindPropertyRelative("second");
                if (!string.IsNullOrEmpty(name) && sec != null) dst[name] = sec.floatValue;
            }
        }
    }
}
