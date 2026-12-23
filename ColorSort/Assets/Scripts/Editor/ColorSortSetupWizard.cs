using System.IO;
using ColorSortMaster.Ads;
using ColorSortMaster.Core;
using ColorSortMaster.Data;
using ColorSortMaster.Gameplay;
using ColorSortMaster.UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ColorSortMaster.EditorTools
{
    /// <summary>
    /// One-click reconstruction of the whole game: procedural art, the tube prefab,
    /// all four scenes with fully bound serialized references, build settings and the
    /// Android player settings needed for a store build.
    /// Menu: Tools > Color Sort Master > Rebuild Game (Art + Scenes)
    /// Batch: -executeMethod ColorSortMaster.EditorTools.ColorSortSetupWizard.BuildAll
    /// </summary>
    public static class ColorSortSetupWizard
    {
        private const string ScenesFolder = "Assets/Scenes";
        private const string PrefabsFolder = "Assets/Prefabs";
        private const string ResourcesFolder = "Assets/Resources";
        private const string TubePrefabPath = PrefabsFolder + "/TubePrefab.prefab";
        private const string AdSettingsPath = ResourcesFolder + "/AdSettings.asset";
        private const string PrivacyPath = ResourcesFolder + "/PrivacyPolicy.txt";

        /// <summary>When true, skip modal dialogs so the rebuild can be driven externally.</summary>
        internal static bool AutomationMode;

        // ==================================================================
        //  ENTRY POINTS
        // ==================================================================
        [MenuItem("Tools/Color Sort Master/Rebuild Game (Art + Scenes)", priority = 0)]
        public static void RebuildAll()
        {
            Run(true);
        }

        [MenuItem("Tools/Color Sort Master/Rebuild Scenes Only", priority = 1)]
        public static void RebuildScenesOnly()
        {
            Run(false);
        }

        [MenuItem("Tools/Color Sort Master/Regenerate Art Only", priority = 2)]
        public static void RegenerateArtOnly()
        {
            ProceduralArt.GenerateAll();
        }

        /// <summary>Batch-mode entry point.</summary>
        public static void BuildAll()
        {
            Run(true);
        }

        private static void Run(bool regenerateArt)
        {
            if (!Application.isBatchMode && EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Wizard] Exit Play Mode before rebuilding.");
                return;
            }

            if (!Application.isBatchMode &&
                !AutomationMode &&
                EditorSceneManager.GetActiveScene().isDirty &&
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureFolder("Assets", "Scenes");
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets", "Resources");

            if (regenerateArt)
            {
                ProceduralArt.GenerateAll();
            }

            EnsurePrivacyPolicy();
            EnsureAdSettings();

            BuildSplashScene();
            BuildHomeScene();
            BuildLevelSelectionScene();
            BuildGameplayScene();

            ConfigureBuildSettings();
            ConfigurePlayerSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Wizard] Rebuild complete: art, prefab and 4 scenes are up to date.");
        }

        // ==================================================================
        //  ASSETS
        // ==================================================================
        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static void EnsureAdSettings()
        {
            if (AssetDatabase.LoadAssetAtPath<AdSettings>(AdSettingsPath) != null) return;

            AdSettings settings = ScriptableObject.CreateInstance<AdSettings>();
            AssetDatabase.CreateAsset(settings, AdSettingsPath);
            Debug.Log("[Wizard] Created " + AdSettingsPath + " with Google TEST ad units.");
        }

        private static void EnsurePrivacyPolicy()
        {
            string existing = File.Exists(PrivacyPath) ? File.ReadAllText(PrivacyPath) : null;
            if (existing == PrivacyPolicyText) return;

            File.WriteAllText(PrivacyPath, PrivacyPolicyText);
            AssetDatabase.ImportAsset(PrivacyPath);
            Debug.Log("[Wizard] Wrote " + PrivacyPath);
        }

        // ==================================================================
        //  SCENE SCAFFOLD
        // ==================================================================
        private static Scene CreateEmptyScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";

            Camera cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = GameSettings.BackgroundTop;
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.cullingMask = 0;
            cam.depth = -1;

            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            InputSystemUIInputModule module = es.GetComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();

            return scene;
        }

        private static Canvas CreateCanvas()
        {
            GameObject go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(GameSettings.ReferenceWidth, GameSettings.ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;

            return canvas;
        }

        private static void CreateBackground(Transform canvas)
        {
            RectTransform bg = FullNode(canvas, "Background");
            bg.gameObject.AddComponent<AnimatedBackground>();
        }

        private static RectTransform CreateContentRoot(Transform canvas)
        {
            RectTransform safe = FullNode(canvas, "SafeArea");
            safe.gameObject.AddComponent<SafeAreaFitter>();

            RectTransform content = FullNode(safe, "Content");
            content.gameObject.AddComponent<BannerSafeArea>();
            return content;
        }

        private static RectTransform CreateOverlay(Transform canvas)
        {
            RectTransform overlay = FullNode(canvas, "Overlay");
            overlay.SetAsLastSibling();
            return overlay;
        }

        private static void SaveScene(Scene scene, string fileName)
        {
            EditorSceneManager.SaveScene(scene, ScenesFolder + "/" + fileName + ".unity");
        }

        // ==================================================================
        //  UI HELPERS
        // ==================================================================
        private static RectTransform FullNode(Transform parent, string name)
        {
            GameObject go = UIBuilder.Node(name, parent);
            return (RectTransform)go.transform;
        }

        private static RectTransform AnchoredNode(Transform parent, string name, Vector4 anchorFour,
            Vector2 position, Vector2 size)
        {
            Vector2 anchor = new Vector2(anchorFour.x, anchorFour.y);
            Vector2 pivot = new Vector2(anchorFour.z, anchorFour.w);

            GameObject go = UIBuilder.Node(name, parent);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        private static RectTransform TopCenter(Transform parent, string name, Vector2 position, Vector2 size)
        {
            return AnchoredNode(parent, name, new Vector4(0.5f, 1f, 0.5f, 1f), position, size);
        }

        private static RectTransform BottomCenter(Transform parent, string name, Vector2 position, Vector2 size)
        {
            return AnchoredNode(parent, name, new Vector4(0.5f, 0f, 0.5f, 0f), position, size);
        }

        private static RectTransform CenterNode(Transform parent, string name, Vector2 position, Vector2 size)
        {
            return AnchoredNode(parent, name, new Vector4(0.5f, 0.5f, 0.5f, 0.5f), position, size);
        }

        private static RectTransform TopLeft(Transform parent, string name, Vector2 position, Vector2 size)
        {
            return AnchoredNode(parent, name, new Vector4(0f, 1f, 0f, 1f), position, size);
        }

        private static RectTransform TopRight(Transform parent, string name, Vector2 position, Vector2 size)
        {
            return AnchoredNode(parent, name, new Vector4(1f, 1f, 1f, 1f), position, size);
        }

        private static RectTransform BottomLeft(Transform parent, string name, Vector2 position, Vector2 size)
        {
            return AnchoredNode(parent, name, new Vector4(0f, 0f, 0f, 0f), position, size);
        }

        private static Text CreateText(Transform parent, string name, string content, int fontSize, Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            return UIBuilder.Text(name, parent, content, fontSize, color, style, alignment);
        }

        private static Text PlaceText(Transform parent, string name, string content, int fontSize, Color color,
            Vector4 anchorFour, Vector2 position, Vector2 size,
            TextAnchor alignment = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            Text text = CreateText(parent, name, content, fontSize, color, alignment, style);
            RectTransform rt = text.rectTransform;
            rt.anchorMin = new Vector2(anchorFour.x, anchorFour.y);
            rt.anchorMax = new Vector2(anchorFour.x, anchorFour.y);
            rt.pivot = new Vector2(anchorFour.z, anchorFour.w);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return text;
        }

        private static Image CreateIcon(Transform parent, string name, string spriteName, Color color,
            Vector4 anchorFour, Vector2 position, Vector2 size)
        {
            Image image = UIBuilder.Icon(name, parent, spriteName, color);
            RectTransform rt = image.rectTransform;
            rt.anchorMin = new Vector2(anchorFour.x, anchorFour.y);
            rt.anchorMax = new Vector2(anchorFour.x, anchorFour.y);
            rt.pivot = new Vector2(anchorFour.z, anchorFour.w);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return image;
        }

        private static Image CreateImage(Transform parent, string name, string spriteName, Color color,
            Vector4 anchorFour, Vector2 position, Vector2 size,
            Image.Type type = Image.Type.Sliced, bool raycast = false)
        {
            Image image = UIBuilder.Image(name, parent, spriteName, color, type, raycast);
            RectTransform rt = image.rectTransform;
            rt.anchorMin = new Vector2(anchorFour.x, anchorFour.y);
            rt.anchorMax = new Vector2(anchorFour.x, anchorFour.y);
            rt.pivot = new Vector2(anchorFour.z, anchorFour.w);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return image;
        }

        private static Image CreateCard(Transform parent, string name, Vector2 position, Vector2 size, bool strong = false)
        {
            Image card = CreateImage(parent, name, strong ? "panel_glass_strong" : "panel_glass", Color.white,
                new Vector4(0.5f, 0.5f, 0.5f, 0.5f), position, size);
            card.raycastTarget = false;
            return card;
        }

        private static Image CreateScrim(Transform parent, string name)
        {
            RectTransform rt = FullNode(parent, name);
            Image scrim = rt.gameObject.AddComponent<Image>();
            scrim.color = GameSettings.Scrim;
            scrim.raycastTarget = true;
            return scrim;
        }

        private static Button CreateButton(Transform parent, string name, string label, int fontSize,
            ButtonStyle style, Vector4 anchorFour, Vector2 position, Vector2 size,
            out Text labelText, string iconName = null, Color? labelColor = null)
        {
            Button button = UIBuilder.Button(name, parent, label, fontSize, style, size,
                out labelText, iconName, labelColor);
            RectTransform rt = (RectTransform)button.transform;
            rt.anchorMin = new Vector2(anchorFour.x, anchorFour.y);
            rt.anchorMax = new Vector2(anchorFour.x, anchorFour.y);
            rt.pivot = new Vector2(anchorFour.z, anchorFour.w);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return button;
        }

        private static Button CreateIconButton(Transform parent, string name, string iconName,
            ButtonStyle style, float size, Vector4 anchorFour, Vector2 position,
            out Image iconImage, Color? iconColor = null)
        {
            Button button = UIBuilder.IconButton(name, parent, iconName, style, size, out iconImage, iconColor);
            RectTransform rt = (RectTransform)button.transform;
            rt.anchorMin = new Vector2(anchorFour.x, anchorFour.y);
            rt.anchorMax = new Vector2(anchorFour.x, anchorFour.y);
            rt.pivot = new Vector2(anchorFour.z, anchorFour.w);
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(size, size);
            return button;
        }

        private static ToastUI CreateToast(Transform parent, Vector4 anchorFour, Vector2 position, Vector2 size)
        {
            RectTransform rt = AnchoredNode(parent, "Toast", anchorFour, position, size);
            CanvasGroup group = rt.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            Image bg = UIBuilder.Image("Bg", rt, "chip", GameSettings.SurfaceElevated);
            UIBuilder.Stretch(bg.rectTransform);
            bg.raycastTarget = false;

            Text label = CreateText(rt, "ToastLabel", "", 30, GameSettings.PrimaryTextColor);
            UIBuilder.Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(28f, 0f);
            label.rectTransform.offsetMax = new Vector2(-28f, 0f);

            ToastUI toast = rt.gameObject.AddComponent<ToastUI>();
            Bind(toast, "_label", label);
            return toast;
        }

        private static RectTransform CreateCoinPill(Transform parent, string name, Vector4 anchorFour,
            Vector2 position, Vector2 size, out Text coinsLabel)
        {
            Image pill = CreateImage(parent, name, "chip", GameSettings.SurfaceElevated,
                anchorFour, position, size);
            pill.raycastTarget = false;

            CreateIcon(pill.transform, "CoinIcon", "coin", Color.white,
                new Vector4(0f, 0.5f, 0.5f, 0.5f), new Vector2(44f, 0f), new Vector2(size.y * 0.62f, size.y * 0.62f));

            Text label = CreateText(pill.transform, "CoinsLabel", "0", 34,
                GameSettings.PrimaryTextColor, TextAnchor.MiddleLeft);
            UIBuilder.Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(78f, 0f);
            label.rectTransform.offsetMax = new Vector2(-20f, 0f);
            coinsLabel = label;

            return (RectTransform)pill.transform;
        }

        private static RectTransform CreateProgressBar(Transform parent, string name, string fillName,
            Vector4 anchorFour, Vector2 position, Vector2 size, out Image fill)
        {
            Image track = CreateImage(parent, name, "chip", GameSettings.SurfaceElevated,
                anchorFour, position, size);
            track.raycastTarget = false;

            fill = CreateImage(track.transform, fillName, "chip", GameSettings.AccentColor,
                new Vector4(0.5f, 0.5f, 0.5f, 0.5f), Vector2.zero, new Vector2(size.x - 8f, size.y - 8f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 0f;
            fill.raycastTarget = false;

            return (RectTransform)track.transform;
        }

        private static Image[] CreateStarRow(Transform parent, Vector2 topPosition, float starSize, float spacing)
        {
            Image[] stars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * spacing;
                stars[i] = CreateIcon(parent, "Star_" + i, "star", new Color(1f, 1f, 1f, 0.25f),
                    new Vector4(0.5f, 1f, 0.5f, 0.5f), topPosition + new Vector2(x, 0f),
                    new Vector2(starSize, starSize));
            }
            return stars;
        }

        // ==================================================================
        //  SERIALIZED BINDING
        // ==================================================================
        private static void Bind(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            if (target == null) return;

            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[Wizard] {target.GetType().Name} is missing serialized field '{field}'.");
                return;
            }

            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindArray(UnityEngine.Object target, string field, UnityEngine.Object[] values)
        {
            if (target == null) return;

            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[Wizard] {target.GetType().Name} is missing serialized field '{field}'.");
                return;
            }

            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ==================================================================
        //  TUBE PREFAB
        // ==================================================================
        private static GameObject BuildTubePrefab()
        {
            GameObject root = new GameObject("TubePrefab", typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rootRt = (RectTransform)root.transform;
            rootRt.anchorMin = new Vector2(0.5f, 0.5f);
            rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.pivot = new Vector2(0.5f, 0.5f);
            rootRt.sizeDelta = new Vector2(152f, 440f);

            Image hit = root.GetComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            hit.raycastTarget = true;

            Button button = root.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;

            ButtonFX fx = root.AddComponent<ButtonFX>();
            fx.playClickSound = false;
            fx.haptic = false;

            RectTransform visual = FullNode(root.transform, "VisualRoot");
            CanvasGroup group = visual.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 1f;

            Image glow = UIBuilder.Image("GlowRing", visual, "glow", GameSettings.AccentColor.WithAlpha(0.55f),
                Image.Type.Simple, false);
            UIBuilder.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(290f, 620f));
            glow.gameObject.SetActive(false);

            RectTransform liquidRoot = FullNode(visual, "LiquidRoot");
            liquidRoot.anchorMin = new Vector2(0.11f, 0.05f);
            liquidRoot.anchorMax = new Vector2(0.89f, 0.90f);
            liquidRoot.offsetMin = Vector2.zero;
            liquidRoot.offsetMax = Vector2.zero;

            LiquidController liquid = liquidRoot.gameObject.AddComponent<LiquidController>();
            Image[] segments = new Image[4];
            for (int i = 0; i < segments.Length; i++)
            {
                Image segment = UIBuilder.Image("Segment_" + i, liquidRoot, "liquid_seg", Color.white,
                    Image.Type.Simple, false);
                RectTransform rt = segment.rectTransform;
                rt.anchorMin = new Vector2(0f, i / 4f);
                rt.anchorMax = new Vector2(1f, (i + 1) / 4f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                segments[i] = segment;
            }
            liquid.SetSegmentImages(segments, liquidRoot);

            Image glass = UIBuilder.Image("Glass", visual, "tube_glass", Color.white, Image.Type.Simple, false);
            UIBuilder.Stretch(glass.rectTransform);

            Image shine = UIBuilder.Image("Shine", visual, "tube_shine", Color.white, Image.Type.Simple, false);
            UIBuilder.Stretch(shine.rectTransform);

            Image outline = UIBuilder.Image("Outline", visual, "tube_rim", GameSettings.TubeOutlineColor,
                Image.Type.Simple, false);
            UIBuilder.Stretch(outline.rectTransform);

            RectTransform mouth = FullNode(visual, "Mouth");
            UIBuilder.Place(mouth, new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(10f, 10f));

            GameObject badge = new GameObject("CompletedBadge", typeof(RectTransform));
            badge.transform.SetParent(visual, false);
            RectTransform badgeRt = (RectTransform)badge.transform;
            UIBuilder.Place(badgeRt, new Vector2(0.5f, 1f), new Vector2(0f, 42f), new Vector2(96f, 96f));

            Image badgeGlow = UIBuilder.AddGlow(badgeRt, "BadgeGlow", GameSettings.GoldGlowColor,
                new Vector2(150f, 150f), Vector2.zero);
            GlowPulse pulse = badgeGlow.gameObject.AddComponent<GlowPulse>();
            pulse.minAlpha = 0.25f;
            pulse.maxAlpha = 0.55f;

            Image badgeStar = UIBuilder.Icon("BadgeStar", badgeRt, "star", GameSettings.GoldColor);
            UIBuilder.Place(badgeStar.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(68f, 68f));
            badge.SetActive(false);

            TubeController tube = root.AddComponent<TubeController>();
            tube.ConfigureReferences(visual, liquidRoot, mouth, outline, glow, group, badge, liquid);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, TubePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);

            Debug.Log("[Wizard] Saved " + TubePrefabPath);
            return prefab;
        }

        // ==================================================================
        //  DECORATIVE HERO TUBE (home + splash)
        // ==================================================================
        private static void CreateHeroTube(Transform parent, string name, Vector4 anchorFour,
            Vector2 position, float width, float height, int[] colors, float phase, float scale)
        {
            RectTransform root = AnchoredNode(parent, name, anchorFour, position, new Vector2(width, height));
            root.localScale = Vector3.one * scale;

            Image glass = UIBuilder.Image("Glass", root, "tube_glass", Color.white, Image.Type.Simple, false);
            UIBuilder.Stretch(glass.rectTransform);

            RectTransform liquidRoot = FullNode(root, "Liquid");
            liquidRoot.anchorMin = new Vector2(0.11f, 0.05f);
            liquidRoot.anchorMax = new Vector2(0.89f, 0.90f);
            liquidRoot.offsetMin = Vector2.zero;
            liquidRoot.offsetMax = Vector2.zero;

            for (int i = 0; i < 4; i++)
            {
                bool filled = colors != null && i < colors.Length;
                if (!filled) continue;

                Image segment = UIBuilder.Image("Segment_" + i, liquidRoot, "liquid_seg",
                    GameSettings.GetLiquidColor(colors[i]), Image.Type.Simple, false);
                RectTransform rt = segment.rectTransform;
                rt.anchorMin = new Vector2(0f, i / 4f);
                rt.anchorMax = new Vector2(1f, (i + 1) / 4f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            Image shine = UIBuilder.Image("Shine", root, "tube_shine", Color.white, Image.Type.Simple, false);
            UIBuilder.Stretch(shine.rectTransform);

            Image rim = UIBuilder.Image("Rim", root, "tube_rim", GameSettings.TubeOutlineColor,
                Image.Type.Simple, false);
            UIBuilder.Stretch(rim.rectTransform);

            FloatLoop loop = root.gameObject.AddComponent<FloatLoop>();
            loop.amplitudeY = 5f;
            loop.amplitudeX = 0f;
            loop.rotateAmplitude = 0f;
            loop.speed = 0.55f;
            loop.phase = phase;
        }

        // ==================================================================
        //  SETTINGS PANEL
        // ==================================================================
        private static void CreateSettingRow(Transform parent, string rowName, string knobName, string trackName,
            string iconName, string label, float topY,
            out Button toggle, out Image knob, out Image track)
        {
            RectTransform row = TopCenter(parent, rowName, new Vector2(0f, topY), new Vector2(780f, 112f));

            Image hit = row.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0.001f);
            hit.raycastTarget = true;

            toggle = row.gameObject.AddComponent<Button>();
            toggle.transition = Selectable.Transition.None;
            toggle.targetGraphic = hit;
            row.gameObject.AddComponent<ButtonFX>();

            CreateIcon(row, "Icon", iconName, GameSettings.SecondaryTextColor,
                new Vector4(0f, 0.5f, 0.5f, 0.5f), new Vector2(36f, 0f), new Vector2(44f, 44f));

            Text text = CreateText(row, "Label", label, 34, GameSettings.PrimaryTextColor, TextAnchor.MiddleLeft);
            UIBuilder.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(82f, 0f);
            text.rectTransform.offsetMax = new Vector2(-190f, 0f);

            track = CreateImage(row, trackName, "chip", GameSettings.ControlTrack,
                new Vector4(1f, 0.5f, 0.5f, 0.5f), new Vector2(-40f, 0f), new Vector2(96f, 48f));
            track.raycastTarget = false;

            knob = CreateImage(track.transform, knobName, "circle", GameSettings.ControlKnobOff,
                new Vector4(0.5f, 0.5f, 0.5f, 0.5f), new Vector2(-22f, 0f), new Vector2(38f, 38f));
            knob.raycastTarget = false;
        }

        private static SettingsUI CreateSettingsPanel(Transform overlay)
        {
            RectTransform panel = FullNode(overlay, "SettingsPanel");
            CanvasGroup group = panel.gameObject.AddComponent<CanvasGroup>();
            SettingsUI settings = panel.gameObject.AddComponent<SettingsUI>();
            Bind(settings, "_group", group);

            CreateScrim(panel, "Scrim");

            Image card = CreateCard(panel, "SettingsCard", new Vector2(0f, 20f), new Vector2(860f, 1000f), true);
            Bind(settings, "_card", card.rectTransform);

            PlaceText(card.transform, "SettingsTitle", "SETTINGS", 46, GameSettings.PrimaryTextColor,
                new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -54f), new Vector2(600f, 70f));

            Button close = CreateIconButton(card.transform, "SettingsCloseButton", "close", ButtonStyle.Glass,
                84f, new Vector4(1f, 1f, 1f, 1f), new Vector2(-30f, -30f), out Image closeIcon,
                GameSettings.SecondaryTextColor);
            Bind(settings, "_closeButton", close);

            CreateSettingRow(card.transform, "MusicToggle", "MusicKnob", "MusicTrack", "music", "MUSIC",
                -200f, out Button musicToggle, out Image musicKnob, out Image musicTrack);
            CreateSettingRow(card.transform, "SoundToggle", "SoundKnob", "SoundTrack", "sound", "SOUND",
                -330f, out Button soundToggle, out Image soundKnob, out Image soundTrack);
            CreateSettingRow(card.transform, "VibrationToggle", "VibrationKnob", "VibrationTrack", "vibrate",
                "VIBRATION", -460f, out Button vibrationToggle, out Image vibrationKnob, out Image vibrationTrack);

            Bind(settings, "_musicToggle", musicToggle);
            Bind(settings, "_musicKnob", musicKnob);
            Bind(settings, "_musicTrack", musicTrack);
            Bind(settings, "_soundToggle", soundToggle);
            Bind(settings, "_soundKnob", soundKnob);
            Bind(settings, "_soundTrack", soundTrack);
            Bind(settings, "_vibrationToggle", vibrationToggle);
            Bind(settings, "_vibrationKnob", vibrationKnob);
            Bind(settings, "_vibrationTrack", vibrationTrack);

            Button privacy = CreateButton(card.transform, "PrivacyPolicyButton", "PRIVACY POLICY", 32,
                ButtonStyle.Glass, new Vector4(0.5f, 0f, 0.5f, 0f), new Vector2(0f, 250f),
                new Vector2(720f, 104f), out Text privacyLabel);
            Bind(settings, "_privacyPolicyButton", privacy);

            Button adPrivacy = CreateButton(card.transform, "AdPrivacyButton", "AD PRIVACY OPTIONS", 30,
                ButtonStyle.Ghost, new Vector4(0.5f, 0f, 0.5f, 0f), new Vector2(0f, 130f),
                new Vector2(720f, 100f), out Text adPrivacyLabel);
            Bind(settings, "_adPrivacyButton", adPrivacy);

            Text version = PlaceText(card.transform, "VersionLabel", "VERSION " + GameSettings.VersionLabel, 24,
                GameSettings.MutedTextColor, new Vector4(0.5f, 0f, 0.5f, 0f), new Vector2(0f, 42f),
                new Vector2(420f, 40f));
            Bind(settings, "_versionLabel", version);

            CreatePrivacyPanel(panel, settings);

            // Saved hidden so the Edit Mode Game view never shows settings or privacy
            // cards stacked over the Home screen. SettingsUI.Show activates this root.
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            panel.gameObject.SetActive(false);
            return settings;
        }

        private static void CreatePrivacyPanel(Transform settingsRoot, SettingsUI settings)
        {
            RectTransform panel = FullNode(settingsRoot, "PrivacyPanel");
            CreateScrim(panel, "Scrim");

            Image card = CreateCard(panel, "PrivacyCard", Vector2.zero, new Vector2(880f, 1280f), true);

            PlaceText(card.transform, "PrivacyTitle", "PRIVACY POLICY", 40, GameSettings.PrimaryTextColor,
                new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -54f), new Vector2(600f, 60f));

            Button close = CreateIconButton(card.transform, "PrivacyCloseButton", "close", ButtonStyle.Glass,
                80f, new Vector4(1f, 1f, 1f, 1f), new Vector2(-28f, -26f), out Image closeIcon,
                GameSettings.SecondaryTextColor);
            Bind(settings, "_privacyCloseButton", close);

            CreateTextScroll(card.transform, "PrivacyScroll", "PrivacyText", 26,
                new Vector2(42f, 178f), new Vector2(-42f, -140f), out Text privacyText);
            Bind(settings, "_privacyText", privacyText);

            Button online = CreateButton(card.transform, "PrivacyOnlineButton", "OPEN ONLINE POLICY", 28,
                ButtonStyle.Glass, new Vector4(0.5f, 0f, 0.5f, 0f), new Vector2(0f, 60f),
                new Vector2(560f, 88f), out Text onlineLabel);
            Bind(settings, "_privacyOnlineButton", online);

            Bind(settings, "_privacyPanel", panel.gameObject);
            panel.gameObject.SetActive(false);
        }

        private static ScrollRect CreateTextScroll(Transform parent, string name, string textName, int fontSize,
            Vector2 offsetMin, Vector2 offsetMax, out Text text)
        {
            RectTransform root = FullNode(parent, name);
            root.offsetMin = offsetMin;
            root.offsetMax = offsetMax;

            ScrollRect scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.08f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 40f;

            RectTransform viewport = FullNode(root, "Viewport");
            Image viewportHit = viewport.gameObject.AddComponent<Image>();
            viewportHit.color = new Color(1f, 1f, 1f, 0.001f);
            viewportHit.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = FullNode(viewport, textName);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 600f);

            text = content.gameObject.AddComponent<Text>();
            text.font = UIBuilder.Font;
            text.text = "";
            text.fontSize = fontSize;
            text.color = GameSettings.SecondaryTextColor;
            text.fontStyle = FontStyle.Normal;
            text.alignment = TextAnchor.UpperLeft;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.lineSpacing = 1.15f;

            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            return scroll;
        }

        // ==================================================================
        //  SPLASH SCENE
        // ==================================================================
        private static void BuildSplashScene()
        {
            Scene scene = CreateEmptyScene();
            Canvas canvas = CreateCanvas();
            CreateBackground(canvas.transform);

            RectTransform content = CreateContentRoot(canvas.transform);
            RectTransform root = FullNode(content, "SplashRoot");
            root.gameObject.AddComponent<SplashUI>();

            // Quiet wordmark screen: name, accent rule and one muted tagline.
            // No floating hero art, outline text or glow blob.
            Text title = PlaceText(root, "SplashTitle", "COLOR SORT", 96, GameSettings.PrimaryTextColor,
                new Vector4(0.5f, 0.5f, 0.5f, 0.5f), new Vector2(0f, 86f), new Vector2(900f, 128f));
            UIBuilder.AddShadow(title, 0.3f, -6f);

            Text master = PlaceText(root, "SplashMaster", "MASTER", 36, GameSettings.GoldColor,
                new Vector4(0.5f, 0.5f, 0.5f, 0.5f), new Vector2(0f, -16f), new Vector2(600f, 48f));
            UIBuilder.AddShadow(master, 0.28f, -4f);

            Image accent = CreateImage(root, "SplashAccent", "chip", GameSettings.AccentColor,
                new Vector4(0.5f, 0.5f, 0.5f, 0.5f), new Vector2(0f, -72f), new Vector2(120f, 8f));
            accent.raycastTarget = false;

            Text tagline = PlaceText(root, "SplashTagline", "A CALM COLOR PUZZLE", 24,
                GameSettings.SecondaryTextColor, new Vector4(0.5f, 0.5f, 0.5f, 0.5f),
                new Vector2(0f, -124f), new Vector2(820f, 42f));
            tagline.fontStyle = FontStyle.Normal;

            PlaceText(root, "SplashLoading", "LOADING", 24, GameSettings.MutedTextColor,
                new Vector4(0.5f, 0f, 0.5f, 0f), new Vector2(0f, 160f), new Vector2(400f, 38f));

            SaveScene(scene, "SplashScene");
        }

        // ==================================================================
        //  HOME SCENE
        // ==================================================================
        private static void BuildHomeScene()
        {
            Scene scene = CreateEmptyScene();
            Canvas canvas = CreateCanvas();
            CreateBackground(canvas.transform);

            RectTransform content = CreateContentRoot(canvas.transform);
            RectTransform overlay = CreateOverlay(canvas.transform);

            RectTransform root = FullNode(content, "HomeRoot");
            HomeUI ui = root.gameObject.AddComponent<HomeUI>();

            // ---------------- top bar ----------------
            RectTransform coinPill = CreateCoinPill(root, "CoinPill",
                new Vector4(0f, 1f, 0f, 1f), new Vector2(36f, -36f), new Vector2(230f, 74f),
                out Text coinsLabel);

            Button settingsButton = CreateIconButton(root, "SettingsButton", "gear", ButtonStyle.Glass, 84f,
                new Vector4(1f, 1f, 1f, 1f), new Vector2(-36f, -36f), out Image settingsIcon,
                GameSettings.SecondaryTextColor);

            // ---------------- wordmark ----------------
            Text title = PlaceText(root, "TitleLabel", "COLOR SORT", 94, GameSettings.PrimaryTextColor,
                new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -142f), new Vector2(900f, 116f));
            UIBuilder.AddShadow(title, 0.32f, -6f);

            Text master = PlaceText(root, "MasterLabel", "MASTER", 32, GameSettings.GoldColor,
                new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -264f), new Vector2(500f, 44f));

            Text subtitle = PlaceText(root, "SubtitleLabel", "START YOUR FIRST PUZZLE", 23,
                GameSettings.SecondaryTextColor, new Vector4(0.5f, 1f, 0.5f, 1f),
                new Vector2(0f, -314f), new Vector2(860f, 36f));
            subtitle.fontStyle = FontStyle.Normal;

            // A small, still tube trio is the only decorative element on the screen.
            CreateHeroTube(root, "HeroTube_Left", new Vector4(0.5f, 1f, 0.5f, 0.5f),
                new Vector2(-118f, -512f), 92f, 250f, new[] { 4, 4, 5, 5 }, 0.15f, 0.95f);
            CreateHeroTube(root, "HeroTube_Center", new Vector4(0.5f, 1f, 0.5f, 0.5f),
                new Vector2(0f, -496f), 104f, 276f, new[] { 2, 2, 0, 0 }, 0.55f, 1f);
            CreateHeroTube(root, "HeroTube_Right", new Vector4(0.5f, 1f, 0.5f, 0.5f),
                new Vector2(116f, -516f), 90f, 244f, new[] { 1, 1, 6, 6 }, 0.85f, 0.94f);

            // ---------------- progression (plain, no card or pill chrome) ----------------
            Text level = PlaceText(root, "LevelLabel", "LEVEL 1", 30, GameSettings.PrimaryTextColor,
                new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -676f), new Vector2(480f, 42f));

            CreateProgressBar(root, "ProgressTrack", "ProgressFill",
                new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -738f), new Vector2(760f, 14f),
                out Image progressFill);

            Text progressLabel = PlaceText(root, "ProgressLabel", "0 / 250 LEVELS", 22,
                GameSettings.SecondaryTextColor, new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(-190f, -762f),
                new Vector2(380f, 32f), TextAnchor.MiddleLeft);
            progressLabel.fontStyle = FontStyle.Normal;

            Text starsLabel = PlaceText(root, "StarsLabel", "STARS 0", 22, GameSettings.GoldColor,
                new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(190f, -762f),
                new Vector2(380f, 32f), TextAnchor.MiddleRight);
            starsLabel.fontStyle = FontStyle.Normal;

            // ---------------- actions ----------------
            Button freeCoins = CreateButton(root, "FreeCoinsButton", "FREE COINS  +100", 28, ButtonStyle.Ghost,
                new Vector4(0.5f, 0f, 0.5f, 0.5f), new Vector2(0f, 570f), new Vector2(560f, 86f),
                out Text freeCoinsLabel, null, GameSettings.GoldColor);
            freeCoinsLabel.gameObject.name = "FreeCoinsLabel";

            Button play = CreateButton(root, "PlayButton", "PLAY", 48, ButtonStyle.Primary,
                new Vector4(0.5f, 0f, 0.5f, 0.5f), new Vector2(0f, 418f), new Vector2(720f, 140f),
                out Text playLabel);
            playLabel.gameObject.name = "PlayLabel";

            Button levels = CreateButton(root, "LevelsButton", "LEVELS", 30, ButtonStyle.Glass,
                new Vector4(0.5f, 0f, 0.5f, 0.5f), new Vector2(-192f, 252f), new Vector2(352f, 112f),
                out Text levelsLabel, "grid");
            levelsLabel.gameObject.name = "LevelsLabel";

            Button daily = CreateButton(root, "DailyButton", "DAILY +50", 28, ButtonStyle.Glass,
                new Vector4(0.5f, 0f, 0.5f, 0.5f), new Vector2(192f, 252f), new Vector2(352f, 112f),
                out Text dailyLabel, "calendar");
            dailyLabel.gameObject.name = "DailyLabel";

            Image dailyBadge = CreateImage(daily.transform, "DailyBadge", "circle", GameSettings.GoldColor,
                new Vector4(1f, 1f, 0.5f, 0.5f), new Vector2(-14f, -12f), new Vector2(24f, 24f));

            // ---------------- overlays ----------------
            ToastUI toast = CreateToast(overlay, new Vector4(0.5f, 0f, 0.5f, 0f), new Vector2(0f, 220f), new Vector2(760f, 88f));
            SettingsUI settings = CreateSettingsPanel(overlay);

            // ---------------- bindings ----------------
            Bind(ui, "_coinsLabel", coinsLabel);
            Bind(ui, "_coinPill", coinPill);
            Bind(ui, "_settingsButton", settingsButton);
            Bind(ui, "_titleLabel", title);
            Bind(ui, "_subtitleLabel", subtitle);
            Bind(ui, "_levelLabel", level);
            Bind(ui, "_progressFill", progressFill);
            Bind(ui, "_progressLabel", progressLabel);
            Bind(ui, "_starsLabel", starsLabel);
            Bind(ui, "_playButton", play);
            Bind(ui, "_playLabel", playLabel);
            Bind(ui, "_levelsButton", levels);
            Bind(ui, "_dailyButton", daily);
            Bind(ui, "_dailyLabel", dailyLabel);
            Bind(ui, "_dailyBadge", dailyBadge.gameObject);
            Bind(ui, "_freeCoinsButton", freeCoins);
            Bind(ui, "_freeCoinsLabel", freeCoinsLabel);
            Bind(ui, "_toast", toast);
            Bind(ui, "_settings", settings);

            SaveScene(scene, "HomeScene");
        }

        // ==================================================================
        //  LEVEL SELECTION SCENE
        // ==================================================================
        private static void BuildLevelSelectionScene()
        {
            Scene scene = CreateEmptyScene();
            Canvas canvas = CreateCanvas();
            CreateBackground(canvas.transform);

            RectTransform content = CreateContentRoot(canvas.transform);
            RectTransform overlay = CreateOverlay(canvas.transform);

            RectTransform root = FullNode(content, "LevelSelectRoot");
            LevelSelectionUI ui = root.gameObject.AddComponent<LevelSelectionUI>();

            // ---------------- header ----------------
            Button back = CreateIconButton(root, "BackButton", "back", ButtonStyle.Glass, 84f,
                new Vector4(0f, 1f, 0f, 1f), new Vector2(36f, -36f), out Image backIcon,
                GameSettings.PrimaryTextColor);

            RectTransform coinPill = CreateCoinPill(root, "CoinPill",
                new Vector4(1f, 1f, 1f, 1f), new Vector2(-36f, -36f), new Vector2(230f, 74f),
                out Text coinsLabel);

            PlaceText(root, "LevelTitle", "LEVELS", 38, GameSettings.PrimaryTextColor,
                new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -38f), new Vector2(360f, 58f));

            // Plain progress strip: no card container, no separate star icon.
            CreateProgressBar(root, "ProgressTrack", "ProgressFill",
                new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -140f), new Vector2(760f, 14f),
                out Image progressFill);

            Text progressLabel = PlaceText(root, "ProgressLabel", "0 / 250 COMPLETE", 22,
                GameSettings.SecondaryTextColor, new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(-190f, -166f),
                new Vector2(380f, 30f), TextAnchor.MiddleLeft);
            progressLabel.fontStyle = FontStyle.Normal;

            Text starsLabel = PlaceText(root, "StarsLabel", "STARS 0", 22, GameSettings.GoldColor,
                new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(190f, -166f),
                new Vector2(380f, 30f), TextAnchor.MiddleRight);
            starsLabel.fontStyle = FontStyle.Normal;

            // ---------------- scrollable grid ----------------
            RectTransform scrollRoot = FullNode(root, "LevelScroll");
            scrollRoot.offsetMin = new Vector2(20f, 20f);
            scrollRoot.offsetMax = new Vector2(-20f, -208f);

            ScrollRect scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.08f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 42f;

            RectTransform viewport = FullNode(scrollRoot, "Viewport");
            Image viewportHit = viewport.gameObject.AddComponent<Image>();
            viewportHit.color = new Color(1f, 1f, 1f, 0.001f);
            viewportHit.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform grid = FullNode(viewport, "LevelGrid");
            grid.anchorMin = new Vector2(0f, 1f);
            grid.anchorMax = new Vector2(1f, 1f);
            grid.pivot = new Vector2(0.5f, 1f);
            grid.anchoredPosition = Vector2.zero;
            grid.sizeDelta = new Vector2(0f, 0f);

            GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(230f, 230f);
            layout.spacing = new Vector2(14f, 14f);
            layout.padding = new RectOffset(20, 20, 12, 28);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 4;
            layout.childAlignment = TextAnchor.UpperCenter;

            ContentSizeFitter fitter = grid.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = grid;

            ToastUI toast = CreateToast(overlay, new Vector4(0.5f, 0f, 0.5f, 0f), new Vector2(0f, 220f), new Vector2(760f, 88f));

            // ---------------- bindings ----------------
            Bind(ui, "_scrollRect", scroll);
            Bind(ui, "_grid", grid);
            Bind(ui, "_backButton", back);
            Bind(ui, "_coinsLabel", coinsLabel);
            Bind(ui, "_progressLabel", progressLabel);
            Bind(ui, "_starsLabel", starsLabel);
            Bind(ui, "_progressFill", progressFill);
            Bind(ui, "_toast", toast);

            SaveScene(scene, "LevelSelectionScene");
        }

        // ==================================================================
        //  GAMEPLAY SCENE
        // ==================================================================
        private static void BuildGameplayScene()
        {
            Scene scene = CreateEmptyScene();

            // The prefab is authored inside this throwaway scene so no other scene is
            // left dirty (which would make Unity pop a save dialog mid-rebuild).
            GameObject tubePrefab = BuildTubePrefab();

            Canvas canvas = CreateCanvas();
            CreateBackground(canvas.transform);

            RectTransform content = CreateContentRoot(canvas.transform);
            RectTransform overlay = CreateOverlay(canvas.transform);

            RectTransform root = FullNode(content, "GameplayRoot");
            LevelManager manager = root.gameObject.AddComponent<LevelManager>();
            GameplayUI ui = root.gameObject.AddComponent<GameplayUI>();

            // ---------------- top bar (flat, no pill containers) ----------------
            Button pauseButton = CreateIconButton(root, "PauseButton", "pause", ButtonStyle.Glass, 84f,
                new Vector4(0f, 1f, 0f, 1f), new Vector2(36f, -36f), out Image pauseIcon,
                GameSettings.PrimaryTextColor);

            Text levelLabel = PlaceText(root, "LevelLabel", "LEVEL 1", 32, GameSettings.PrimaryTextColor,
                new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -28f), new Vector2(360f, 42f));

            Text difficultyLabel = PlaceText(root, "DifficultyLabel", "EASY  ·  PAR 5  ·  0 MOVES", 21,
                GameSettings.SecondaryTextColor, new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -72f),
                new Vector2(400f, 30f));
            difficultyLabel.fontStyle = FontStyle.Normal;

            RectTransform coinPill = CreateCoinPill(root, "CoinPill",
                new Vector4(1f, 1f, 1f, 1f), new Vector2(-36f, -36f), new Vector2(230f, 74f),
                out Text coinsLabel);

            // ---------------- board ----------------
            RectTransform board = FullNode(root, "Board");
            board.offsetMin = new Vector2(24f, 222f);
            board.offsetMax = new Vector2(-24f, -130f);

            // ---------------- bottom bar ----------------
            // 280 wide with 28 unit gaps keeps all three buttons inside a 21:9 portrait canvas.
            Button undo = CreateButton(root, "UndoButton", "UNDO", 28, ButtonStyle.Glass,
                new Vector4(0.5f, 0f, 0.5f, 0.5f), new Vector2(-308f, 84f), new Vector2(280f, 108f),
                out Text undoLabel, "undo");

            Button hint = CreateButton(root, "HintButton", "HINT", 28, ButtonStyle.Primary,
                new Vector4(0.5f, 0f, 0.5f, 0.5f), new Vector2(0f, 84f), new Vector2(280f, 108f),
                out Text hintLabel, "hint");
            hintLabel.gameObject.name = "HintLabel";

            Button restart = CreateButton(root, "RestartButton", "RESTART", 28, ButtonStyle.Glass,
                new Vector4(0.5f, 0f, 0.5f, 0.5f), new Vector2(308f, 84f), new Vector2(280f, 108f),
                out Text restartLabel, "restart");

            // ---------------- confirm dialog (hidden until needed) ----------------
            RectTransform confirm = FullNode(overlay, "ConfirmDialog");
            CanvasGroup confirmGroup = confirm.gameObject.AddComponent<CanvasGroup>();
            CreateScrim(confirm, "Scrim");

            Image confirmCard = CreateCard(confirm, "ConfirmCard", new Vector2(0f, 20f),
                new Vector2(820f, 430f), true);

            Text confirmMessage = PlaceText(confirmCard.transform, "ConfirmMessage", "START A NEW GAME?", 30,
                GameSettings.PrimaryTextColor, new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -38f),
                new Vector2(720f, 210f));
            confirmMessage.fontStyle = FontStyle.Normal;

            Button confirmNo = CreateButton(confirmCard.transform, "ConfirmNo", "NO", 32, ButtonStyle.Glass,
                new Vector4(0.5f, 0f, 0.5f, 0.5f), new Vector2(-158f, 96f), new Vector2(280f, 96f),
                out Text confirmNoLabel);

            Button confirmYes = CreateButton(confirmCard.transform, "ConfirmYes", "YES", 32, ButtonStyle.Danger,
                new Vector4(0.5f, 0f, 0.5f, 0.5f), new Vector2(158f, 96f), new Vector2(280f, 96f),
                out Text confirmYesLabel);

            confirmGroup.alpha = 0f;
            confirmGroup.blocksRaycasts = false;
            confirmGroup.interactable = false;
            confirm.gameObject.SetActive(false);

            // ---------------- bindings ----------------
            Bind(manager, "_boardContainer", board);
            if (tubePrefab != null)
            {
                Bind(manager, "_tubePrefab", tubePrefab.GetComponent<TubeController>());
            }

            Bind(ui, "_levelManager", manager);
            Bind(ui, "_levelLabel", levelLabel);
            Bind(ui, "_difficultyLabel", difficultyLabel);
            Bind(ui, "_coinsLabel", coinsLabel);
            Bind(ui, "_hintLabel", hintLabel);
            Bind(ui, "_undoButton", undo);
            Bind(ui, "_hintButton", hint);
            Bind(ui, "_restartButton", restart);
            Bind(ui, "_pauseButton", pauseButton);
            Bind(ui, "_confirmGroup", confirmGroup);
            Bind(ui, "_confirmMessage", confirmMessage);
            Bind(ui, "_confirmYesButton", confirmYes);
            Bind(ui, "_confirmNoButton", confirmNo);

            // ---------------- pause overlay ----------------
            RectTransform pauseOverlay = FullNode(overlay, "PauseOverlay");
            PauseUI pauseUI = pauseOverlay.gameObject.AddComponent<PauseUI>();

            RectTransform pausePanel = FullNode(pauseOverlay, "PausePanel");
            CanvasGroup pauseGroup = pausePanel.gameObject.AddComponent<CanvasGroup>();
            CreateScrim(pausePanel, "Scrim");

            Image pauseCard = CreateCard(pausePanel, "PauseCard", new Vector2(0f, 10f),
                new Vector2(760f, 640f), true);

            PlaceText(pauseCard.transform, "PauseTitle", "PAUSED", 44, GameSettings.PrimaryTextColor,
                new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -52f), new Vector2(600f, 64f));

            Button resume = CreateButton(pauseCard.transform, "ResumeButton", "RESUME", 36, ButtonStyle.Primary,
                new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -178f), new Vector2(660f, 112f),
                out Text resumeLabel);

            Button pauseRestart = CreateButton(pauseCard.transform, "RestartButton", "RESTART", 32,
                ButtonStyle.Glass, new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -314f),
                new Vector2(660f, 104f), out Text pauseRestartLabel);

            Button pauseHome = CreateButton(pauseCard.transform, "HomeButton", "HOME", 32, ButtonStyle.Glass,
                new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -442f), new Vector2(660f, 104f),
                out Text pauseHomeLabel);

            Button privacy = CreateButton(pauseCard.transform, "PrivacyButton", "Privacy Options", 26,
                ButtonStyle.Ghost, new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -588f),
                new Vector2(480f, 76f), out Text privacyLabel);

            Bind(pauseUI, "_root", pausePanel.gameObject);
            Bind(pauseUI, "_group", pauseGroup);
            Bind(pauseUI, "_card", pauseCard.rectTransform);
            Bind(pauseUI, "_resumeButton", resume);
            Bind(pauseUI, "_restartButton", pauseRestart);
            Bind(pauseUI, "_homeButton", pauseHome);
            Bind(pauseUI, "_privacyButton", privacy);
            Bind(pauseUI, "_privacyLabel", privacyLabel);
            Bind(pauseUI, "_levelManager", manager);

            // Hidden by default so Edit Mode never shows an open pause menu.
            pauseGroup.alpha = 0f;
            pauseGroup.blocksRaycasts = false;
            pauseGroup.interactable = false;
            pausePanel.gameObject.SetActive(false);

            // ---------------- victory overlay ----------------
            RectTransform victoryOverlay = FullNode(overlay, "VictoryOverlay");
            VictoryUI victoryUI = victoryOverlay.gameObject.AddComponent<VictoryUI>();

            RectTransform victoryPanel = FullNode(victoryOverlay, "VictoryPanel");
            CanvasGroup victoryGroup = victoryPanel.gameObject.AddComponent<CanvasGroup>();
            CreateScrim(victoryPanel, "Scrim");

            Image victoryCard = CreateCard(victoryPanel, "VictoryCard", new Vector2(0f, 10f),
                new Vector2(860f, 880f), true);

            PlaceText(victoryCard.transform, "VictoryTitle", "LEVEL COMPLETE", 26,
                GameSettings.SecondaryTextColor, new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -38f),
                new Vector2(760f, 36f));

            Text victoryLevel = PlaceText(victoryCard.transform, "VictoryLevelLabel", "LEVEL 1", 56,
                GameSettings.GoldColor, new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -82f),
                new Vector2(760f, 80f));

            Image[] victoryStars = CreateStarRow(victoryCard.transform, new Vector2(0f, -238f), 96f, 120f);

            Text victoryMoves = PlaceText(victoryCard.transform, "VictoryMovesLabel", "0 MOVES  ·  PAR 0", 24,
                GameSettings.SecondaryTextColor, new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -302f),
                new Vector2(620f, 34f));
            victoryMoves.fontStyle = FontStyle.Normal;

            Image victoryCoin = CreateIcon(victoryCard.transform, "VictoryCoinIcon", "coin", Color.white,
                new Vector4(0.5f, 1f, 0.5f, 0.5f), new Vector2(-50f, -384f), new Vector2(48f, 48f));

            // Centred glyphs keep the reward value clear of the coin for every
            // payout width ("+0" through "+1000") with a real 6-unit box gap.
            Text victoryCoins = PlaceText(victoryCard.transform, "VictoryCoinsLabel", "+0", 40,
                GameSettings.GoldColor, new Vector4(0.5f, 1f, 0.5f, 0.5f), new Vector2(50f, -384f),
                new Vector2(140f, 56f), TextAnchor.MiddleCenter);

            Button doubleButton = CreateButton(victoryCard.transform, "DoubleRewardButton", "DOUBLE +25", 28,
                ButtonStyle.Gold, new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -436f),
                new Vector2(620f, 96f), out Text doubleLabel);

            Button next = CreateButton(victoryCard.transform, "NextButton", "NEXT LEVEL", 38,
                ButtonStyle.Primary, new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(0f, -552f),
                new Vector2(680f, 116f), out Text nextLabel);

            Button replay = CreateButton(victoryCard.transform, "ReplayButton", "REPLAY", 28,
                ButtonStyle.Glass, new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(-168f, -688f),
                new Vector2(318f, 96f), out Text replayLabel, "restart");

            Button victoryHome = CreateButton(victoryCard.transform, "VictoryHomeButton", "HOME", 28,
                ButtonStyle.Glass, new Vector4(0.5f, 1f, 0.5f, 1f), new Vector2(168f, -688f),
                new Vector2(318f, 96f), out Text victoryHomeLabel, "grid");

            Bind(victoryUI, "_root", victoryPanel.gameObject);
            Bind(victoryUI, "_group", victoryGroup);
            Bind(victoryUI, "_card", victoryCard.rectTransform);
            Bind(victoryUI, "_levelLabel", victoryLevel);
            Bind(victoryUI, "_movesLabel", victoryMoves);
            Bind(victoryUI, "_coinsLabel", victoryCoins);
            BindArray(victoryUI, "_stars", victoryStars);
            Bind(victoryUI, "_nextButton", next);
            Bind(victoryUI, "_replayButton", replay);
            Bind(victoryUI, "_homeButton", victoryHome);
            Bind(victoryUI, "_doubleButton", doubleButton);
            Bind(victoryUI, "_doubleLabel", doubleLabel);
            Bind(victoryUI, "_coinIcon", victoryCoin.rectTransform);
            Bind(victoryUI, "_levelManager", manager);

            // Hidden by default so Edit Mode never shows overlapping victory + pause cards.
            victoryGroup.alpha = 0f;
            victoryGroup.blocksRaycasts = false;
            victoryGroup.interactable = false;
            victoryPanel.gameObject.SetActive(false);

            Bind(ui, "_pauseUI", pauseUI);
            Bind(ui, "_victoryUI", victoryUI);

            // Toast lives on the top overlay layer, after all modal panels, so
            // status messages stay readable above pause, confirm and victory.
            ToastUI toast = CreateToast(overlay, new Vector4(0.5f, 0f, 0.5f, 0f),
                new Vector2(0f, 220f), new Vector2(760f, 88f));
            Bind(ui, "_toastGroup", toast.GetComponent<CanvasGroup>());
            Bind(ui, "_toastLabel", UIBuilder.FindDeep<Text>(toast.transform, "ToastLabel"));

            SaveScene(scene, "GameplayScene");
        }

        // ==================================================================
        //  PROJECT SETTINGS
        // ==================================================================
        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenesFolder + "/SplashScene.unity", true),
                new EditorBuildSettingsScene(ScenesFolder + "/HomeScene.unity", true),
                new EditorBuildSettingsScene(ScenesFolder + "/LevelSelectionScene.unity", true),
                new EditorBuildSettingsScene(ScenesFolder + "/GameplayScene.unity", true)
            };

            Debug.Log("[Wizard] Build settings: Splash, Home, Level Selection, Gameplay.");
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "Color Sort Studio";
            PlayerSettings.productName = "Color Sort Master";
            PlayerSettings.bundleVersion = "1.0.0";

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.colorsortmaster.game");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.colorsortmaster.game");

            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);

            Debug.Log("[Wizard] Player settings: portrait, ARM64 + IL2CPP, com.colorsortmaster.game.");
        }

        // ==================================================================
        //  IN-GAME PRIVACY POLICY (also written to Resources/PrivacyPolicy.txt)
        // ==================================================================
        private const string PrivacyPolicyText = @"COLOR SORT MASTER - PRIVACY POLICY
