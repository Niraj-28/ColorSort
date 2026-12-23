using System;
using System.IO;
using ColorSortMaster.UI;
using UnityEditor;
using UnityEngine;

namespace ColorSortMaster.EditorTools
{
    /// <summary>
    /// Generates every sprite the game uses (gradients, glass panels, buttons, tubes,
    /// icons) as anti-aliased PNGs inside Assets/Resources/Art, then configures the
    /// importers with the right 9-slice borders. No external art packages required.
    /// </summary>
    public static class ProceduralArt
    {
        public const string Folder = "Assets/Resources/Art";

        private const float D2R = Mathf.Deg2Rad;
        private const float R2D = Mathf.Rad2Deg;

        // ------------------------------------------------------------------
        //  ENTRY POINT
        // ------------------------------------------------------------------
        public static void GenerateAll()
        {
            EnsureFolder();
            BuildBackdrops();
            BuildSurfaces();
            BuildButtons();
            BuildTubes();
            BuildPickups();
            BuildIcons();

            AssetDatabase.Refresh();
            UIBuilder.ClearSpriteCache();
            Debug.Log("[ProceduralArt] Generated art in " + Folder);
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "Art");
            }
        }

        // ==================================================================
        //  BACKDROPS
        // ==================================================================
        private static void BuildBackdrops()
        {
            const int w = 512;
            const int h = 1024;

            Save("bg_gradient", w, h, Vector4.zero, (x, y) =>
            {
                float t = y / (h - 1f);
                Color bottom = Hex("#241653");
                Color middle = Hex("#131235");
                Color top = Hex("#080B22");

                Color col = t < 0.58f
                    ? Color.Lerp(bottom, middle, t / 0.58f)
                    : Color.Lerp(middle, top, (t - 0.58f) / 0.42f);

                col = Over(Radial(x, y, 384f, 748f, 430f, Hex("#8B5CF6"), 0.30f), col);
                col = Over(Radial(x, y, 96f, 300f, 380f, Hex("#22D3EE"), 0.14f), col);
                col = Over(Radial(x, y, 456f, 190f, 330f, Hex("#FF6FB5"), 0.10f), col);
                col.a = 1f;
                return col;
            }, 1);

            Save("bg_vignette", 512, 512, Vector4.zero, (x, y) =>
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(256f, 256f)) / 340f;
                float a = Mathf.SmoothStep(0.25f, 1f, d) * 0.62f;
                return new Color(0.015f, 0.018f, 0.05f, a);
            }, 2);

            Save("glow", 256, 256, Vector4.zero, (x, y) =>
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(128f, 128f)) / 128f;
                float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.4f);
                return new Color(1f, 1f, 1f, a);
            }, 2);

            Save("bubble", 128, 128, Vector4.zero, (x, y) =>
            {
                Vector2 p = new Vector2(x, y) - new Vector2(64f, 64f);
                float d = p.magnitude / 60f;
                if (d > 1f) return new Color(0f, 0f, 0f, 0f);

                float ring = Mathf.Exp(-Mathf.Pow((d - 0.86f) / 0.08f, 2f)) * 0.55f;
                float fill = Mathf.Clamp01(1f - d) * 0.10f;
                float shine = Mathf.Exp(-Mathf.Pow((p - new Vector2(-20f, 22f)).magnitude / 12f, 2f)) * 0.60f;
                return new Color(1f, 1f, 1f, Mathf.Clamp01(fill + ring + shine));
            }, 2);
        }

        // ==================================================================
        //  SURFACES
        // ==================================================================
        private static void BuildSurfaces()
        {
            Save("circle", 64, 64, Vector4.zero, (x, y) =>
                InCircle(x, y, 32f, 32f, 31f) ? Color.white : Clear, 4);

            Save("rounded", 96, 96, new Vector4(46, 46, 46, 46), (x, y) =>
                InBox(x, y, 48f, 48f, 48f, 48f, 46f) ? Color.white : Clear, 4);

            Save("chip", 96, 64, new Vector4(30, 30, 30, 30), (x, y) =>
                InBox(x, y, 48f, 32f, 48f, 32f, 30f) ? Color.white : Clear, 4);

            Save("level_card", 220, 220, new Vector4(44, 44, 44, 44), (x, y) =>
            {
                float sd = SdBox(x, y, 110f, 110f, 110f, 110f, 44f);
                return sd <= 0f ? Color.white : Clear;
            }, 2);

            Save("shine_top", 256, 128, new Vector4(30, 30, 30, 30), (x, y) =>
            {
                if (!InBox(x, y, 128f, 64f, 128f, 64f, 40f)) return Clear;
                float t = Mathf.Clamp01(y / 128f);
                return new Color(1f, 1f, 1f, t * t * 0.40f);
            }, 2);

            // Opaque, calm navy cards. A subtle vertical gradient and thin
            // border give depth without letting the screen behind show through.
            SavePanel("panel_glass", "#141A36", "#1C2448", "#4A5790", 0.55f, 0.045f);
            SavePanel("panel_glass_strong", "#1A2246", "#252F5C", "#5A6BB4", 0.65f, 0.060f);
            SavePanel("panel_glass_soft", "#222B55", "#2C3768", "#5968A6", 0.55f, 0.050f);
        }

        private static void SavePanel(string name, string bottomHex, string topHex,
            string strokeHex, float strokeAlpha, float sheenAlpha)
        {
            const int s = 256;
            Color bottom = Hex(bottomHex);
            Color top = Hex(topHex);
            Color stroke = Hex(strokeHex);
            stroke.a = strokeAlpha;

            Save(name, s, s, new Vector4(46, 46, 46, 46), (x, y) =>
            {
                float sd = SdBox(x, y, 128f, 128f, 126f, 126f, 46f);
                if (sd > 2.5f) return Clear;

                float t = y / (s - 1f);
                Color col = Color.Lerp(bottom, top, t);
                col.a = 1f;

                if (sd < -2f && y > 200f)
                {
                    float sheen = Mathf.Clamp01((y - 200f) / 55f) * sheenAlpha;
                    col = Over(new Color(1f, 1f, 1f, sheen), col);
                }

                if (Mathf.Abs(sd) <= 1.4f)
                {
                    col = Over(stroke, col);
                }
                return col;
            }, 2);
        }

        // ==================================================================
        //  BUTTONS
        // ==================================================================
        private static void BuildButtons()
        {
            SaveButton("btn_primary", "#9B7BFF", "#6C4DF3", "#4B2FD0", 0.30f, 1.00f, 0.18f);
            SaveButton("btn_gold", "#FFD978", "#F5B93C", "#C97F14", 0.34f, 1.00f, 0.20f);
            SaveButton("btn_danger", "#FF7A88", "#F0455C", "#B82640", 0.30f, 1.00f, 0.16f);
            SaveButton("btn_success", "#5BE8AE", "#2FCC8B", "#178A5C", 0.30f, 1.00f, 0.16f);
            SaveButton("btn_glass", "#43508C", "#2D386E", "#202951", 0.55f, 1.00f, 0.07f);
        }

        private static void SaveButton(string name, string topHex, string midHex, string bottomHex,
            float stroke, float fillAlpha, float gloss)
        {
            const int w = 256;
            const int h = 192;
            Color top = Hex(topHex);
            Color mid = Hex(midHex);
            Color bottom = Hex(bottomHex);

            Save(name, w, h, new Vector4(52, 52, 52, 52), (x, y) =>
            {
                float sd = SdBox(x, y, 128f, 96f, 124f, 92f, 48f);
                if (sd > 0f) return Clear;

                float t = y / (h - 1f);
                Color col = mid;
                col.a = fillAlpha;

                if (t > 0.76f)
                {
                    Color tinted = Color.Lerp(mid, top, (t - 0.76f) / 0.24f);
                    tinted.a = fillAlpha;
                    col = tinted;
                }
                else if (t < 0.24f)
                {
                    Color tinted = Color.Lerp(mid, bottom, (0.24f - t) / 0.24f);
                    tinted.a = fillAlpha;
                    col = tinted;
                }

                float glossT = Mathf.Clamp01((t - 0.50f) / 0.50f);
                col = Over(new Color(1f, 1f, 1f, glossT * glossT * glossT * gloss), col);

                if (t < 0.30f)
                {
                    col = Over(new Color(0f, 0f, 0f, (0.30f - t) * 0.10f), col);
                }

                if (Mathf.Abs(sd) <= 2.0f)
                {
                    col = Over(new Color(1f, 1f, 1f, stroke), col);
                }
                return col;
            }, 2);
        }

        // ==================================================================
        //  TUBES + LIQUID
        // ==================================================================
        private static void BuildTubes()
        {
            Save("tube_glass", 160, 440, Vector4.zero, (x, y) =>
            {
                float sd = SdBox(x, y, 80f, 220f, 78f, 218f, 46f);
                if (sd > 0f) return Clear;

                float t = y / 439f;
                float edge = Mathf.Abs(x - 80f) / 78f;
                float a = Mathf.Lerp(0.30f, 0.10f, t);
                a *= 0.72f + 0.55f * edge;

                Color col = new Color(0.80f, 0.87f, 1f, Mathf.Clamp01(a));

                if (y > 424f)
                {
                    float rim = Mathf.Clamp01((y - 424f) / 14f) * 0.30f;
                    col = Over(new Color(1f, 1f, 1f, rim), col);
                }
                if (Mathf.Abs(sd) <= 1.8f)
                {
                    col = Over(new Color(1f, 1f, 1f, 0.28f), col);
                }
                return col;
            }, 2);

            Save("tube_rim", 160, 440, Vector4.zero, (x, y) =>
            {
                float sd = SdBox(x, y, 80f, 220f, 78f, 218f, 46f);
                return Mathf.Abs(sd) <= 2.2f ? Color.white : Clear;
            }, 2);

            Save("tube_shine", 160, 440, Vector4.zero, (x, y) =>
            {
                if (!InBox(x, y, 80f, 220f, 78f, 218f, 46f)) return Clear;

                float left = Mathf.Exp(-Mathf.Pow((x - 44f) / 15f, 2f)) * 0.30f;
                float narrow = Mathf.Exp(-Mathf.Pow((x - 34f) / 5f, 2f)) * 0.22f;
                float rightEdge = Mathf.Exp(-Mathf.Pow((x - 130f) / 7f, 2f)) * 0.10f;
                float top = Mathf.Clamp01((y - 405f) / 30f) * 0.12f;
                return new Color(1f, 1f, 1f, Mathf.Clamp01(left + narrow + rightEdge + top));
            }, 2);

            Save("liquid_seg", 128, 256, Vector4.zero, (x, y) =>
            {
                bool inside = InBox(x, y, 64f, 128f, 63.5f, 127.5f, 26f)
                              || (y <= 26f && x >= 0.5f && x <= 127.5f);
                if (!inside) return Clear;

                Color col = new Color(0.95f, 0.95f, 0.95f, 1f);
                if (y > 236f)
                {
                    float sheen = Mathf.Clamp01((y - 236f) / 20f) * 0.40f;
                    col = Over(new Color(1f, 1f, 1f, sheen), col);
                }
                if (y < 12f)
                {
                    col = Over(new Color(0f, 0f, 0f, (12f - y) / 12f * 0.10f), col);
                }
                return col;
            }, 2);
        }

        // ==================================================================
        //  PICKUPS / DECOR
        // ==================================================================
        private static void BuildPickups()
        {
            Save("star", 128, 128, Vector4.zero, (x, y) =>
            {
                Vector2[] pts = StarPoints(new Vector2(64f, 64f), 60f, 25f, 5, 90f);
                return InPoly(x, y, pts) ? Color.white : Clear;
            }, 4);

            Save("coin", 128, 128, Vector4.zero, (x, y) =>
            {
                Vector2 p = new Vector2(x - 64f, y - 64f);
                float d = p.magnitude;
                if (d > 60f) return Clear;

                Color col = d > 54f ? Hex("#B9791B") : Hex("#F2AE33");
                if (d < 50f) col = Hex("#FFD978");
                if (Mathf.Abs(d - 45f) <= 2.5f) col = Hex("#E0A22E");

                float hl = Mathf.Exp(-Mathf.Pow((p - new Vector2(-18f, 20f)).magnitude / 16f, 2f)) * 0.55f;
                col = Over(new Color(1f, 1f, 1f, hl), col);

                Vector2[] star = StarPoints(new Vector2(64f, 62f), 22f, 9f, 5, 90f);
                if (InPoly(x, y, star)) col = Over(new Color(0.75f, 0.50f, 0.10f, 0.55f), col);
                return col;
            }, 4);

            Save("sparkle", 64, 64, Vector4.zero, (x, y) =>
            {
                Vector2 p = new Vector2(x - 32f, y - 32f);
                float ax = Mathf.Abs(p.x);
                float ay = Mathf.Abs(p.y);
                float cross = Mathf.Max(0f, 1f - (ax * 1.6f + ay * 7f)) +
                              Mathf.Max(0f, 1f - (ay * 1.6f + ax * 7f));
                return new Color(1f, 1f, 1f, Mathf.Clamp01(cross));
            }, 2);

            Save("confetti", 32, 48, Vector4.zero, (x, y) =>
                InBox(x, y, 16f, 24f, 14f, 22f, 6f) ? Color.white : Clear, 4);

            Save("ring", 128, 128, Vector4.zero, (x, y) =>
                InRing(x, y, 64f, 64f, 42f, 12f) ? Color.white : Clear, 2);
        }

        // ==================================================================
        //  ICONS (white, tinted at runtime)
        // ==================================================================
        private static void BuildIcons()
        {
            SaveIcon("play", (u, v) => Poly(u, v,
                new Vector2(0.34f, 0.20f), new Vector2(0.34f, 0.80f), new Vector2(0.82f, 0.50f)));

            SaveIcon("pause", (u, v) =>
                Box(u, v, 0.37f, 0.5f, 0.075f, 0.26f, 0.05f) ||
                Box(u, v, 0.63f, 0.5f, 0.075f, 0.26f, 0.05f));

            SaveIcon("gear", (u, v) =>
            {
                Vector2 p = new Vector2(u - 0.5f, v - 0.5f);
                float d = p.magnitude;

                bool ring = Mathf.Abs(d - 0.24f) <= 0.075f;
                bool teeth = false;
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45f * D2R;
                    float cx = 0.5f + Mathf.Cos(a) * 0.31f;
                    float cy = 0.5f + Mathf.Sin(a) * 0.31f;
                    if (RotBox(u, v, cx, cy, 0.055f, 0.075f, i * 45f, 0.02f)) teeth = true;
                }
                return (ring || teeth) && d > 0.10f;
            });

            SaveIcon("undo", (u, v) =>
                Arc(u, v, 0.52f, 0.48f, 0.26f, 0.085f, 30f, 330f) ||
                ArrowHead(u, v, 0.52f, 0.48f, 0.26f, 30f, -1f, 0.11f));

            SaveIcon("restart", (u, v) =>
                Arc(u, v, 0.50f, 0.50f, 0.26f, 0.085f, -60f, 230f) ||
                ArrowHead(u, v, 0.50f, 0.50f, 0.26f, -60f, 1f, 0.11f));

            SaveIcon("hint", (u, v) =>
            {
                bool bulb = Circle(u, v, 0.5f, 0.59f, 0.18f);
                bool taper = Poly(u, v,
                    new Vector2(0.42f, 0.46f), new Vector2(0.58f, 0.46f),
                    new Vector2(0.545f, 0.32f), new Vector2(0.455f, 0.32f));
                bool base1 = Box(u, v, 0.5f, 0.27f, 0.075f, 0.035f, 0.02f);
                bool base2 = Box(u, v, 0.5f, 0.21f, 0.055f, 0.028f, 0.02f);
                bool rays = Seg(u, v, 0.5f, 0.79f, 0.5f, 0.87f, 0.04f) ||
                            Seg(u, v, 0.66f, 0.72f, 0.71f, 0.79f, 0.04f) ||
                            Seg(u, v, 0.34f, 0.72f, 0.29f, 0.79f, 0.04f);
                return bulb || taper || base1 || base2 || rays;
            });

            SaveIcon("lock", (u, v) =>
            {
                bool body = Box(u, v, 0.5f, 0.36f, 0.20f, 0.16f, 0.05f);
                bool shackle = Ring(u, v, 0.5f, 0.55f, 0.12f, 0.06f) && v > 0.55f;
                bool keyhole = Circle(u, v, 0.5f, 0.38f, 0.038f) ||
                               Seg(u, v, 0.5f, 0.36f, 0.5f, 0.27f, 0.055f);
                return (body || shackle) && !keyhole;
            });

            SaveIcon("video", (u, v) =>
            {
                bool frame = Box(u, v, 0.5f, 0.5f, 0.32f, 0.22f, 0.08f);
                bool play = Poly(u, v, new Vector2(0.42f, 0.36f), new Vector2(0.42f, 0.64f), new Vector2(0.62f, 0.5f));
                return frame && !play;
            });

            SaveIcon("gift", (u, v) =>
            {
                bool box = Box(u, v, 0.5f, 0.34f, 0.27f, 0.16f, 0.05f);
                bool lid = Box(u, v, 0.5f, 0.56f, 0.31f, 0.07f, 0.04f);
                bool bow = Circle(u, v, 0.43f, 0.65f, 0.065f) || Circle(u, v, 0.57f, 0.65f, 0.065f);
                bool ribbon = u > 0.455f && u < 0.545f && v < 0.62f;
                return (box || lid || bow) && !ribbon;
            });

            SaveIcon("grid", (u, v) =>
                Box(u, v, 0.32f, 0.68f, 0.13f, 0.13f, 0.05f) ||
                Box(u, v, 0.68f, 0.68f, 0.13f, 0.13f, 0.05f) ||
                Box(u, v, 0.32f, 0.32f, 0.13f, 0.13f, 0.05f) ||
                Box(u, v, 0.68f, 0.32f, 0.13f, 0.13f, 0.05f));

            SaveIcon("back", (u, v) =>
                Seg(u, v, 0.64f, 0.28f, 0.38f, 0.50f, 0.10f) ||
                Seg(u, v, 0.38f, 0.50f, 0.64f, 0.72f, 0.10f));

            SaveIcon("close", (u, v) =>
                RotBox(u, v, 0.5f, 0.5f, 0.075f, 0.34f, 45f, 0.05f) ||
                RotBox(u, v, 0.5f, 0.5f, 0.075f, 0.34f, -45f, 0.05f));

            SaveIcon("music", (u, v) =>
                Circle(u, v, 0.32f, 0.25f, 0.09f) ||
                Circle(u, v, 0.68f, 0.31f, 0.09f) ||
                Seg(u, v, 0.40f, 0.28f, 0.40f, 0.72f, 0.05f) ||
                Seg(u, v, 0.76f, 0.34f, 0.76f, 0.78f, 0.05f) ||
                Seg(u, v, 0.40f, 0.72f, 0.76f, 0.78f, 0.10f));

            SaveIcon("sound", (u, v) =>
            {
                bool speaker = Poly(u, v,
                    new Vector2(0.16f, 0.42f), new Vector2(0.30f, 0.42f),
                    new Vector2(0.48f, 0.26f), new Vector2(0.48f, 0.74f),
                    new Vector2(0.30f, 0.58f), new Vector2(0.16f, 0.58f));
                bool wave1 = Arc(u, v, 0.46f, 0.50f, 0.20f, 0.05f, -50f, 50f);
                bool wave2 = Arc(u, v, 0.46f, 0.50f, 0.30f, 0.05f, -45f, 45f);
                return speaker || wave1 || wave2;
            });

            SaveIcon("vibrate", (u, v) =>
            {
                bool frame = Box(u, v, 0.5f, 0.5f, 0.15f, 0.27f, 0.05f);
                bool inner = Box(u, v, 0.5f, 0.5f, 0.11f, 0.23f, 0.035f);
                bool left = Box(u, v, 0.20f, 0.5f, 0.025f, 0.10f, 0.02f);
                bool right = Box(u, v, 0.80f, 0.5f, 0.025f, 0.10f, 0.02f);
                return (frame && !inner) || left || right;
            });

            SaveIcon("calendar", (u, v) =>
            {
                bool frame = Box(u, v, 0.5f, 0.46f, 0.27f, 0.28f, 0.06f);
                bool inner = Box(u, v, 0.5f, 0.42f, 0.22f, 0.20f, 0.035f);
                bool header = u > 0.25f && u < 0.75f && v > 0.56f && v < 0.72f;
                bool tabs = Box(u, v, 0.38f, 0.78f, 0.03f, 0.075f, 0.02f) ||
                            Box(u, v, 0.62f, 0.78f, 0.03f, 0.075f, 0.02f);
                return (frame && !inner) || (header && frame) || tabs;
            });
        }

        // ==================================================================
        //  HELPERS
        // ==================================================================
        private static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

        private static void SaveIcon(string name, Func<float, float, bool> inside)
        {
            const int s = 128;
            Save(name, s, s, Vector4.zero, (x, y) =>
            {
                float u = x / s;
                float v = y / s;
                return inside(u, v) ? Color.white : Clear;
            }, 4);
        }

        private static void Save(string name, int w, int h, Vector4 border,
            Func<float, float, Color> shader, int samples = 2)
        {
            Color[] pixels = new Color[w * h];
            int n = Mathf.Max(1, samples * samples);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector4 acc = Vector4.zero;

                    for (int sy = 0; sy < samples; sy++)
                    {
                        for (int sx = 0; sx < samples; sx++)
                        {
                            float px = x + (sx + 0.5f) / samples;
                            float py = y + (sy + 0.5f) / samples;
                            Color c = shader(px, py);
                            acc.x += c.r * c.a;
                            acc.y += c.g * c.a;
                            acc.z += c.b * c.a;
                            acc.w += c.a;
                        }
                    }

                    pixels[y * w + x] = acc.w <= 1e-5f
                        ? new Color(0f, 0f, 0f, 0f)
                        : new Color(acc.x / acc.w, acc.y / acc.w, acc.z / acc.w, acc.w / n);
                }
            }

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels);
            tex.Apply();

            string path = Folder + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null)
            {
                Debug.LogError("[ProceduralArt] Failed to import " + path);
                return;
            }

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spriteBorder = border;
            imp.spritePixelsPerUnit = 100f;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.isReadable = false;
            imp.SaveAndReimport();
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }

        private static Color Over(Color top, Color bottom)
        {
            float a = top.a + bottom.a * (1f - top.a);
            if (a <= 1e-5f) return Clear;

            float inv = 1f / a;
            float r = (top.r * top.a + bottom.r * bottom.a * (1f - top.a)) * inv;
            float g = (top.g * top.a + bottom.g * bottom.a * (1f - top.a)) * inv;
            float b = (top.b * top.a + bottom.b * bottom.a * (1f - top.a)) * inv;
            return new Color(r, g, b, a);
        }

        private static Color Radial(float x, float y, float cx, float cy, float radius, Color color, float strength)
        {
            float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / radius;
            if (d >= 1f) return Clear;
            float a = Mathf.Pow(1f - d, 2f) * strength;
            return new Color(color.r, color.g, color.b, a);
        }

        private static Vector2[] StarPoints(Vector2 center, float outer, float inner, int points, float rotationDeg)
        {
            Vector2[] pts = new Vector2[points * 2];
            for (int i = 0; i < pts.Length; i++)
            {
                float r = (i % 2 == 0) ? outer : inner;
                float a = (rotationDeg + i * (180f / points)) * D2R;
                pts[i] = center + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            return pts;
        }

        // ---------------- SDF / shape tests ----------------
        private static float SdBox(float px, float py, float cx, float cy, float hw, float hh, float r)
        {
            r = Mathf.Min(r, Mathf.Min(hw, hh));
            float qx = Mathf.Abs(px - cx) - (hw - r);
            float qy = Mathf.Abs(py - cy) - (hh - r);
            float ax = Mathf.Max(qx, 0f);
            float ay = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ax * ax + ay * ay) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        private static bool InBox(float px, float py, float cx, float cy, float hw, float hh, float r)
        {
            return SdBox(px, py, cx, cy, hw, hh, r) <= 0f;
        }

        private static bool InCircle(float px, float py, float cx, float cy, float r)
        {
            float dx = px - cx;
            float dy = py - cy;
            return dx * dx + dy * dy <= r * r;
        }

        private static bool InPoly(float px, float py, Vector2[] pts)
        {
            bool inside = false;
            for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
            {
                if (((pts[i].y > py) != (pts[j].y > py)) &&
                    (px < (pts[j].x - pts[i].x) * (py - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x))
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        private static bool NearSeg(float px, float py, float ax, float ay, float bx, float by, float width)
        {
            float dx = bx - ax;
            float dy = by - ay;
            float len2 = dx * dx + dy * dy;
            float t = len2 > 1e-6f ? Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / len2) : 0f;
            float qx = ax + dx * t;
            float qy = ay + dy * t;
            float ex = px - qx;
            float ey = py - qy;
            return ex * ex + ey * ey <= width * width * 0.25f;
        }

        private static bool InRing(float px, float py, float cx, float cy, float radius, float width)
        {
            float dx = px - cx;
            float dy = py - cy;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            return Mathf.Abs(d - radius) <= width * 0.5f;
        }

        private static bool InArc(float px, float py, float cx, float cy, float radius, float width, float a0, float a1)
        {
            if (!InRing(px, py, cx, cy, radius, width)) return false;

            float ang = Mathf.Atan2(py - cy, px - cx) * R2D;
            ang = (ang % 360f + 360f) % 360f;
            a0 = (a0 % 360f + 360f) % 360f;
            a1 = (a1 % 360f + 360f) % 360f;

            return a0 <= a1
                ? ang >= a0 && ang <= a1
                : ang >= a0 || ang <= a1;
        }

        private static bool InRotBox(float px, float py, float cx, float cy, float hw, float hh, float deg, float r = 0f)
        {
            float rad = -deg * D2R;
            float dx = px - cx;
            float dy = py - cy;
            float lx = dx * Mathf.Cos(rad) - dy * Mathf.Sin(rad) + cx;
            float ly = dx * Mathf.Sin(rad) + dy * Mathf.Cos(rad) + cy;
            return InBox(lx, ly, cx, cy, hw, hh, r);
        }

        private static bool ArrowHead(float u, float v, float cx, float cy, float radius,
            float angleDeg, float dir, float size)
        {
            float a = angleDeg * D2R;
            Vector2 p = new Vector2(cx + Mathf.Cos(a) * radius, cy + Mathf.Sin(a) * radius);
            Vector2 radial = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Vector2 tangent = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * dir;

            Vector2 tip = p + tangent * size;
            Vector2 b1 = p + radial * size * 0.85f - tangent * size * 0.20f;
            Vector2 b2 = p - radial * size * 0.85f - tangent * size * 0.20f;
            return InPoly(u, v, new[] { tip, b1, b2 });
        }

        // ---------------- UV wrappers ----------------
        private static bool Box(float u, float v, float cx, float cy, float hw, float hh, float r) =>
            InBox(u, v, cx, cy, hw, hh, r);

        private static bool Circle(float u, float v, float cx, float cy, float r) =>
            InCircle(u, v, cx, cy, r);

        private static bool Poly(float u, float v, params Vector2[] p) => InPoly(u, v, p);

        private static bool Seg(float u, float v, float ax, float ay, float bx, float by, float w) =>
            NearSeg(u, v, ax, ay, bx, by, w);

        private static bool Ring(float u, float v, float cx, float cy, float radius, float w) =>
            InRing(u, v, cx, cy, radius, w);

        private static bool Arc(float u, float v, float cx, float cy, float radius, float w, float a0, float a1) =>
            InArc(u, v, cx, cy, radius, w, a0, a1);

        private static bool RotBox(float u, float v, float cx, float cy, float hw, float hh, float deg, float r = 0f) =>
            InRotBox(u, v, cx, cy, hw, hh, deg, r);
    }
}
