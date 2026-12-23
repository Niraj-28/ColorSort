using System.Collections.Generic;
using ColorSortMaster.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ColorSortMaster.UI
{
    /// <summary>
    /// Calm aurora backdrop: a deep gradient, a few slow glow washes and a soft vignette.
    /// Kept deliberately quiet so the puzzle UI stays the focus. Fully procedural.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class AnimatedBackground : MonoBehaviour
    {
        public int orbCount = 4;
        public int bubbleCount = 10;
        public float driftSpeed = 0.10f;

        private class Orb
        {
            public RectTransform Rect;
            public Vector2 BasePosition;
            public Vector2 Drift;
            public float Speed;
            public float Phase;
            public float Spin;
        }

        private class Bubble
        {
            public RectTransform Rect;
            public float Speed;
            public float Sway;
            public float Phase;
            public float StartY;
            public float Size;
        }

        private readonly List<Orb> _orbs = new List<Orb>();
        private readonly List<Bubble> _bubbles = new List<Bubble>();
        private RectTransform _rt;
        private float _time;
        private bool _built;

        private void Awake()
        {
            _rt = (RectTransform)transform;
            Build();
        }

        private void Build()
        {
            if (_built || transform.childCount > 0) return;
            _built = true;

            // Base gradient
            Image gradient = UIBuilder.Image("Gradient", transform, "bg_gradient", Color.white, Image.Type.Simple, false);
            UIBuilder.Stretch(gradient.rectTransform);

            // Aurora orbs (drawn back to front)
            Color[] tints =
            {
                GameSettings.LiquidColors[6],
                GameSettings.LiquidColors[4],
                GameSettings.LiquidColors[5],
                GameSettings.LiquidColors[0],
                GameSettings.LiquidColors[1]
            };

            // Clamp at runtime too so scenes authored with older defaults stay calm.
            int orbs = Mathf.Clamp(orbCount, 0, 4);
            int bubbles = Mathf.Clamp(bubbleCount, 0, 10);

            for (int i = 0; i < orbs; i++)
            {
                Image orb = UIBuilder.Image($"Orb_{i}", transform, "glow", Color.white, Image.Type.Simple, false);
                Color tint = tints[i % tints.Length];
                tint.a = 0.085f - i * 0.010f;
                orb.color = tint;

                RectTransform rt = orb.rectTransform;
                float size = 900f - i * 110f;
                rt.sizeDelta = new Vector2(size, size);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);

                Vector2 basePos = new Vector2(
                    Mathf.Cos(i * 1.7f) * 340f,
                    Mathf.Sin(i * 1.3f) * 640f + 40f);
                rt.anchoredPosition = basePos;

                _orbs.Add(new Orb
                {
                    Rect = rt,
                    BasePosition = basePos,
                    Drift = new Vector2(40f + i * 12f, 28f + i * 12f),
                    Speed = 0.13f + i * 0.03f,
                    Phase = i * 1.9f,
                    Spin = (i % 2 == 0 ? 1f : -1f) * (1.5f + i * 0.5f)
                });
            }

            // Rising bubbles
            for (int i = 0; i < bubbles; i++)
            {
                Image bubble = UIBuilder.Image($"Bubble_{i}", transform, "bubble", Color.white, Image.Type.Simple, false);
                float size = Random.Range(8f, 26f);
                Color c = Color.Lerp(GameSettings.LiquidColors[5], Color.white, Random.Range(0.1f, 0.5f));
                c.a = Random.Range(0.03f, 0.08f);
                bubble.color = c;

                RectTransform rt = bubble.rectTransform;
                rt.sizeDelta = new Vector2(size, size);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                float x = Random.Range(-520f, 520f);
                float y = Random.Range(-980f, 980f);
                rt.anchoredPosition = new Vector2(x, y);

                _bubbles.Add(new Bubble
                {
                    Rect = rt,
                    Speed = Random.Range(8f, 26f),
                    Sway = Random.Range(4f, 14f),
                    Phase = Random.Range(0f, 6.28f),
                    StartY = y,
                    Size = size
                });
            }

            // Vignette on top of orbs, under the real UI content.
            Image vignette = UIBuilder.Image("Vignette", transform, "bg_vignette", Color.white, Image.Type.Simple, false);
            UIBuilder.Stretch(vignette.rectTransform);
        }

        private void Update()
        {
            _time += Time.unscaledDeltaTime;
            float t = _time * driftSpeed;

            for (int i = 0; i < _orbs.Count; i++)
            {
                Orb orb = _orbs[i];
                if (orb.Rect == null) continue;
                orb.Rect.anchoredPosition = orb.BasePosition + new Vector2(
                    Mathf.Sin(t * orb.Speed * 6f + orb.Phase) * orb.Drift.x,
                    Mathf.Cos(t * orb.Speed * 5f + orb.Phase) * orb.Drift.y);
                orb.Rect.localEulerAngles = new Vector3(0f, 0f, _time * orb.Spin);
            }

            for (int i = 0; i < _bubbles.Count; i++)
            {
                Bubble bubble = _bubbles[i];
                if (bubble.Rect == null) continue;

                Vector2 pos = bubble.Rect.anchoredPosition;
                pos.y += bubble.Speed * Time.unscaledDeltaTime;
                pos.x += Mathf.Sin(_time * 0.7f + bubble.Phase) * bubble.Sway * Time.unscaledDeltaTime;

                if (pos.y > 1080f + bubble.Size)
                {
                    pos.y = -1080f - bubble.Size;
                    pos.x = Random.Range(-520f, 520f);
                    bubble.StartY = pos.y;
                }

                bubble.Rect.anchoredPosition = pos;
            }
        }
    }
}
