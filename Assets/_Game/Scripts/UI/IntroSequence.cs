using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>
    /// Oyun açılışında bir kez oynayan giriş: karanlıkta yükselen közler, üç satırlık hikâye, ardından KÜL SUNAĞI başlığı.
    /// Herhangi bir tuş/tık atlatır. Gerçek zamanla akar (oyun duraklasa da).
    /// </summary>
    public sealed class IntroSequence
    {
        public const float Length = 11f;
        const float FadeOutAt = 9.6f, FadeOutTime = 1.3f;
        static bool played;

        static readonly string[] Lines =
        {
            "Bir zamanlar sunaklar yanardı; ateşleri ölüleri yerinde tutardı.",
            "Sonra ateş söndü. Kemikler kalktı, kül dünyayı yutmaya başladı.",
            "Son kıvılcım sende. Sunakları yeniden yak.",
        };
        static readonly float[] LineAt = { 0.6f, 2.6f, 4.8f };
        static readonly Color Ember = new Color(1f, 0.5f, 0.15f);
        static readonly Color Gold = new Color(1f, 0.8f, 0.4f);

        readonly GameObject root;
        readonly CanvasGroup group;
        readonly Text[] lines = new Text[3];
        readonly Text title, subtitle, skip;
        readonly RectTransform titleRt;
        readonly RectTransform[] embers = new RectTransform[48];
        readonly Image[] emberImg = new Image[48];
        readonly Vector2[] emberVel = new Vector2[48];
        readonly float[] emberPhase = new float[48];
        float t;
        bool titleSound;

        public bool IsPlaying => root != null && root.activeSelf;

        /// <summary>Bu oturumda daha önce oynadıysa null döner.</summary>
        public static IntroSequence TryCreate(Transform parent)
        {
            if (played) return null;
            played = true;
            return new IntroSequence(parent);
        }

        IntroSequence(Transform parent)
        {
            var bg = UiFactory.Image("Giris", parent, Color.black, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            root = bg.gameObject;
            group = root.AddComponent<CanvasGroup>();
            var t0 = root.transform;
            // Alttan yükselen kızıl ışıma
            for (int i = 0; i < 12; i++)
            {
                float h = 0.03f + i * 0.03f;
                var glow = UiFactory.Image("Isima" + i, t0, new Color(0.6f, 0.15f, 0.02f, 0.035f), Vector2.zero, new Vector2(1f, h), Vector2.zero, Vector2.zero);
                glow.raycastTarget = false;
            }
            for (int i = 0; i < embers.Length; i++)
            {
                var img = UiFactory.Image("Kor" + i, t0, Ember, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-3, -3), new Vector2(3, 3));
                img.raycastTarget = false;
                embers[i] = img.rectTransform;
                emberImg[i] = img;
                Respawn(i, true);
            }
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i] = UiFactory.Text("Satir" + i, t0, Lines[i], 30, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-900, 70 - i * 70), new Vector2(900, 120 - i * 70), FontStyle.Normal);
                lines[i].color = new Color(0.9f, 0.86f, 0.8f, 0f);
            }
            title = UiFactory.Title("Baslik", t0, "KÜL SUNAĞI", 120, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-900, -10), new Vector2(900, 150));
            title.color = new Color(Gold.r, Gold.g, Gold.b, 0f);
            var o = title.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.5f, 0.12f, 0f, 0.8f);
            o.effectDistance = new Vector2(3, -3);
            titleRt = title.rectTransform;
            subtitle = UiFactory.Text("Alt", t0, "küllerin içinden yüksel", 30, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-600, -70), new Vector2(600, -20), FontStyle.Normal);
            subtitle.color = new Color(1f, 0.6f, 0.3f, 0f);
            skip = UiFactory.Text("Atla", t0, "herhangi bir tuş: geç", 18, TextAnchor.LowerRight, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-400, 24), new Vector2(-30, 54), FontStyle.Normal);
            skip.color = new Color(0.6f, 0.6f, 0.65f, 0f);
            root.transform.SetAsLastSibling();
            GameAudio.Play("altar", 0.5f, 0f, 1f, 0.6f);
        }

        void Respawn(int i, bool anywhere)
        {
            float x = Random.Range(-1000f, 1000f);
            float y = anywhere ? Random.Range(-560f, 560f) : Random.Range(-620f, -560f);
            embers[i].anchoredPosition = new Vector2(x, y);
            float s = Random.Range(3f, 9f);
            embers[i].sizeDelta = new Vector2(s, s);
            emberVel[i] = new Vector2(Random.Range(-12f, 12f), Random.Range(40f, 110f));
            emberPhase[i] = Random.Range(0f, 10f);
        }

        static float Fade(float time, float start, float inTime, float end, float outTime) =>
            Mathf.Clamp01((time - start) / inTime) * (1f - Mathf.Clamp01((time - end) / outTime));

        static bool AnyInput()
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            var g = Gamepad.current;
            return (k != null && k.anyKey.wasPressedThisFrame)
                || (m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame))
                || (g != null && (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame));
        }

        public void Update(float udt)
        {
            if (!IsPlaying) return;
            // Sahne yüklenirken ilk kare çok uzun sürebilir: zamanı sıçratma
            udt = Mathf.Min(udt, 0.05f);
            t += udt;
            if (t > 0.4f && t < FadeOutAt && AnyInput()) { t = FadeOutAt; titleSound = true; }

            for (int i = 0; i < embers.Length; i++)
            {
                var p = embers[i].anchoredPosition + emberVel[i] * udt;
                p.x += Mathf.Sin(t * 1.3f + emberPhase[i]) * 18f * udt;
                embers[i].anchoredPosition = p;
                var c = emberImg[i].color;
                c.a = 0.35f + 0.6f * Mathf.Abs(Mathf.Sin(t * 2.5f + emberPhase[i])) * Mathf.Clamp01((620f - p.y) / 300f);
                emberImg[i].color = c;
                if (p.y > 620f) Respawn(i, false);
            }

            for (int i = 0; i < lines.Length; i++)
            {
                var c = lines[i].color;
                c.a = Fade(t, LineAt[i], 1f, 6.4f, 0.8f);
                lines[i].color = c;
            }

            float ta = Fade(t, 7f, 1.2f, 99f, 1f);
            title.color = new Color(Gold.r, Gold.g, Gold.b, ta);
            titleRt.localScale = Vector3.one * Mathf.Lerp(1.12f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 7f) / 2f)));
            subtitle.color = new Color(1f, 0.6f, 0.3f, Fade(t, 7.9f, 1f, 99f, 1f));
            skip.color = new Color(0.6f, 0.6f, 0.65f, Fade(t, 1f, 1f, FadeOutAt, 0.3f) * 0.8f);
            if (!titleSound && t >= 7f)
            {
                titleSound = true;
                GameAudio.Play("boss_slam", 0.45f, 0f, 1f, 0.6f);
                GameAudio.Play("sparkle", 0.6f, 0f, 1f, 0.8f);
            }

            group.alpha = 1f - Mathf.Clamp01((t - FadeOutAt) / FadeOutTime);
            if (t >= FadeOutAt + FadeOutTime) root.SetActive(false);
        }
    }
}
