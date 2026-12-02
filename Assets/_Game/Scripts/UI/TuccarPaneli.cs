using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>
    /// Evrim Tüccarı penceresi: evrim hakkı ve en üst seviyedeki silah/pasifler; her kartta Evrimleştir düğmesi.
    /// Ayrıca HUD'da tüccara yön oku ve yakındayken tuş ipucu.
    /// </summary>
    public sealed class TuccarPaneli
    {
        static readonly Color Gold = new Color(1f, 0.78f, 0.3f);
        static readonly Color Muted = new Color(0.66f, 0.71f, 0.8f);
        static readonly Color Evo = new Color(1f, 0.55f, 0.95f);
        static readonly Color Slot = new Color(0.06f, 0.065f, 0.09f, 0.95f);

        readonly GameObject root;
        readonly RectTransform content;
        readonly CanvasGroup group;
        readonly RectTransform hud;
        readonly Image ok;
        readonly Text ipucu;
        float openTime;

        public bool IsOpen => root.activeSelf;

        public TuccarPaneli(Transform canvas, RectTransform hud)
        {
            this.hud = hud;
            var bg = UiFactory.Image("TuccarPaneli", canvas, new Color(0.02f, 0.025f, 0.045f, 0.88f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            root = bg.gameObject;
            group = root.AddComponent<CanvasGroup>();
            content = UiFactory.Fill("Icerik", bg.transform);
            root.SetActive(false);

            ok = UiFactory.Sprite("TuccarOku", hud, UiIcons.Dash, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-30, -30), new Vector2(30, 30));
            ok.raycastTarget = false;
            ok.gameObject.SetActive(false);
            ipucu = UiFactory.Text("TuccarIpucu", hud, "", 26, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-300, 250), new Vector2(300, 290));
            ipucu.color = Color.white;
            ipucu.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
            ipucu.gameObject.SetActive(false);
        }

        public void Open()
        {
            Build();
            root.SetActive(true);
            openTime = Time.unscaledTime;
            group.alpha = 0f;
            GameAudio.Play("card_open", 0.6f, 0f, 0.1f, 0.9f);
        }

        public void Close() => root.SetActive(false);

        public void Update()
        {
            HudGuncelle();
            if (!IsOpen) return;
            float t = Mathf.Clamp01((Time.unscaledTime - openTime) / 0.18f);
            group.alpha = t;
            content.localScale = Vector3.one * Mathf.Lerp(1.04f, 1f, 1f - (1f - t) * (1f - t));
        }

        // ---------- HUD: yön oku ve ipucu ----------

        void HudGuncelle()
        {
            var tc = EvrimTuccari.Instance;
            var run = RunManager.Instance;
            bool goster = tc != null && tc.Burada && run != null && run.Started && !run.IsOver && !IsOpen;
            ipucu.gameObject.SetActive(goster && tc.Yakinda && !run.IsPaused);
            if (ipucu.gameObject.activeSelf) ipucu.text = $"{Kontroller.TusAdi(Kontroller.Yol(Eylem.Etkilesim))}   Evrim Tüccarı";

            var cam = Camera.main;
            if (!goster || cam == null || tc.Yakinda) { ok.gameObject.SetActive(false); return; }
            ok.gameObject.SetActive(true);
            var sp = cam.WorldToScreenPoint(tc.Konum + Vector3.up * 3.2f);
            bool arkada = sp.z < 0f;
            var merkez = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var d = new Vector2(sp.x, sp.y) - merkez;
            if (arkada) d = -d;
            float pay = 80f * Screen.height / 1080f;
            bool ekranda = !arkada && sp.x > pay && sp.x < Screen.width - pay && sp.y > pay && sp.y < Screen.height - pay;
            Vector2 ekran;
            float aci;
            if (ekranda)
            {
                // Tüccar görünüyor: başının üstünde aşağı bakan, hafif sallanan ok
                ekran = new Vector2(sp.x, sp.y + (24f + Mathf.Sin(Time.unscaledTime * 5f) * 8f) * Screen.height / 1080f);
                aci = -90f;
            }
            else
            {
                if (d.sqrMagnitude < 1f) d = Vector2.up;
                float sx = (merkez.x - pay) / Mathf.Max(0.001f, Mathf.Abs(d.x));
                float sy = (merkez.y - pay) / Mathf.Max(0.001f, Mathf.Abs(d.y));
                ekran = merkez + d * Mathf.Min(sx, sy);
                aci = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            }
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, ekran, null, out var yerel))
                ok.rectTransform.anchoredPosition = yerel;
            ok.rectTransform.localRotation = Quaternion.Euler(0f, 0f, aci);
            float nabiz = 0.75f + Mathf.Sin(Time.unscaledTime * 4f) * 0.25f;
            ok.color = new Color(1f, 1f, 1f, nabiz);
        }

        // ---------- pencere ----------

        void Build()
        {
            UiFactory.Clear(content);
            var run = RunManager.Instance;
            var cfg = run.Config;

            var frame = UiFactory.Box("Cerceve", content, 0f, 0f, 1320f, 800f);
            UiFactory.Sprite("Hale", frame, cfg.cardGlow, new Color(1f, 1f, 1f, 0.14f), Vector2.zero, Vector2.one, new Vector2(-50, -50), new Vector2(50, 50), sliced: true);
            UiFactory.Sprite("Govde", frame, cfg.cardFill, new Color(0.075f, 0.08f, 0.11f, 0.97f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
            UiFactory.Sprite("Kenar", frame, cfg.cardBorder, new Color(1f, 1f, 1f, 0.45f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);

            UiFactory.Title("Baslik", frame, "EVRİM TÜCCARI", 50, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -100), new Vector2(0, -30)).color = Gold;
            int hak = run.EvrimHakki;
            string alt = hak > 0 ? $"Evrim hakkı: {hak}" : $"Evrim hakkı yok   ·   sıradaki hak {EvrimKurallari.SonrakineKalan(run.Kills)} düşman sonra";
            var altYazi = UiFactory.Text("Hak", frame, alt, 24, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -145), new Vector2(0, -105), FontStyle.Normal);
            altYazi.color = hak > 0 ? Color.white : Muted;

            var kartlar = new List<(Sprite icon, string ad, string aciklama, System.Func<bool> yap)>();
            foreach (var s in EvrimKurallari.HazirSilahlar(run.Skills, run.Stats))
            {
                var id = s;
                kartlar.Add((cfg.SkillIcon(id), EvolutionInfo.Title(id), UpgradeOption.ForEvolution(id).Description, () => run.Evrimlestir(id)));
            }
            foreach (var p in EvrimKurallari.HazirPasifler(run.Stats))
            {
                var id = p;
                kartlar.Add((cfg.PassiveIcon(id), PasifEvrimInfo.Title(id), PasifEvrimInfo.Description(id), () => run.Evrimlestir(id)));
            }

            if (kartlar.Count == 0)
            {
                UiFactory.Text("Bos", frame, "Evrime hazır silah ya da pasif yok", 28, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(40, 120), new Vector2(-40, -160), FontStyle.Normal).color = Muted;
            }
            else
            {
                var liste = UiFactory.Rect("Liste", frame, Vector2.zero, Vector2.one, new Vector2(40, 120), new Vector2(-40, -165));
                const int Sutun = 3;
                const float W = 400f, H = 170f, Ara = 20f;
                for (int i = 0; i < kartlar.Count; i++)
                {
                    int c = i % Sutun, r = i / Sutun;
                    int satirda = Mathf.Min(Sutun, kartlar.Count - r * Sutun);
                    float x = (c - (satirda - 1) * 0.5f) * (W + Ara);
                    float y = -r * (H + Ara) - H * 0.5f;
                    var kart = UiFactory.Rect("Kart" + i, liste, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x - W * 0.5f, y - H * 0.5f), new Vector2(x + W * 0.5f, y + H * 0.5f));
                    UiFactory.Image("Zemin", kart, Slot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    UiFactory.Image("Serit", kart, new Color(Evo.r, Evo.g, Evo.b, 0.8f), new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(4, 0));
                    var (icon, ad, aciklama, yap) = kartlar[i];
                    if (icon) UiFactory.Sprite("Ikon", kart, icon, Color.white, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -82), new Vector2(82, -16));
                    UiFactory.Title("Ad", kart, ad, 26, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(94, -56), new Vector2(-10, -16)).color = Evo;
                    var ac = UiFactory.Text("Aciklama", kart, aciklama, 18, TextAnchor.UpperLeft, new Vector2(0, 0), new Vector2(1, 1), new Vector2(94, 56), new Vector2(-12, -60), FontStyle.Normal);
                    ac.color = Muted;
                    var b = UiFactory.Button("Evrimlestir", kart, "Evrimleştir", 22, hak > 0 ? Evo : new Color(0.35f, 0.35f, 0.4f), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-196, 10), new Vector2(-12, 50));
                    b.interactable = hak > 0;
                    b.onClick.AddListener(() =>
                    {
                        if (!yap()) return;
                        var fx = Effects.Instance;
                        var pp = run.Player.transform.position;
                        if (fx) fx.LightFlash(pp + Vector3.up * 2f, Evo, 8f, 12f, 0.6f);
                        Build();
                    });
                }
            }

            var close = UiFactory.Button("Kapat", frame, "Kapat", 26, new Color(1f, 0.54f, 0.24f), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-130, 30), new Vector2(130, 84));
            close.onClick.AddListener(() => RunManager.Instance.SetPaused(false));
        }
    }
}