Last updated: December 2026

1. WHO WE ARE
Color Sort Master is a free puzzle game published by Color Sort Studio. This policy explains what information the game processes and the choices you have. Contact: support@colorsortmaster.com

2. INFORMATION STORED ON YOUR DEVICE
The game saves your progress, stars, coins, sound settings and daily-reward status locally on your device. This data never leaves your device unless you back it up with your platform account. Uninstalling the game deletes it.

3. ADVERTISING
The game shows advertisements supplied by Google AdMob and its advertising partners. To deliver and measure ads, the AdMob SDK may collect a device advertising identifier, approximate region, device type and app-interaction events. We do not receive your name, email address or precise location. Google's handling of this data is described at https://policies.google.com/technologies/ads

Where required by law, we ask for your consent before personalised advertising is used. You can change or withdraw that consent at any time from the in-game Settings menu using the Privacy Options button.

4. CONSENT AND LEGAL BASES
For users in the European Economic Area, the United Kingdom and Switzerland we rely on your consent for personalised advertising and on legitimate interests for essential fraud prevention and aggregate reporting. For users in the United States we honour applicable state privacy laws, including opt-out signals for the sale or sharing of personal information.

5. CHILDREN
The game is not directed to children under 13. We do not knowingly collect personal information from children. If you believe a child has provided information, contact us and we will remove it.

6. DATA RETENTION AND SECURITY
Advertising data is retained by Google according to its own policies. Local game data remains on your device until you delete it. Data transmitted by the ad SDK is protected in transit with industry-standard encryption.

7. YOUR RIGHTS
Depending on where you live, you may have the right to access, correct, delete or restrict the processing of personal data, and to object to personalised advertising. Use the Privacy Options button in Settings, or contact us at the address above, to exercise these rights.

8. THIRD PARTIES
The current advertising provider is Google AdMob. If we add other providers, this policy will be updated before they are enabled. Links to third-party policies are provided inside the game where applicable.

9. CHANGES TO THIS POLICY
We may update this policy to reflect new features or legal requirements. The latest version is always available from the Settings menu and at the online policy URL shown there.

10. CONTACT
Questions about privacy can be sent to support@colorsortmaster.com. We aim to respond within 30 days.";
    }
}
