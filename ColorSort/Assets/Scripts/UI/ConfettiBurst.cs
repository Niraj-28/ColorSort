using System.Collections.Generic;
using ColorSortMaster.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ColorSortMaster.UI
{
    /// <summary>Lightweight procedural confetti for victory moments.</summary>
    public class ConfettiBurst : MonoBehaviour
    {
        private class Piece
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Velocity;
            public float Gravity;
            public float RotationSpeed;
            public float Life;
            public float MaxLife;
            public float Wobble;
            public float Phase;
            public Vector2 BasePosition;
        }

        private readonly List<Piece> _pieces = new List<Piece>();
        private float _time;

        public static void PlayBurst(RectTransform parent, Vector2 origin, int count = 48)
        {
            if (parent == null) return;

            GameObject go = new GameObject("ConfettiFX", typeof(RectTransform));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            UIBuilder.Stretch(rt);
            rt.SetAsLastSibling();

            ConfettiBurst fx = go.AddComponent<ConfettiBurst>();
            fx.SpawnBurst(origin, count);
        }

        public static void PlayRain(RectTransform parent, int count = 60)
        {
            if (parent == null) return;

            GameObject go = new GameObject("ConfettiRain", typeof(RectTransform));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            UIBuilder.Stretch(rt);
            rt.SetAsLastSibling();

            ConfettiBurst fx = go.AddComponent<ConfettiBurst>();
            fx.SpawnRain(count);
        }

        private void SpawnBurst(Vector2 origin, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float speed = Random.Range(420f, 1080f);
                Vector2 velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed * 0.85f + 220f);
                _pieces.Add(CreatePiece(origin, velocity, Random.Range(0.9f, 2.1f)));
            }
        }

        private void SpawnRain(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 origin = new Vector2(Random.Range(-540f, 540f), Random.Range(820f, 1080f));
                Vector2 velocity = new Vector2(Random.Range(-130f, 130f), Random.Range(-520f, -180f));
                _pieces.Add(CreatePiece(origin, velocity, Random.Range(1.4f, 2.6f)));
            }
        }

        private Piece CreatePiece(Vector2 origin, Vector2 velocity, float life)
        {
            string[] sprites = { "confetti", "sparkle", "rounded" };
            string spriteName = sprites[Random.Range(0, sprites.Length)];

            Color[] palette =
            {
                GameSettings.LiquidColors[0],
                GameSettings.LiquidColors[1],
                GameSettings.LiquidColors[2],
                GameSettings.LiquidColors[4],
                GameSettings.LiquidColors[5],
                GameSettings.LiquidColors[6],
                GameSettings.GoldColor,
                Color.white
            };

            Image img = UIBuilder.Image($"P{_pieces.Count}", transform, spriteName, palette[Random.Range(0, palette.Length)], Image.Type.Simple, false);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            img.rectTransform.anchoredPosition = origin;
            img.rectTransform.sizeDelta = spriteName == "sparkle"
                ? new Vector2(Random.Range(14f, 26f), Random.Range(14f, 26f))
                : new Vector2(Random.Range(10f, 18f), Random.Range(18f, 34f));
            img.rectTransform.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));

            return new Piece
            {
                Rect = img.rectTransform,
                Image = img,
                Velocity = velocity,
                Gravity = Random.Range(900f, 1500f),
                RotationSpeed = Random.Range(-420f, 420f),
                Life = 0f,
                MaxLife = life,
                Wobble = Random.Range(12f, 46f),
                Phase = Random.Range(0f, 6.28f),
                BasePosition = origin
            };
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _time += dt;
            bool anyAlive = false;

            for (int i = 0; i < _pieces.Count; i++)
            {
                Piece p = _pieces[i];
                if (p.Rect == null) continue;
                p.Life += dt;
                if (p.Life >= p.MaxLife)
                {
                    p.Rect.gameObject.SetActive(false);
                    continue;
                }
                anyAlive = true;

                p.Velocity.y -= p.Gravity * dt;
                p.Velocity.x *= 1f - 1.4f * dt;
                p.BasePosition += p.Velocity * dt;
                p.Rect.anchoredPosition = p.BasePosition + new Vector2(
                    Mathf.Sin(_time * 4f + p.Phase) * p.Wobble * dt,
                    0f);
                p.Rect.localEulerAngles = new Vector3(0f, 0f,
                    p.Rect.localEulerAngles.z + p.RotationSpeed * dt);

                float fadeStart = p.MaxLife * 0.7f;
                if (p.Life > fadeStart)
                {
                    Color c = p.Image.color;
                    c.a = Mathf.Clamp01(1f - (p.Life - fadeStart) / (p.MaxLife - fadeStart));
                    p.Image.color = c;
                }
            }

            if (!anyAlive)
            {
                Destroy(gameObject);
            }
        }
    }
}
