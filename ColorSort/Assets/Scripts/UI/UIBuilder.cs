using System.Collections.Generic;
using ColorSortMaster.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ColorSortMaster.UI
{
    public enum ButtonStyle
    {
        Primary,
        Gold,
        Glass,
        Danger,
        Success,
        Ghost
    }

    /// <summary>
    /// Small factory used by both the editor scene builder and runtime-generated UI
    /// (level grid, toggles, popups). Keeps every screen visually consistent.
    /// All sprites live in Resources/Art so they can be loaded identically at runtime.
    /// </summary>
    public static class UIBuilder
    {
        public const string ArtFolder = "Art/";
        private static Font _font;
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        private static readonly HashSet<string> MissingLogged = new HashSet<string>();

        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return _font;
            }
        }

        public static Sprite Sprite(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (SpriteCache.TryGetValue(name, out Sprite cached)) return cached;

            Sprite sprite = Resources.Load<Sprite>(ArtFolder + name);
            if (sprite == null && MissingLogged.Add(name))
            {
                Debug.LogWarning($"[UIBuilder] Missing sprite Resources/{ArtFolder}{name}");
            }
            SpriteCache[name] = sprite;
            return sprite;
        }

        /// <summary>Editor-only: drops cached lookups after regenerating the art folder.</summary>
        public static void ClearSpriteCache()
        {
            SpriteCache.Clear();
            MissingLogged.Clear();
        }

        public static GameObject Node(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
            return go;
        }

        public static RectTransform RectOf(Component c) => (RectTransform)c.transform;

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            rt.localScale = Vector3.one;
        }

        public static void Place(RectTransform rt, Vector2 anchor, Vector2 anchoredPos, Vector2 size)
        {
            Place(rt, anchor, anchor, anchoredPos, size);
        }

        public static Image Image(string name, Transform parent, string spriteName, Color color, UnityEngine.UI.Image.Type type = UnityEngine.UI.Image.Type.Sliced, bool raycast = false)
        {
            GameObject go = Node(name, parent);
            Image img = go.AddComponent<Image>();
            img.sprite = Sprite(spriteName);
            img.color = color;
            img.type = img.sprite != null ? type : UnityEngine.UI.Image.Type.Simple;
            img.raycastTarget = raycast;
            return img;
        }

        public static Image Icon(string name, Transform parent, string spriteName, Color color)
        {
            Image img = Image(name, parent, spriteName, color, UnityEngine.UI.Image.Type.Simple, false);
            img.preserveAspect = true;
            return img;
        }

        public static Text Text(string name, Transform parent, string content, int fontSize, Color color,
            FontStyle style = FontStyle.Bold, TextAnchor align = TextAnchor.MiddleCenter)
        {
            GameObject go = Node(name, parent);
            Text txt = go.AddComponent<Text>();
            txt.font = Font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.fontStyle = style;
            txt.alignment = align;
            txt.raycastTarget = false;
            txt.supportRichText = true;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        public static Shadow AddShadow(Graphic target, float alpha = 0.35f, float distanceY = -8f, float distanceX = 0f)
        {
            Shadow shadow = target.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.02f, 0.02f, 0.09f, alpha);
            shadow.effectDistance = new Vector2(distanceX, distanceY);
            shadow.useGraphicAlpha = true;
            return shadow;
        }

        public static Outline AddTextOutline(Graphic target, Color color, float thickness = 2f)
        {
            Outline outline = target.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(thickness, -thickness);
            return outline;
        }

        /// <summary>Adds a soft colour bloom behind an element.</summary>
        public static Image AddGlow(Transform parent, string name, Color color, Vector2 size, Vector2 offset)
        {
            Image glow = Image(name, parent, "glow", color, UnityEngine.UI.Image.Type.Simple, false);
            Place(glow.rectTransform, new Vector2(0.5f, 0.5f), offset, size);
            glow.raycastTarget = false;
            return glow;
        }

        // ------------------------------------------------------------------
        //  BUTTONS
        // ------------------------------------------------------------------
        public static Button Button(
            string name,
            Transform parent,
            string label,
            int fontSize,
            ButtonStyle style,
            Vector2 size,
            out Text labelText,
            string iconName = null,
            Color? labelColor = null)
        {
            Color textColor = labelColor ?? DefaultTextColorFor(style);
            string spriteName = SpriteFor(style);

            GameObject root = Node(name, parent);
            root.GetComponent<RectTransform>().sizeDelta = size;

            Image bg = root.AddComponent<Image>();
            bg.sprite = Sprite(spriteName);
            bg.type = bg.sprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            bg.color = Color.white;
            bg.raycastTarget = true;

            Shadow shadow = AddShadow(bg, style == ButtonStyle.Primary || style == ButtonStyle.Gold ? 0.26f : 0.18f, -6f);
            shadow.effectColor = new Color(0.02f, 0.02f, 0.1f, style == ButtonStyle.Primary || style == ButtonStyle.Gold ? 0.26f : 0.18f);

            // The generated sprite carries its own soft top light; no extra
            // translucent sheen is layered on top of the button.
            Button button = root.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            ColorBlock colors = button.colors;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.85f);
            button.colors = colors;

            labelText = Text("Label", root.transform, label, fontSize, textColor, FontStyle.Bold);
            RectTransform labelRt = labelText.rectTransform;
            labelRt.offsetMin = new Vector2(iconName != null ? 34f : 12f, 4f);
            labelRt.offsetMax = new Vector2(-12f, -4f);

            if (iconName != null)
            {
                Image icon = Icon("Icon", root.transform, iconName, textColor);
                RectTransform iconRt = icon.rectTransform;
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0.5f, 0.5f);
                iconRt.anchoredPosition = new Vector2(58f, 0f);
                iconRt.sizeDelta = new Vector2(44f, 44f);
                labelRt.offsetMin = new Vector2(104f, 4f);
            }

            root.AddComponent<ButtonFX>();
            return button;
        }

        public static Button IconButton(string name, Transform parent, string iconName, ButtonStyle style, float size,
            out Image iconImage, Color? iconColor = null)
        {
            GameObject root = Node(name, parent);
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);

            Image bg = root.AddComponent<Image>();
            bg.sprite = Sprite(SpriteFor(style));
            bg.type = bg.sprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            bg.color = Color.white;
            bg.raycastTarget = true;
            AddShadow(bg, 0.2f, -5f);

            iconImage = Icon("Icon", root.transform, iconName, iconColor ?? DefaultTextColorFor(style));
            Place(iconImage.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.46f, size * 0.46f));

            Button button = root.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            root.AddComponent<ButtonFX>();
            return button;
        }

        public static Button TextButton(string name, Transform parent, string label, int fontSize, Color color, Vector2 size, out Text labelText)
        {
            GameObject root = Node(name, parent);
            root.GetComponent<RectTransform>().sizeDelta = size;
            Image hit = root.AddComponent<Image>();
            hit.sprite = Sprite("rounded");
            hit.type = UnityEngine.UI.Image.Type.Sliced;
            hit.color = new Color(1f, 1f, 1f, 0.01f);
            hit.raycastTarget = true;

            labelText = Text("Label", root.transform, label, fontSize, color, FontStyle.Bold);
            Button button = root.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            root.AddComponent<ButtonFX>();
            return button;
        }

        private static string SpriteFor(ButtonStyle style)
        {
            switch (style)
            {
                case ButtonStyle.Primary: return "btn_primary";
                case ButtonStyle.Gold: return "btn_gold";
                case ButtonStyle.Danger: return "btn_danger";
                case ButtonStyle.Success: return "btn_success";
                case ButtonStyle.Ghost: return "panel_glass_soft";
                default: return "btn_glass";
            }
        }

        private static Color DefaultTextColorFor(ButtonStyle style)
        {
            switch (style)
            {
                case ButtonStyle.Primary:
                case ButtonStyle.Danger:
                case ButtonStyle.Success:
                    return Color.white;
                case ButtonStyle.Gold:
                    return new Color(0.24f, 0.14f, 0.02f, 1f);
                default:
                    return GameSettings.PrimaryTextColor;
            }
        }

        // ------------------------------------------------------------------
        //  COMMON PIECES
        // ------------------------------------------------------------------
        public static Image Card(string name, Transform parent, Vector2 size, bool strong = false)
        {
            Image img = Image(name, parent, strong ? "panel_glass_strong" : "panel_glass", Color.white);
            img.rectTransform.sizeDelta = size;
            return img;
        }

        public static Image Pill(string name, Transform parent, Vector2 size, Color fill)
        {
            Image img = Image(name, parent, "chip", fill);
            img.rectTransform.sizeDelta = size;
            return img;
        }

        public static Text LabelIn(RectTransform container, string name, string content, int size, Color color,
            FontStyle style = FontStyle.Bold, TextAnchor align = TextAnchor.MiddleCenter)
        {
            Text txt = Text(name, container, content, size, color, style, align);
            Stretch(txt.rectTransform);
            return txt;
        }

        public static CanvasGroup EnsureCanvasGroup(GameObject go)
        {
            CanvasGroup group = go.GetComponent<CanvasGroup>();
            if (group == null) group = go.AddComponent<CanvasGroup>();
            return group;
        }

        /// <summary>Depth-first lookup that works even for inactive children.</summary>
        public static Transform FindDeep(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        public static T FindDeep<T>(Transform root, string name) where T : Component
        {
            Transform found = FindDeep(root, name);
            return found != null ? found.GetComponent<T>() : null;
        }
    }
}
