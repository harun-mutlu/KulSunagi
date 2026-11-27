using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>Giriş zamanlaması (Harun'un tarifi): süzülerek iniş → kamera tam tur → 3-2-1-BAŞLA.</summary>
    public static class GirisKurallari
    {
        public const float Descent = 1.5f, Orbit = 3f, CountStep = 0.75f, StartHeight = 12f, SkipLockout = 0.25f;
        /// <summary>BAŞLA! anı: süre ve doğum burada başlar.</summary>
        public const float GoTime = Descent + Orbit + 3f * CountStep;
        /// <summary>BAŞLA! yazısı da söndüğünde giriş biter.</summary>
        public const float Total = GoTime + CountStep;

        /// <summary>Karakterin yerden yüksekliği: 12 m'den yavaşlayarak iner.</summary>
        public static float Height(float t)
        {
            float k = Mathf.Clamp01(t / Descent);
            return StartHeight * (1f - k) * (1f - k);
        }

        /// <summary>İnişin olduğu kare (tek sefer).</summary>
        public static bool Landed(float t, float dt) => t >= Descent && t - dt < Descent;

        /// <summary>Kamera tur açısı (derece): iniş bitince 0→360, yumuşak giriş/çıkış.</summary>
        public static float OrbitAngle(float t)
        {
            float k = Mathf.Clamp01((t - Descent) / Orbit);
            return 360f * k * k * (3f - 2f * k);
        }

        /// <summary>Ekrandaki sayı: 3, 2, 1, 0 = BAŞLA!, -1 = yok.</summary>
        public static int CountNumber(float t)
        {
            float s = t - (Descent + Orbit);
            if (s < 0f || s >= 4f * CountStep) return -1;
            return 3 - (int)(s / CountStep);
        }

        public static bool ClockRuns(bool introActive) => !introActive;

        /// <summary>Seçimi yapan tık/tuş girişi hemen atlatmasın.</summary>
        public static bool CanSkip(float t) => t >= SkipLockout;
    }

    /// <summary>
    /// Karakter seçilince oynar: karakter yukarıdan süzülür, inişte kor patlaması, kamera tam tur, ortada 3-2-1-BAŞLA!.
    /// Herhangi bir tuş/tık atlatır. Bitince (ya da atlanınca) koşu başlar.
    /// </summary>
    public sealed class GirisAnimasyonu
    {
        static readonly Color Ember = new Color(1f, 0.5f, 0.15f);
        static readonly Color Gold = new Color(1f, 0.8f, 0.35f);

        readonly GameObject root;
        readonly Text number, skip;
        readonly RectTransform numberRt;
        float t;
        int shown = -1;
        bool active, released;

        public bool IsPlaying => active;

        public GirisAnimasyonu(Transform parent)
        {
            var r = UiFactory.Rect("GirisAnimasyonu", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            root = r.gameObject;
            number = UiFactory.Title("Sayi", r, "", 190, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-600, -40), new Vector2(600, 260));
            number.horizontalOverflow = HorizontalWrapMode.Overflow;
            number.verticalOverflow = VerticalWrapMode.Overflow;
            numberRt = number.rectTransform;
            skip = UiFactory.Text("Atla", r, "Atlamak için bir tuşa bas", 20, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-300, 40), new Vector2(300, 70), FontStyle.Normal);
            skip.color = new Color(1f, 1f, 1f, 0.55f);
            root.SetActive(false);
        }

        public void Begin()
        {
            t = 0f; shown = -1; active = true; released = false;
            root.SetActive(true);
            number.text = "";
            RunManager.Instance.IntroActive = true;
            Apply();
        }

        public void Update(float dt)
        {
            if (!active) return;
            var run = RunManager.Instance;
            if (run == null || run.IsOver) { Finish(); return; }
            t += dt;
            if (GirisKurallari.CanSkip(t) && t < GirisKurallari.GoTime && AnyInput()) { Release(); Finish(); return; }

            if (GirisKurallari.Landed(t, dt)) LandBurst(run);
            Apply();

            int n = GirisKurallari.CountNumber(t);
            if (n != shown)
            {
                shown = n;
                if (n > 0) { number.text = n.ToString(); number.color = Color.white; GameAudio.Play("ui_confirm", 0.9f, 0f, 0f, 0.8f + (3 - n) * 0.15f); }
                else if (n == 0) { number.text = "BAŞLA!"; number.color = Gold; GameAudio.Play("levelup", 0.8f, 0f, 0.1f); Release(); }
                else number.text = "";
            }
            if (n >= 0)
            {
                float s = (t - (GirisKurallari.Descent + GirisKurallari.Orbit)) / GirisKurallari.CountStep;
                float k = s - Mathf.Floor(s); // her sayının içinde 0..1
                numberRt.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, Mathf.Clamp01(k * 4f));
                var c = number.color; c.a = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f; number.color = c;
            }
            skip.gameObject.SetActive(t < GirisKurallari.GoTime);
            if (t >= GirisKurallari.Total) Finish();
        }

        void Apply()
        {
            var run = RunManager.Instance;
            if (run.Player) run.Player.IntroLift = active && !released ? GirisKurallari.Height(t) : 0f;
            FollowCamera.IntroYawOffset = active && !released ? GirisKurallari.OrbitAngle(t) % 360f : 0f;
        }

        void LandBurst(RunManager run)
        {
            var p = run.Player.transform.position;
            var fx = Effects.Instance;
            if (fx)
            {
                fx.Ring(p + Vector3.up * 0.12f, 6f, Ember, 0.7f, 0.5f);
                fx.Ring(p + Vector3.up * 0.1f, 3.5f, Gold, 0.45f, 0.3f);
                fx.SparkCircle(p + Vector3.up * 0.4f, 2.5f, Ember, 36);
                fx.Sparks(p + Vector3.up * 0.6f, Gold, 24);
                fx.LightFlash(p + Vector3.up * 1.5f, Ember, 6f, 12f, 0.5f);
            }
            FollowCamera.Shake(0.35f);
            GameAudio.Play("shock", 0.8f, 0.05f, 0.1f, 0.9f);
        }

        /// <summary>Oyun başlar (BAŞLA! anı ya da atlama): süre ve doğum açılır, karakter yerde, kamera oyuncunun açısında.</summary>
        void Release()
        {
            if (released) return;
            released = true;
            RunManager.Instance.IntroActive = false;
            Apply();
        }

        void Finish()
        {
            Release();
            active = false;
            root.SetActive(false);
        }

        static bool AnyInput()
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            return (k != null && k.anyKey.wasPressedThisFrame)
                || (m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame));
        }
    }
}
