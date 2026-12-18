using System;
using UnityEngine;
using UnityEngine.UI;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Kit de UI Moderna uGUI (1920x1080) compartilhado por Login, HUD, Diálogo Lateral com NPCs
    /// e Vitrine Visual do Dispenser de EPIs NR-06:
    /// - Fonte nítida nativa Windows (Segoe UI / Segoe UI Semibold com fallback seguro LegacyRuntime.ttf)
    /// - Sprites 9-slice procedurais com cantos arredondados via SDF (antialiasing limpo sem assets externos)
    /// - Paleta industrial SENAI 4.0 de alto contraste
    /// </summary>
    public static class PraxisUiKit
    {
        // Paleta Industrial Moderna SENAI 4.0
        public static readonly Color ColBgDark      = new Color(0.050f, 0.078f, 0.132f, 0.94f);
        public static readonly Color ColBgFloat     = new Color(0.055f, 0.086f, 0.145f, 0.92f);
        public static readonly Color ColCard        = new Color(0.088f, 0.130f, 0.208f, 0.96f);
        public static readonly Color ColCardAlt     = new Color(0.125f, 0.180f, 0.278f, 0.98f);
        public static readonly Color ColCardHover   = new Color(0.160f, 0.232f, 0.352f, 1.00f);
        public static readonly Color ColCardSel     = new Color(0.068f, 0.290f, 0.245f, 0.98f);
        public static readonly Color ColInput       = new Color(0.072f, 0.108f, 0.175f, 1.00f);
        public static readonly Color ColBorder      = new Color(0.240f, 0.360f, 0.520f, 0.55f);
        public static readonly Color ColCyan        = new Color(0.145f, 0.835f, 0.945f, 1.00f);
        public static readonly Color ColEmerald     = new Color(0.070f, 0.740f, 0.515f, 1.00f);
        public static readonly Color ColEmeraldDark = new Color(0.055f, 0.480f, 0.340f, 1.00f);
        public static readonly Color ColAmber       = new Color(0.965f, 0.640f, 0.080f, 1.00f);
        public static readonly Color ColRose        = new Color(0.940f, 0.260f, 0.365f, 1.00f);
        public static readonly Color ColTextMain    = new Color(0.960f, 0.978f, 1.000f, 1.00f);
        public static readonly Color ColTextMuted   = new Color(0.690f, 0.775f, 0.875f, 1.00f);

        private static Font _fontRegular;
        private static Font _fontBold;
        private static bool _fontBoldIsNativeWeight;
        private static Sprite _cardSprite;
        private static Sprite _btnSprite;
        private static Sprite _outlineSprite;
        private static Texture2D _cardTex;
        private static Texture2D _btnTex;
        private static Texture2D _outlineTex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCache()
        {
            _fontRegular = null;
            _fontBold = null;
            _fontBoldIsNativeWeight = false;
            _cardSprite = null;
            _btnSprite = null;
            _outlineSprite = null;
            _cardTex = null;
            _btnTex = null;
            _outlineTex = null;
        }

        public static Font FontRegular
        {
            get
            {
                if (_fontRegular == null)
                    _fontRegular = LoadCrispFont(new[] { "Segoe UI", "Arial", "Calibri" }, 32, out _);
                return _fontRegular;
            }
        }

        public static Font FontBold
        {
            get
            {
                if (_fontBold == null)
                    _fontBold = LoadCrispFont(new[] { "Segoe UI Semibold", "Segoe UI Bold", "Arial Bold", "Segoe UI", "Arial" }, 32, out _fontBoldIsNativeWeight);
                return _fontBold;
            }
        }

        public static Sprite CardSprite
        {
            get
            {
                if (_cardSprite == null)
                {
                    _cardTex = BuildRoundedRectTexture(64, 14f, 0f);
                    _cardSprite = Sprite.Create(_cardTex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(16, 16, 16, 16));
                }
                return _cardSprite;
            }
        }

        public static Sprite ButtonSprite
        {
            get
            {
                if (_btnSprite == null)
                {
                    _btnTex = BuildRoundedRectTexture(48, 10f, 0f);
                    _btnSprite = Sprite.Create(_btnTex, new Rect(0, 0, 48, 48), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
                }
                return _btnSprite;
            }
        }

        public static Sprite OutlineSprite
        {
            get
            {
                if (_outlineSprite == null)
                {
                    _outlineTex = BuildRoundedRectTexture(64, 14f, 2.0f);
                    _outlineSprite = Sprite.Create(_outlineTex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(16, 16, 16, 16));
                }
                return _outlineSprite;
            }
        }

        private static Font LoadCrispFont(string[] osCandidates, int baseSize, out bool hasNativeBoldWeight)
        {
            hasNativeBoldWeight = false;
#if !UNITY_WEBGL || UNITY_EDITOR
            try
            {
                string[] installed = Font.GetOSInstalledFontNames();
                if (installed != null && installed.Length > 0)
                {
                    for (int c = 0; c < osCandidates.Length; c++)
                    {
                        for (int i = 0; i < installed.Length; i++)
                        {
                            if (string.Equals(installed[i], osCandidates[c], StringComparison.OrdinalIgnoreCase))
                            {
                                var dyn = Font.CreateDynamicFontFromOSFont(installed[i], baseSize);
                                if (dyn != null)
                                {
                                    string low = installed[i].ToLowerInvariant();
                                    hasNativeBoldWeight = low.Contains("bold") || low.Contains("semibold");
                                    return dyn;
                                }
                            }
                        }
                    }
                }
            }
            catch { /* fallback seguro abaixo */ }
#endif
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        /// <summary>
        /// Gera textura 9-slice com cantos arredondados via SDF (borderThickness == 0 -> preenchido; > 0 -> borda vazada).
        /// </summary>
        private static Texture2D BuildRoundedRectTexture(int size, float radius, float borderThickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            var px = new Color32[size * size];
            float half = size * 0.5f;
            float bx = half - radius - 1f;
            float by = half - radius - 1f;

            for (int y = 0; y < size; y++)
            {
                float dy = Mathf.Abs(y + 0.5f - half) - by;
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) - bx;
                    float ox = Mathf.Max(dx, 0f);
                    float oy = Mathf.Max(dy, 0f);
                    float inside = Mathf.Min(Mathf.Max(dx, dy), 0f);
                    float sdf = Mathf.Sqrt(ox * ox + oy * oy) + inside - radius;

                    float alpha;
                    if (borderThickness <= 0.01f)
                    {
                        alpha = Mathf.Clamp01(0.5f - sdf);
                    }
                    else
                    {
                        float outer = Mathf.Clamp01(0.5f - sdf);
                        float inner = Mathf.Clamp01(0.5f - (sdf + borderThickness));
                        alpha = Mathf.Clamp01(outer - inner);
                    }
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        public static GameObject MakeRoundedPanel(string name, Transform parent, Color col, bool useSmallRadius = false, bool raycast = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = useSmallRadius ? ButtonSprite : CardSprite;
            img.type = Image.Type.Sliced;
            img.color = col;
            img.raycastTarget = raycast;
            return go;
        }

        public static Image AddBorderOutline(Transform parent, Color col)
        {
            var go = new GameObject("Outline", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            StretchFull(go);
            var img = go.GetComponent<Image>();
            img.sprite = OutlineSprite;
            img.type = Image.Type.Sliced;
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        public static Text MakeText(string name, Transform parent, string text, int size, FontStyle style, Color col, TextAnchor align, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            bool wantBold = (style == FontStyle.Bold || style == FontStyle.BoldAndItalic);
            t.font = wantBold ? FontBold : FontRegular;
            // EVITA DOUBLE-BOLDING (não aplica FontStyle.Bold sintético sobre Segoe UI Semibold/Bold nativo — mantém letras 100% nítidas!)
            if (wantBold && _fontBoldIsNativeWeight)
                t.fontStyle = style == FontStyle.BoldAndItalic ? FontStyle.Italic : FontStyle.Normal;
            else
                t.fontStyle = style;
            t.text = text;
            t.fontSize = size <= 13 ? size + 1 : size;
            t.color = col;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = raycast;
            StretchFull(go);
            return t;
        }

        public static GameObject MakeButton(string name, Transform parent, string label, Color bg, Color txtCol, int fontSize, Action onClick)
        {
            var go = MakeRoundedPanel(name, parent, bg, useSmallRadius: true, raycast: true);
            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.14f, 1.18f, 1f);
            colors.pressedColor = new Color(0.86f, 0.88f, 0.92f, 1f);
            colors.disabledColor = new Color(0.55f, 0.58f, 0.62f, 0.7f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            MakeText("Label", go.transform, label, fontSize, FontStyle.Bold, txtCol, TextAnchor.MiddleCenter);
            return go;
        }

        public static InputField MakeInputField(string name, Transform parent, string initialText, string placeholderText, int fontSize = 17)
        {
            var go = MakeRoundedPanel(name, parent, ColInput, useSmallRadius: true, raycast: true);
            AddBorderOutline(go.transform, ColBorder);
            var inp = go.AddComponent<InputField>();
            var txt = MakeText("Text", go.transform, "", fontSize, FontStyle.Bold, ColTextMain, TextAnchor.MiddleLeft);
            SetRect(txt.gameObject, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-28, -10));
            txt.supportRichText = false;
            var ph = MakeText("Placeholder", go.transform, placeholderText, fontSize - 1, FontStyle.Normal, new Color(0.54f, 0.64f, 0.76f, 0.85f), TextAnchor.MiddleLeft);
            SetRect(ph.gameObject, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-28, -10));
            inp.textComponent = txt;
            inp.placeholder = ph;
            inp.text = initialText;
            inp.caretColor = ColCyan;
            inp.selectionColor = new Color(0.14f, 0.72f, 0.88f, 0.35f);
            return inp;
        }

        public static void StretchFull(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static void SetRect(GameObject go, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
