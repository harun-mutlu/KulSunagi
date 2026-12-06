using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>
    /// Oyun açılınca ana menü (Oyna, Kül Sunağı, Başarımlar, Geçmiş, Evrim Kitabı, Ayarlar, Çıkış); Oyna → mod → zorluk → kahraman.
    /// Kahraman kartının üstüne gelince arkadaki model değişir, seçince kartlar dağılır ve koşu başlar. Esc bir önceki adıma döner.
    /// </summary>
    public sealed class CharacterSelectUI
    {
        static readonly Color Gold = new Color(1f, 0.78f, 0.3f);
        static readonly Color Muted = new Color(0.66f, 0.71f, 0.8f);

        public static Color HeroColor(CharacterId id) => id switch
        {
            CharacterId.Sovalye => new Color(0.4f, 0.68f, 1f),
            CharacterId.Barbar => new Color(1f, 0.48f, 0.3f),
            CharacterId.Haydut => new Color(0.45f, 0.9f, 0.55f),
            _ => new Color(0.72f, 0.45f, 1f),
        };

        sealed class HeroCard
        {
            public CharacterId id;
            public RectTransform rt;
            public CanvasGroup group;
            public Image glow, border, flash;
            public Vector2 home;
            public float hover;
        }

        sealed class ModeCard
        {
            public RunMode mode;
            public RectTransform rt;
            public CanvasGroup group;
            public Image glow, border;
            public Vector2 home;
        }

        public static Color ModeColor(RunMode m) => m == RunMode.Sonsuz ? new Color(0.95f, 0.38f, 0.55f) : new Color(1f, 0.74f, 0.3f);

        sealed class DiffCard
        {
            public Zorluk z;
            public RectTransform rt;
            public CanvasGroup group;
            public Image glow, border;
            public GameObject kilit;
            public bool kilitli;
            public Vector2 home;
        }

        public static Color DiffColor(Zorluk z) => z switch
        {
            Zorluk.Kolay => new Color(0.45f, 0.9f, 0.55f),
            Zorluk.Zor => new Color(1f, 0.45f, 0.25f),
            Zorluk.Kabus => new Color(0.78f, 0.3f, 1f),
            _ => new Color(1f, 0.78f, 0.35f),
        };

        sealed class MenuItem
        {
            public Action act;
            public RectTransform rt;
            public CanvasGroup group;
            public Image bar;
            public Text label, left, right;
            public Vector2 home;
        }

        readonly RectTransform menuPage;
        readonly List<MenuItem> menuItems = new List<MenuItem>();
        readonly InputAction up, down;
        bool menuStage = true, menuPicking;
        int menuFocus;
        /// <summary>Ana menüden açılan paneller (GameUI bağlar).</summary>
        public Action OpenSettings, OpenShop, OpenAchievements, OpenEvrimKitabi, OpenGecmis, OpenGuncelleme;
        /// <summary>"Yeniden dene" sahneyi yeniden yükler: ana menü atlanır, doğrudan mod seçimi açılır.</summary>
        public static bool SkipMainMenu;

        readonly RectTransform diffPage;
        readonly List<DiffCard> diffCards = new List<DiffCard>();
        bool diffStage, diffPicking;
        Zorluk focusedDiff;

        readonly GameObject root;
        readonly RectTransform heroPage, modePage;
        readonly Text subtitle;
        readonly List<ModeCard> modeCards = new List<ModeCard>();
        readonly InputAction back;
        bool modeStage, modePicking;
        RunMode focusedMode;
        float firstOpen;
        readonly CanvasGroup group;
        readonly RectTransform title;
        readonly Image titleGlow;
        readonly List<HeroCard> cards = new List<HeroCard>();
        readonly InputAction[] keys = new InputAction[4];
        readonly InputAction confirm, left, right;
        readonly MonoBehaviour host;
        CharacterId focused;
        bool picking;
        float openTime;

        public bool IsOpen => root.activeSelf;
        /// <summary>Seçim ekranı arka planının (Kor Gecesi) malzemesi.</summary>
        public static Material Backdrop { get; private set; }


        public CharacterSelectUI(Transform canvas, MonoBehaviour host)
        {
            this.host = host;
            var cfg = RunManager.Instance.Config;
            var bg = UiFactory.Image("KahramanSecimi", canvas, new Color(0.02f, 0.02f, 0.04f, 0.5f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            root = bg.gameObject;
            group = root.AddComponent<CanvasGroup>();
            // Harita görünmez: seçim ekranının kendi canlı arka planı var; haritaya iniş giriş animasyonunda görülür
            var backdrop = UiFactory.Image("MenuArkaPlan", bg.transform, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            backdrop.raycastTarget = false;
            Backdrop = new Material(Resources.Load<Shader>("MenuArkaPlan"));
            backdrop.material = Backdrop;

            // Üst ve alt kararma: başlık ve kartlar okunaklı olsun, ortadaki kahraman görünsün

            title = UiFactory.Box("Baslik", bg.transform, 0f, 410f, 1400f, 200f);
            // Başlık: arkasında nefes alan kor parıltısı, üstten soluk altına, alta koyu köze inen renk geçişi,
            // koyu kontur + derin gölge; altında ortası elmaslı süs çizgisi. Hepsi aynı orta eksende.
            titleGlow = UiFactory.Sprite("Parilti", title, cfg.circleSoft, new Color(1f, 0.45f, 0.1f, 0.35f), new Vector2(0.5f, 0.4f), new Vector2(0.5f, 1f), new Vector2(-520, -40), new Vector2(520, 40));
            titleGlow.raycastTarget = false;
            var t = UiFactory.Title("Oyun", title, "KÜL SUNAĞI", 112, TextAnchor.MiddleCenter, new Vector2(0, 0.4f), Vector2.one, Vector2.zero, Vector2.zero);
            t.color = Color.white;
            t.gameObject.AddComponent<UiGradient>().Set(new Color(1f, 0.95f, 0.72f), new Color(0.96f, 0.42f, 0.08f));
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.08f, 0.02f, 0f, 0.85f);
            sh.effectDistance = new Vector2(0, -7);
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.22f, 0.06f, 0f, 0.9f);
            o.effectDistance = new Vector2(2.5f, -2.5f);
            var fadeGold = new Color(Gold.r, Gold.g, Gold.b, 0f);
            var lineL = UiFactory.Image("SusSol", title, Color.white, new Vector2(0.5f, 0.4f), new Vector2(0.5f, 0.4f), new Vector2(-300, -1), new Vector2(-22, 1));
            lineL.gameObject.AddComponent<UiGradient>().Set(fadeGold, Gold, true);
            var lineR = UiFactory.Image("SusSag", title, Color.white, new Vector2(0.5f, 0.4f), new Vector2(0.5f, 0.4f), new Vector2(22, -1), new Vector2(300, 1));
            lineR.gameObject.AddComponent<UiGradient>().Set(Gold, fadeGold, true);
            UiFactory.Title("SusElmas", title, "◆", 22, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.4f), new Vector2(0.5f, 0.4f), new Vector2(-20, -16), new Vector2(20, 16)).color = Gold;
            subtitle = UiFactory.Text("Alt", title, "", 30, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1, 0.4f), new Vector2(0, -20), new Vector2(0, -20), FontStyle.Normal);
            subtitle.color = new Color(0.9f, 0.88f, 0.95f);

            menuPage = UiFactory.Fill("AnaMenu", bg.transform);
            AddMenu("OYNA", ShowModesFromMenu);
            AddMenu("KÜL SUNAĞI", () => OpenShop?.Invoke());
            AddMenu("BAŞARIMLAR", () => OpenAchievements?.Invoke());
            AddMenu("GEÇMİŞ", () => OpenGecmis?.Invoke());
            AddMenu("EVRİM KİTABI", () => OpenEvrimKitabi?.Invoke());
            AddMenu("AYARLAR", () => OpenSettings?.Invoke());
            AddMenu("ÇIKIŞ", () => RunManager.Instance.Quit());
            Guncelleyici.Baslat();

            modePage = UiFactory.Fill("Modlar", bg.transform);
            diffPage = UiFactory.Fill("Zorluklar", bg.transform);
            for (int i = 0; i < 4; i++)
                diffCards.Add(BuildDiffCard(diffPage, cfg, (Zorluk)i, i, (i - 1.5f) * (330f + 34f), -185f, 330f, 400f));


            diffPage.gameObject.SetActive(false);
            heroPage = UiFactory.Fill("Kahramanlar", bg.transform);
            for (int i = 0; i < 2; i++)
                modeCards.Add(BuildModeCard(modePage, cfg, (RunMode)i, i, (i - 0.5f) * 600f, -200f, 560f, 470f));
            modePage.gameObject.SetActive(false);

            const float W = 330f, H = 462f, Gap = 34f;
            var heroes = CharacterInfo.All;
            for (int i = 0; i < heroes.Length; i++)
            {
                var id = heroes[i];
                float x = (i - (heroes.Length - 1) / 2f) * (W + Gap);
                cards.Add(BuildCard(heroPage, cfg, id, i, x, -238f, W, H));
            }


            for (int i = 0; i < 4; i++)
            {
                keys[i] = new InputAction(binding: $"<Keyboard>/{i + 1}");
                keys[i].AddBinding($"<Keyboard>/numpad{i + 1}");
                keys[i].Enable();
            }
            confirm = new InputAction(binding: "<Keyboard>/enter");
            confirm.AddBinding("<Keyboard>/space");
            confirm.AddBinding("<Gamepad>/buttonSouth");
            confirm.Enable();
            left = new InputAction(binding: "<Keyboard>/leftArrow");
            left.AddBinding("<Keyboard>/a");
            left.Enable();
            right = new InputAction(binding: "<Keyboard>/rightArrow");
            right.AddBinding("<Keyboard>/d");
            right.Enable();
            back = new InputAction(binding: "<Keyboard>/escape");
            back.AddBinding("<Keyboard>/backspace");
            back.AddBinding("<Gamepad>/buttonEast");
            back.Enable();
            up = new InputAction(binding: "<Keyboard>/upArrow");
            up.AddBinding("<Keyboard>/w");
            up.AddBinding("<Gamepad>/dpad/up");
            up.Enable();
            down = new InputAction(binding: "<Keyboard>/downArrow");
            down.AddBinding("<Keyboard>/s");
            down.AddBinding("<Gamepad>/dpad/down");
            down.Enable();

            focused = RunManager.LastCharacter;
            focusedMode = RunManager.LastMode;
            focusedDiff = RunManager.LastDifficulty;
            heroPage.gameObject.SetActive(false);
            openTime = firstOpen = Time.unscaledTime;
            if (SkipMainMenu)
            {
                SkipMainMenu = false;
                menuStage = false;
                menuPage.gameObject.SetActive(false);
                ShowModes();
            }
        }

        static float MenuY(int i, int n) => 40f + (n - 7) * 42f - i * 84f;

        MenuItem guncelle;

        /// <summary>Yeni sürüm bulununca menünün başına GÜNCELLE eklenir; tıklanınca indirme başlar ve güncelleme paneli açılır, satır ilerlemeyi gösterir.</summary>
        void GuncellemeSatiri()
        {
            var d = Guncelleyici.Durum;
            if (d == Guncelleyici.Hal.Bos) return;
            if (guncelle == null)
            {
                guncelle = AddMenu("GÜNCELLE", () => { Guncelleyici.Guncelle(); OpenGuncelleme?.Invoke(); });
                menuItems.Remove(guncelle);
                menuItems.Insert(0, guncelle);
                guncelle.rt.SetAsFirstSibling();
                for (int i = 0; i < menuItems.Count; i++)
                {
                    menuItems[i].home = new Vector2(0f, MenuY(i, menuItems.Count));
                    menuItems[i].rt.anchoredPosition = menuItems[i].home;
                }
                menuFocus = 0;
            }
            guncelle.label.text = d switch
            {
                Guncelleyici.Hal.Iniyor => $"İNDİRİLİYOR %{Mathf.FloorToInt(Guncelleyici.Ilerleme * 100f)}",
                Guncelleyici.Hal.Indi => "YENİDEN BAŞLAT",
                Guncelleyici.Hal.Hata => "TEKRAR DENE",
                _ => "GÜNCELLE",
            };
        }

        MenuItem AddMenu(string text, Action act)
        {
            int index = menuItems.Count;
            var m = new MenuItem { act = act };
            m.rt = UiFactory.Box("Menu_" + index, menuPage, 0f, MenuY(index, 7), 640f, 68f);
            m.home = m.rt.anchoredPosition;
            m.group = m.rt.gameObject.AddComponent<CanvasGroup>();
            // Seçili satırın arkasında yumuşak kenarlı kor parıltısı (sert dikdörtgen değil)
            m.bar = UiFactory.Sprite("Serit", m.rt, RunManager.Instance.Config.circleSoft, new Color(1f, 1f, 1f, 0f), Vector2.zero, Vector2.one, new Vector2(-60, -14), new Vector2(60, 14));
            m.bar.raycastTarget = true;
            m.label = UiFactory.Title("Ad", m.rt, text, 40, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var o = m.label.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.55f);
            o.effectDistance = new Vector2(2, -2);
            m.left = UiFactory.Title("Sol", m.rt, "◆", 24, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(-20, 0), new Vector2(20, 0));
            m.right = UiFactory.Title("Sag", m.rt, "◆", 24, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(-20, 0), new Vector2(20, 0));
            var btn = m.rt.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { if (!menuStage || menuPicking) return; menuFocus = menuItems.IndexOf(m); PickMenu(); });
            var hover = m.rt.gameObject.AddComponent<CardHover>();
            hover.Changed = h => { int i = menuItems.IndexOf(m); if (h && menuStage && !menuPicking && menuFocus != i) { menuFocus = i; GameAudio.Play("ui_hover", 0.5f, 0.04f); } };
            menuItems.Add(m);
            return m;
        }

        void UpdateMenu(float now, float udt)
        {
            GuncellemeSatiri();
            if (!menuPicking)
            {
                if (up.WasPressedThisFrame()) { menuFocus = (menuFocus + menuItems.Count - 1) % menuItems.Count; GameAudio.Play("ui_hover", 0.5f, 0.04f); }
                if (down.WasPressedThisFrame()) { menuFocus = (menuFocus + 1) % menuItems.Count; GameAudio.Play("ui_hover", 0.5f, 0.04f); }
                if (confirm.WasPressedThisFrame()) { PickMenu(); return; }
            }
            if (menuPicking) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(now * 4f);
            for (int i = 0; i < menuItems.Count; i++)
            {
                var m = menuItems[i];
                bool on = i == menuFocus;
                float k = Mathf.Clamp01((now - openTime - 0.2f - i * 0.06f) / 0.4f);
                float e = 1f - Mathf.Pow(1f - k, 3f);
                m.rt.anchoredPosition = m.home + new Vector2(0f, Mathf.Lerp(-60f, 0f, e));
                m.group.alpha = k;
                m.rt.localScale = Vector3.one * Mathf.Lerp(m.rt.localScale.x, on ? 1.06f : 1f, 1f - Mathf.Exp(-14f * udt));

                m.label.color = on ? Gold : new Color(0.86f, 0.86f, 0.9f, 0.85f);
                m.bar.color = on ? new Color(1f, 0.5f, 0.12f, 0.30f + 0.08f * pulse) : new Color(1f, 1f, 1f, 0f);
                // Elmaslar yazının iki yanında, yalnız seçili satırda
                float half = m.label.preferredWidth * 0.5f + 34f;
                ((RectTransform)m.left.transform).anchoredPosition = new Vector2(-half, 0f);
                ((RectTransform)m.right.transform).anchoredPosition = new Vector2(half, 0f);
                var dc = new Color(Gold.r, Gold.g, Gold.b, on ? 0.7f + 0.3f * pulse : 0f);
                m.left.color = dc;
                m.right.color = dc;
            }
        }

        void PickMenu()
        {
            if (menuPicking || !menuStage) return;
            var m = menuItems[menuFocus];
            GameAudio.Play("ui_confirm", 0.7f, 0f);
            m.act?.Invoke();
        }

        void ShowModesFromMenu()
        {
            menuPicking = true;
            host.StartCoroutine(MenuToModesRoutine());
        }

        IEnumerator MenuToModesRoutine()
        {
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.3f;
                for (int i = 0; i < menuItems.Count; i++)
                {
                    var m = menuItems[i];
                    m.group.alpha = 1f - k;
                    if (i != menuFocus) m.rt.anchoredPosition = m.home + new Vector2(0f, -k * k * 80f);
                }
                yield return null;
            }
            menuPicking = false;
            menuStage = false;
            menuPage.gameObject.SetActive(false);
            ShowModes();
        }

        void ShowModes()
        {
            modeStage = true;
            modePage.gameObject.SetActive(true);
            subtitle.text = "Oyun modunu seç";
            foreach (var c in modeCards) { c.group.alpha = 0f; c.rt.localScale = Vector3.one; c.rt.anchoredPosition = c.home + new Vector2(0f, -380f); }
            openTime = Time.unscaledTime;
        }

        void BackToMenu()
        {
            GameAudio.Play("ui_back", 0.7f, 0f);
            modeStage = false;
            modePage.gameObject.SetActive(false);
            menuStage = true;
            menuPage.gameObject.SetActive(true);
            subtitle.text = "";
            foreach (var m in menuItems) { m.group.alpha = 0f; m.rt.localScale = Vector3.one; }
            openTime = Time.unscaledTime - 0.15f;
        }

        public void Dispose()
        {
            foreach (var k in keys) k?.Dispose();
            confirm.Dispose(); left.Dispose(); right.Dispose(); back.Dispose(); up.Dispose(); down.Dispose();
        }

        ModeCard BuildModeCard(Transform parent, RunConfig cfg, RunMode mode, int index, float x, float y, float w, float h)
        {
            var c = new ModeCard { mode = mode };
            var col = ModeColor(mode);
            c.rt = UiFactory.Box("Mod_" + mode, parent, x, y, w, h);
            c.home = c.rt.anchoredPosition;
            c.group = c.rt.gameObject.AddComponent<CanvasGroup>();
            c.glow = UiFactory.Sprite("Hale", c.rt, cfg.cardGlow, new Color(col.r, col.g, col.b, 0f), Vector2.zero, Vector2.one, new Vector2(-46, -46), new Vector2(46, 46), sliced: true);
            var body = UiFactory.Sprite("Govde", c.rt, cfg.cardFill, new Color(0.07f, 0.075f, 0.1f, 0.97f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
            body.raycastTarget = true;
            body.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(8, 8);
            var b = body.transform;
            UiFactory.Sprite("Yikama", b, cfg.circleSoft, new Color(col.r, col.g, col.b, 0.4f), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-340, -260), new Vector2(340, 160));
            bool endless = mode == RunMode.Sonsuz;
            var name = UiFactory.Title("Ad", b, endless ? "SONSUZ" : "BÖLÜM", 58, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(10, -112), new Vector2(-10, -26));
            name.color = Color.Lerp(col, Color.white, 0.35f);
            var o = name.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.6f);
            o.effectDistance = new Vector2(2, -2);
            UiFactory.Text("Alt", b, endless ? "Süre sınırı yok. Ne kadar dayanabilirsin?" : "İki ara boss, Kemik Lordu ve en sonda Kül Ejderhası", 22, TextAnchor.MiddleCenter,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(10, -150), new Vector2(-10, -114), FontStyle.Italic).color = new Color(0.9f, 0.88f, 0.95f);
            UiFactory.Image("Cizgi", b, new Color(col.r, col.g, col.b, 0.45f), new Vector2(0.12f, 1), new Vector2(0.88f, 1), new Vector2(0, -166), new Vector2(0, -164));
            string bullets = endless
                ? "•  Düşmanlar durmadan çoğalır ve güçlenir\n•  Ara boss ile Kemik Lordu ya da Kül Ejderhası sırayla gelir\n•  Ara bosslar portal açar, bölgeler sırayla değişir\n•  Ölünce biter, rekorunu geçmeye çalış"
                : "•  Düşmanlar her 30 saniyede güçlenir\n•  İlk ara boss 5. dakikada çıkar, portalı seni yeni bölgeye götürür\n•  Her boss öldükten 5 dakika sonra sıradaki gelir\n•  Büyük bosstan önceki son dakikada yalnız elitler gelir";
            var bl = UiFactory.Text("Maddeler", b, bullets, 21, TextAnchor.UpperLeft, new Vector2(0, 0), new Vector2(1, 1), new Vector2(46, 80), new Vector2(-30, -186), FontStyle.Normal);
            bl.lineSpacing = 1.35f;
            bl.color = new Color(0.86f, 0.88f, 0.94f);
            float rec = RunManager.EndlessRecord;
            if (endless)
            {
                string foot = rec > 0f ? $"Rekorun: {ModeRules.FormatTime(rec)}" : "Henüz rekor yok";
                UiFactory.Title("Alt2", b, foot, 22, TextAnchor.MiddleCenter, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 42), new Vector2(0, 74)).color = col;
            }

            c.border = UiFactory.Sprite("Kenar", c.rt, cfg.cardBorder, new Color(col.r, col.g, col.b, 0.5f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
            var btn = c.rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = body;
            btn.onClick.AddListener(() => PickMode(mode));
            var hover = c.rt.gameObject.AddComponent<CardHover>();
            hover.Changed = h => { if (h && !modePicking && focusedMode != mode) { focusedMode = mode; GameAudio.Play("ui_hover", 0.5f, 0.04f); } };
            return c;
        }

        DiffCard BuildDiffCard(Transform parent, RunConfig cfg, Zorluk z, int index, float x, float y, float w, float h)
        {
            var c = new DiffCard { z = z };
            var col = DiffColor(z);
            c.rt = UiFactory.Box("Zorluk_" + z, parent, x, y, w, h);
            c.home = c.rt.anchoredPosition;
            c.group = c.rt.gameObject.AddComponent<CanvasGroup>();
            c.glow = UiFactory.Sprite("Hale", c.rt, cfg.cardGlow, new Color(col.r, col.g, col.b, 0f), Vector2.zero, Vector2.one, new Vector2(-46, -46), new Vector2(46, 46), sliced: true);
            var body = UiFactory.Sprite("Govde", c.rt, cfg.cardFill, new Color(0.07f, 0.075f, 0.1f, 0.97f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
            body.raycastTarget = true;
            body.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(8, 8);
            var b = body.transform;
            UiFactory.Sprite("Yikama", b, cfg.circleSoft, new Color(col.r, col.g, col.b, 0.4f), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-240, -240), new Vector2(240, 140));
            var name = UiFactory.Title("Ad", b, ZorlukKurallari.Ad(z).ToUpper(), 46, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(8, -104), new Vector2(-8, -26));
            name.color = Color.Lerp(col, Color.white, 0.3f);
            var o = name.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.6f);
            o.effectDistance = new Vector2(2, -2);
            UiFactory.Image("Cizgi", b, new Color(col.r, col.g, col.b, 0.45f), new Vector2(0.12f, 1), new Vector2(0.88f, 1), new Vector2(0, -118), new Vector2(0, -116));
            var lines = ZorlukKurallari.Aciklama(z).Split('\n');
            string bullets = string.Join("\n", lines, 0, lines.Length - 1).TrimEnd('\n');
            var bl = UiFactory.Text("Maddeler", b, bullets, 21, TextAnchor.UpperCenter, new Vector2(0, 0), new Vector2(1, 1), new Vector2(18, 110), new Vector2(-18, -140), FontStyle.Normal);
            bl.lineSpacing = 1.35f;
            bl.color = new Color(0.86f, 0.88f, 0.94f);
            UiFactory.Title("Kul", b, lines[lines.Length - 1], 30, TextAnchor.MiddleCenter, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 52), new Vector2(0, 96)).color = col;
            // Kilit: bir önceki zorlukta Bölüm bitirilince kalkar
            // Maddelerin bulunduğu orta bant örtülür; ad ve Kül çarpanı görünür kalır
            var kilit = UiFactory.Image("Kilit", b, new Color(0.055f, 0.058f, 0.08f, 1f), Vector2.zero, Vector2.one, new Vector2(0, 100), new Vector2(0, -122));
            UiFactory.Sprite("Simge", kilit.transform, UiIcons.Kilit, new Color(0.8f, 0.82f, 0.88f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-30, -78), new Vector2(30, -18));
            if (z > Zorluk.Kolay)
                UiFactory.Text("Kosul", kilit.transform, $"Bölüm modunu\n{ZorlukKurallari.Ad(z - 1)} zorlukta bitir", 21, TextAnchor.UpperCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(14, -150), new Vector2(-14, -88), FontStyle.Normal).color = new Color(0.8f, 0.82f, 0.88f);
            c.kilit = kilit.gameObject;
            c.kilit.SetActive(false);
            c.border = UiFactory.Sprite("Kenar", c.rt, cfg.cardBorder, new Color(col.r, col.g, col.b, 0.5f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
            var btn = c.rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = body;
            btn.onClick.AddListener(() => PickDiff(z));
            var hover = c.rt.gameObject.AddComponent<CardHover>();
            hover.Changed = h => { if (h && !diffPicking && focusedDiff != z) { focusedDiff = z; GameAudio.Play("ui_hover", 0.5f, 0.04f); } };
            return c;
        }

        void UpdateDiffs(float now, float udt)
        {
            if (!diffPicking)
            {
                if (back.WasPressedThisFrame()) { BackToModes(); return; }
                for (int i = 0; i < 4; i++) if (keys[i].WasPressedThisFrame()) { PickDiff((Zorluk)i); return; }
                if (left.WasPressedThisFrame()) { focusedDiff = (Zorluk)(((int)focusedDiff + 3) % 4); GameAudio.Play("ui_hover", 0.5f, 0.04f); }
                if (right.WasPressedThisFrame()) { focusedDiff = (Zorluk)(((int)focusedDiff + 1) % 4); GameAudio.Play("ui_hover", 0.5f, 0.04f); }
                if (confirm.WasPressedThisFrame()) { PickDiff(focusedDiff); return; }
            }
            for (int i = 0; i < diffCards.Count; i++)
            {
                var c = diffCards[i];
                if (diffPicking) continue;
                bool on = c.z == focusedDiff;
                float k = Mathf.Clamp01((now - openTime - 0.1f - i * 0.07f) / 0.45f);
                float e = 1f + 2.70158f * Mathf.Pow(k - 1f, 3f) + 1.70158f * Mathf.Pow(k - 1f, 2f);
                c.rt.anchoredPosition = c.home + new Vector2(0f, Mathf.LerpUnclamped(-380f, on ? 16f : 0f, e));
                c.group.alpha = Mathf.Clamp01(k * 2f);
                c.rt.localScale = Vector3.one * Mathf.Lerp(c.rt.localScale.x, on ? 1.04f : 0.97f, 1f - Mathf.Exp(-12f * udt));
                var col = c.kilitli ? new Color(0.55f, 0.56f, 0.6f) : DiffColor(c.z);
                c.glow.color = new Color(col.r, col.g, col.b, on ? (c.kilitli ? 0.25f : 0.55f + Mathf.Sin(now * 4f) * 0.12f) : 0.06f);
                c.border.color = new Color(col.r, col.g, col.b, on ? 1f : 0.4f);
            }
        }

        void PickDiff(Zorluk z)
        {
            if (diffPicking || !diffStage) return;
            if (!AchievementBook.Shared.ZorlukAcik(z)) { focusedDiff = z; GameAudio.Play("ui_back", 0.6f, 0f); return; }
            diffPicking = true;
            focusedDiff = z;
            GameAudio.Play("ui_confirm", 0.8f, 0f);
            RunManager.LastDifficulty = z;
            host.StartCoroutine(PickDiffRoutine(z));
        }

        IEnumerator PickDiffRoutine(Zorluk z)
        {
            var fx = Effects.Instance;
            if (fx) fx.Ring(RunManager.Instance.Player.transform.position + Vector3.up * 0.1f, 6f, DiffColor(z), 0.6f, 0.5f, unscaled: true);
            for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.4f;
                foreach (var c in diffCards)
                {
                    if (c.z == z) { c.rt.localScale = Vector3.one * (1.04f + Mathf.Sin(k * Mathf.PI) * 0.06f); c.group.alpha = 1f - Mathf.Clamp01((k - 0.5f) * 2f); }
                    else { c.rt.anchoredPosition = c.home + new Vector2(0f, -k * k * 420f); c.group.alpha = 1f - k; }
                }
                yield return null;
            }
            diffPicking = false;
            diffStage = false;
            diffPage.gameObject.SetActive(false);
            ShowHeroes();
        }

        void ShowHeroes()
        {
            heroPage.gameObject.SetActive(true);
            subtitle.text = $"Kahramanını seç  ·  {ModeRules.Name(RunManager.LastMode)}  ·  {ZorlukKurallari.Ad(RunManager.LastDifficulty)}";
            foreach (var c in cards) { c.group.alpha = 0f; c.rt.anchoredPosition = c.home + new Vector2(0f, -380f); }
            openTime = Time.unscaledTime;
        }

        void ShowDiffs()
        {
            diffStage = true;
            diffPage.gameObject.SetActive(true);
            subtitle.text = $"Zorluğu seç  ·  {ModeRules.Name(RunManager.LastMode)}";
            focusedDiff = AchievementBook.Shared.AcikOlan(focusedDiff);
            foreach (var c in diffCards) { c.kilitli = !AchievementBook.Shared.ZorlukAcik(c.z); c.kilit.SetActive(c.kilitli); }
            foreach (var c in diffCards) { c.group.alpha = 0f; c.rt.localScale = Vector3.one; c.rt.anchoredPosition = c.home + new Vector2(0f, -380f); }
            openTime = Time.unscaledTime;
        }

        void BackToDiffs()
        {
            GameAudio.Play("ui_back", 0.7f, 0f);
            heroPage.gameObject.SetActive(false);
            ShowDiffs();
        }

        void UpdateModes(float now, float udt)
        {
            if (!modePicking)
            {
                if (back.WasPressedThisFrame()) { BackToMenu(); return; }
                if (keys[0].WasPressedThisFrame()) { PickMode(RunMode.Bolum); return; }
                if (keys[1].WasPressedThisFrame()) { PickMode(RunMode.Sonsuz); return; }
                if (left.WasPressedThisFrame() || right.WasPressedThisFrame()) { focusedMode = focusedMode == RunMode.Bolum ? RunMode.Sonsuz : RunMode.Bolum; GameAudio.Play("ui_hover", 0.5f, 0.04f); }
                if (confirm.WasPressedThisFrame()) { PickMode(focusedMode); return; }
            }
            for (int i = 0; i < modeCards.Count; i++)
            {
                var c = modeCards[i];
                if (modePicking) continue;
                bool on = c.mode == focusedMode;
                float k = Mathf.Clamp01((now - openTime - 0.15f - i * 0.08f) / 0.45f);
                float e = 1f + 2.70158f * Mathf.Pow(k - 1f, 3f) + 1.70158f * Mathf.Pow(k - 1f, 2f);
                c.rt.anchoredPosition = c.home + new Vector2(0f, Mathf.LerpUnclamped(-380f, on ? 16f : 0f, e));
                c.group.alpha = Mathf.Clamp01(k * 2f);
                c.rt.localScale = Vector3.one * Mathf.Lerp(c.rt.localScale.x, on ? 1.04f : 0.97f, 1f - Mathf.Exp(-12f * udt));
                var col = ModeColor(c.mode);
                c.glow.color = new Color(col.r, col.g, col.b, on ? 0.55f + Mathf.Sin(now * 4f) * 0.12f : 0.06f);
                c.border.color = new Color(col.r, col.g, col.b, on ? 1f : 0.4f);
            }
        }

        void PickMode(RunMode mode)
        {
            if (modePicking || !modeStage) return;
            modePicking = true;
            focusedMode = mode;
            GameAudio.Play("ui_confirm", 0.8f, 0f);
            RunManager.LastMode = mode;
            host.StartCoroutine(PickModeRoutine(mode));
        }

        IEnumerator PickModeRoutine(RunMode mode)
        {
            var fx = Effects.Instance;
            if (fx) fx.Ring(RunManager.Instance.Player.transform.position + Vector3.up * 0.1f, 6f, ModeColor(mode), 0.6f, 0.5f, unscaled: true);
            for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.4f;
                foreach (var c in modeCards)
                {
                    if (c.mode == mode) { c.rt.localScale = Vector3.one * (1.04f + Mathf.Sin(k * Mathf.PI) * 0.06f); c.group.alpha = 1f - Mathf.Clamp01((k - 0.5f) * 2f); }
                    else { c.rt.anchoredPosition = c.home + new Vector2(0f, -k * k * 420f); c.group.alpha = 1f - k; }
                }
                yield return null;
            }
            modePicking = false;
            modeStage = false;
            modePage.gameObject.SetActive(false);
            ShowDiffs();
        }

        void BackToModes()
        {
            GameAudio.Play("ui_back", 0.7f, 0f);
            modeStage = true;
            diffStage = false;
            heroPage.gameObject.SetActive(false);
            diffPage.gameObject.SetActive(false);
            modePage.gameObject.SetActive(true);
            subtitle.text = "Oyun modunu seç";
            foreach (var c in modeCards) { c.group.alpha = 0f; c.rt.localScale = Vector3.one; }
            openTime = Time.unscaledTime;
        }

        HeroCard BuildCard(Transform parent, RunConfig cfg, CharacterId id, int index, float x, float y, float w, float h)
        {
            var c = new HeroCard { id = id };
            var col = HeroColor(id);
            c.rt = UiFactory.Box("Kart_" + id, parent, x, y, w, h);
            c.home = c.rt.anchoredPosition;
            c.group = c.rt.gameObject.AddComponent<CanvasGroup>();
            c.glow = UiFactory.Sprite("Hale", c.rt, cfg.cardGlow, new Color(col.r, col.g, col.b, 0f), Vector2.zero, Vector2.one, new Vector2(-46, -46), new Vector2(46, 46), sliced: true);
            var body = UiFactory.Sprite("Govde", c.rt, cfg.cardFill, new Color(0.07f, 0.075f, 0.1f, 0.97f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
            body.raycastTarget = true;
            body.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(8, 8);
            var b = body.transform;

            UiFactory.Sprite("Yikama", b, cfg.circleSoft, new Color(col.r, col.g, col.b, 0.45f), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-230, -300), new Vector2(230, 120));
            UiFactory.Sprite("Portre", b, cfg.Portrait(id), Color.white, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-120, -232), new Vector2(120, 8));
            var name = UiFactory.Title("Ad", b, CharacterInfo.Name(id).ToUpper(), 34, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(8, -278), new Vector2(-8, -234));
            name.color = Color.Lerp(col, Color.white, 0.55f);
            UiFactory.Text("Rol", b, CharacterInfo.Role(id), 18, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(8, -302), new Vector2(-8, -278), FontStyle.Italic).color = Muted;
            UiFactory.Image("Cizgi", b, new Color(col.r, col.g, col.b, 0.4f), new Vector2(0.15f, 1), new Vector2(0.85f, 1), new Vector2(0, -312), new Vector2(0, -310));

            var skill = CharacterInfo.StartSkill(id);
            UiFactory.Sprite("SilahIkon", b, cfg.SkillIcon(skill), Color.white, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -362), new Vector2(66, -318));
            UiFactory.Text("SilahEtiket", b, "Başlangıç silahı", 14, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(74, -340), new Vector2(-10, -320), FontStyle.Normal).color = Muted;
            UiFactory.Title("Silah", b, SkillInfo.Title(skill), 19, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(74, -366), new Vector2(-10, -338));
            var bonus = UiFactory.Text("Bonus", b, CharacterInfo.Bonus(id), 17, TextAnchor.UpperCenter, new Vector2(0, 0), new Vector2(1, 1), new Vector2(10, 30), new Vector2(-10, -372), FontStyle.Normal);
            bonus.color = new Color(0.62f, 0.95f, 0.68f);

            c.flash = UiFactory.Image("Parlama", b, Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            c.border = UiFactory.Sprite("Kenar", c.rt, cfg.cardBorder, new Color(col.r, col.g, col.b, 0.5f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);

            var btn = c.rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = body;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(() => Pick(id));
            var hover = c.rt.gameObject.AddComponent<CardHover>();
            hover.Changed = h => { c.hover = h ? 1f : 0f; if (h) Focus(id); };
            return c;
        }

        void Focus(CharacterId id)
        {
            if (picking || focused == id) return;
            focused = id;
            GameAudio.Play("ui_hover", 0.5f, 0.04f);
            RunManager.Instance.Player.SetCharacter(id);
            var fx = Effects.Instance;
            if (fx) fx.Ring(RunManager.Instance.Player.transform.position + Vector3.up * 0.1f, 3f, HeroColor(id), 0.4f, 0.5f, unscaled: true);
        }

        public void Update()
        {
            if (!IsOpen) return;
            float udt = Time.unscaledDeltaTime, now = Time.unscaledTime;
            // Menüde oyun duraklatılı (timeScale 0): arka plan gerçek saatle akar, korlar donmaz
            if (Backdrop) Backdrop.SetFloat("_T", now);
            float intro = Mathf.Clamp01((now - firstOpen) / 0.6f);

            if (!picking)
            {
                group.alpha = intro;
                title.localScale = Vector3.one * Mathf.LerpUnclamped(1.25f, 1f, 1f - Mathf.Pow(1f - intro, 3f));
                // Kor parıltısı yavaşça nefes alır
                titleGlow.color = new Color(1f, 0.45f, 0.1f, 0.28f + 0.1f * Mathf.Sin(now * 1.6f));

            }
            if (menuStage) { UpdateMenu(now, udt); return; }
            if (modeStage) { UpdateModes(now, udt); return; }

            if (diffStage) { UpdateDiffs(now, udt); return; }
            if (!picking)
            {
                if (back.WasPressedThisFrame()) { BackToDiffs(); return; }

                for (int i = 0; i < 4; i++) if (keys[i].WasPressedThisFrame() && i < cards.Count) { Pick(cards[i].id); return; }
                if (left.WasPressedThisFrame()) Focus((CharacterId)(((int)focused + 3) % 4));
                if (right.WasPressedThisFrame()) Focus((CharacterId)(((int)focused + 1) % 4));
                if (confirm.WasPressedThisFrame()) { Pick(focused); return; }
            }

            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                if (picking) continue;
                bool on = c.id == focused;
                // Kartlar sırayla aşağıdan gelir
                float k = Mathf.Clamp01((now - openTime - 0.15f - i * 0.07f) / 0.45f);
                float e = 1f + 2.70158f * Mathf.Pow(k - 1f, 3f) + 1.70158f * Mathf.Pow(k - 1f, 2f);
                c.rt.anchoredPosition = c.home + new Vector2(0f, Mathf.LerpUnclamped(-380f, on ? 18f : 0f, e));
                c.group.alpha = Mathf.Clamp01(k * 2f);
                float target = on ? 1.06f : 1f;
                c.rt.localScale = Vector3.one * Mathf.Lerp(c.rt.localScale.x, target, 1f - Mathf.Exp(-12f * udt));
                var col = HeroColor(c.id);
                c.glow.color = new Color(col.r, col.g, col.b, on ? 0.55f + Mathf.Sin(now * 4f) * 0.12f : 0.08f);
                c.border.color = new Color(col.r, col.g, col.b, on ? 1f : 0.45f);
            }
        }

        void Pick(CharacterId id)
        {
            if (picking) return;
            picking = true;
            GameAudio.Play("ui_confirm", 0.8f, 0f);
            focused = id;
            RunManager.Instance.Player.SetCharacter(id);
            host.StartCoroutine(PickRoutine(id));
        }

        IEnumerator PickRoutine(CharacterId id)
        {
            // Harita arka planın arkasında gizli: halka/kıvılcım efekti burada görünmezdi, kaldırıldı
            for (float t = 0f; t < 0.55f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.55f;
                foreach (var c in cards)
                {
                    if (c.id == id)
                    {
                        c.rt.localScale = Vector3.one * (1.06f + Mathf.Sin(k * Mathf.PI) * 0.1f);
                        c.flash.color = new Color(1f, 1f, 1f, Mathf.Sin(k * Mathf.PI) * 0.5f);
                        c.rt.anchoredPosition = c.home + new Vector2(0f, 18f + k * 60f);
                        c.group.alpha = 1f - Mathf.Clamp01((k - 0.5f) * 2f);
                    }
                    else
                    {
                        c.rt.anchoredPosition = c.home + new Vector2(0f, -k * k * 420f);
                        c.group.alpha = 1f - k;
                    }
                }
                yield return null;
            }
            // Önce koşu başlar (giriş karakteri havaya kaldırır), sonra arka plan açılır:
            // harita ilk kez karakter gökten inerken görünür
            RunManager.Instance.StartRun(id);
            for (float t = 0f; t < 0.45f; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / 0.45f;
                yield return null;
            }
            group.alpha = 1f;
            root.SetActive(false);

        }
    }
}
