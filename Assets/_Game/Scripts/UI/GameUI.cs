using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>Oyun içi arayüz: can, tecrübe, süre, animasyonlu kartlar, bantlar, boss çubuğu, duraklatma ve son ekranı.</summary>
    public sealed class GameUI : MonoBehaviour
    {
        static readonly Color Panel = new Color(0.106f, 0.129f, 0.188f, 0.98f);
        static readonly Color Accent = new Color(1f, 0.54f, 0.24f);
        static readonly Color Muted = new Color(0.66f, 0.71f, 0.8f);
        static readonly Color Gold = new Color(1f, 0.78f, 0.3f);

        sealed class Card
        {
            public RectTransform rt, shine;
            public CanvasGroup group;
            public Button button;
            public Image glow, frame, border, wash, iconBg, icon, flash, ornate, texture;
            public Image[] pips;
            public Text rarity, title, level, desc, key;
            public float hover, glowBase;
            public bool legendary;
            public Color tint;
            public int pipFrom, pipTo;
            public Vector2 home;
            public Button banish;
            public CanvasGroup banishGroup;
        }

        Button rerollButton;
        CanvasGroup rerollGroup;
        Text rightsNote;

        public static Color RarityColor(Rarity r) => r switch
        {
            Rarity.Nadir => new Color(0.35f, 0.66f, 1f),
            Rarity.Destansi => new Color(0.74f, 0.42f, 1f),
            Rarity.Efsanevi => new Color(1f, 0.76f, 0.26f),
            _ => new Color(0.72f, 0.76f, 0.84f),
        };

        Image hpFill, hpLag, xpFill, vignette, bossFill;
        /// <summary>Can çubuğu gösterilen boss ya da ara boss.</summary>
        Enemy barTarget;
        Material hpMat, xpMat;
        static readonly int FillId = Shader.PropertyToID("_Fill"), LagId = Shader.PropertyToID("_Lag");
        Image ofkeFill, ofkeIcon, ofkeBorder;
        Image dashIcon, dashBorder;
        /// <summary>Atılma hakkı bölmeleri (en fazla 3): dolu, dolmakta, boş.</summary>
        readonly Image[] dashSegs = new Image[AtilmaHaklari.EnFazla];
        readonly Image[] dashSegBgs = new Image[AtilmaHaklari.EnFazla];
        int dashSegCount = -1;
        // Yuva animasyonları: hazır olunca "pop" + dışa yayılan çerçeve parlaması
        Image dashFlash, ofkeFlash;
        float dashPopAt = -10f, ofkePopAt = -10f, ofkeBlastAt = -10f;
        bool dashWasReady = true, ofkeWasReady;
        int ofkeUsesSeen;
        const float PopTime = 0.32f, FlashTime = 0.5f;
        Text modeText, hpText, levelText, timeText, killText, bannerText, bossName, dangerText, bossTimeText, altarText, promptText;
        RectTransform bannerRt, bossBar, hud, strip;
        CanvasGroup hudGroup;
        Transform canvasRoot;
        StatsPanel stats;
        CharacterSelectUI select;
        Minimap minimap;
        SettingsPanel settings;
        KulShopPanel shop;
        AchievementsPanel achievements;
        EmegiGecenlerPaneli emegi;
        GuncellemePaneli guncelleme;
        GecmisPaneli gecmis;
        EvrimKitabi kitap;
        GirisAnimasyonu giris;
        RectTransform endAch, endHist;
        Text fpsText;
        float fpsTime;
        int fpsFrames;
        int lastDangerStep;
        // HUD metinleri yalnız değerleri değişince yeniden yazılır (her kare dize üretip canvas'ı kirletmesin)
        long hpKey = -1, stripKey = -1, xpKey = -1, timeKey = -1, modeKey = -1, killKey = -1, dangerKey = -1, altarKey = -1;
        bool eliteWarned;
        InputAction tab, etkilesim;
        TuccarPaneli tuccar;
        float hudShown;
        CanvasGroup bannerGroup, choiceGroup;
        GameObject choicePanel, pausePanel, endPanel, revivePanel;
        Text reviveLabel;
        RectTransform endDamage;
        Text choiceTitle, choiceSub, endTitle, endSummary;
        const float CardW = 340f;
        RectTransform choiceTitleRt;
        readonly List<Card> cards = new List<Card>();
        InputAction pick1, pick2, pick3, restart;
        float flash, hpLagValue = 1f;

        void Awake()
        {
            var cfg = RunManager.Instance != null ? RunManager.Instance.Config : null;
            if (cfg != null)
            {
                if (cfg.bodyFont) UiFactory.Font = cfg.bodyFont;
                if (cfg.titleFont) UiFactory.TitleFont = cfg.titleFont;
            }
            GameSettings.Load();
            GameSettings.Apply();
            BuildEventSystem();
            BuildCanvas();
            foreach (var t in new[] { timeText, levelText, bannerText, bossName, endTitle, bossTimeText }) t.font = UiFactory.TitleFont;
            minimap = new Minimap(hud, cfg);
            stats = new StatsPanel(canvasRoot);
            tuccar = new TuccarPaneli(canvasRoot, hud);
            select = new CharacterSelectUI(canvasRoot, this);
            fpsText = UiFactory.Text("Fps", canvasRoot, "", 21, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-240, -30), new Vector2(-24, -4));
            // Sağ üst köşe, öldürülen sayısının üstü; açık yeşil + siyah kontur her zeminde okunur
            fpsText.color = new Color(0.55f, 1f, 0.45f);
            var fpsOl = fpsText.gameObject.AddComponent<Outline>();
            fpsOl.effectColor = new Color(0f, 0f, 0f, 0.85f);
            fpsOl.effectDistance = new Vector2(1.5f, -1.5f);
            // Ana menü (seçim ekranının ilk sayfası) bu panelleri açar
            settings = new SettingsPanel(canvasRoot);
            shop = new KulShopPanel(canvasRoot, KulBank.Shared);
            achievements = new AchievementsPanel(canvasRoot, AchievementBook.Shared);
            emegi = new EmegiGecenlerPaneli(canvasRoot);
            settings.OpenCredits = emegi.Open;
            select.OpenSettings = settings.Open;
            select.OpenShop = shop.Open;
            select.OpenAchievements = achievements.Open;
            gecmis = new GecmisPaneli(canvasRoot);
            select.OpenGecmis = gecmis.Open;
            kitap = new EvrimKitabi(canvasRoot);
            select.OpenEvrimKitabi = kitap.Open;
            guncelleme = new GuncellemePaneli(canvasRoot);
            select.OpenGuncelleme = guncelleme.Open;
            giris = new GirisAnimasyonu(canvasRoot);
            Action duraklatmayaDon = () =>
            {
                var r = RunManager.Instance;
                if (r != null && r.IsPaused && !r.IsOver && !stats.IsOpen && !tuccar.IsOpen) pausePanel.SetActive(true);
            };
            settings.Closed += duraklatmayaDon;
            kitap.Closed += duraklatmayaDon;
            tab = Kontroller.Al(Eylem.Karakter);
            etkilesim = Kontroller.Al(Eylem.Etkilesim);
            pick1 = Key("<Keyboard>/1", "<Keyboard>/numpad1");
            pick2 = Key("<Keyboard>/2", "<Keyboard>/numpad2");
            pick3 = Key("<Keyboard>/3", "<Keyboard>/numpad3");
            restart = Key("<Keyboard>/r", "<Gamepad>/start");
        }

        void UpdateFps(float udt)
        {
            fpsText.gameObject.SetActive(GameSettings.ShowFps);
            if (!GameSettings.ShowFps) return;
            fpsTime += udt;
            fpsFrames++;
            if (fpsTime < 0.5f) return;
            fpsText.text = $"{Mathf.RoundToInt(fpsFrames / fpsTime)} FPS";
            fpsTime = 0f;
            fpsFrames = 0;
        }

        static InputAction Key(string a, string b)
        {
            var act = new InputAction(binding: a);
            act.AddBinding(b);
            act.Enable();
            return act;
        }

        void Start()
        {
            var run = RunManager.Instance;
            run.PauseBlocker = () => settings.BlocksInput || kitap.BlocksInput || emegi.BlocksInput;
            run.RevivePrompt += () =>
            {
                reviveLabel.text = DeathRules.ReviveLabel(run.RevivesLeft);
                revivePanel.SetActive(true);
                GameAudio.Play("shock", 0.6f, 0f, 0.1f, 0.6f);
            };
            run.Revived += () =>
            {
                revivePanel.SetActive(false);
                Banner("YENİDEN DOĞUŞ!", KulShopPanel.Ember, 1.6f, pulse: true);
                GameAudio.Play("altar", 1f, 0f, 0.2f, 0.8f);
            };
            run.SkillEvolved += id =>
            {
                Banner($"EVRİM!  {EvolutionInfo.Title(id)}", EvoColor, 1.8f, pulse: true);
                GameAudio.Play("altar", 1f, 0f, 0.2f, 0.7f);
                GameAudio.Play("sparkle", 0.8f, 0f);
                FollowCamera.Shake(0.35f);
            };
            run.ChoiceStarting += src => { if (src == ChoiceSource.LevelUp) { GameAudio.Play("levelup", 0.7f, 0f, 0.3f); GameAudio.Play("sparkle", 0.5f, 0.02f); } };
            run.ChoiceOpened += o => GameAudio.Play("card_open", 0.5f, 0.02f, 0.2f);
            run.ChoiceClosed += i => GameAudio.Play("ui_confirm", 0.7f, 0.02f);
            run.PlayerHit += () => GameAudio.Play("player_hurt", 0.6f, 0.1f, 0.15f, 0.8f);
            run.ShieldBlocked += () => GameAudio.Play("shield", 0.7f, 0.05f, 0.15f, 1.2f);
            AyazRuzgari.Warning += OnWind;
            Altar.TrialStarted += OnTrialStart;
            Altar.TrialEnded += OnTrialEnd;
            KayipRuh.Appeared += OnSpiritAppear;
            EvrimTuccari.Geldi += OnMerchantCame;
            EvrimTuccari.Gitti += OnMerchantLeft;
            run.EvolutionRightEarned += () => { Banner("EVRİM HAKKI KAZANDIN", EvoColor, 1.5f, pulse: true); GameAudio.Play("sparkle", 0.7f, 0f); };
            run.PassiveEvolved += id =>
            {
                Banner($"EVRİM!  {PasifEvrimInfo.Title(id)}", EvoColor, 1.8f, pulse: true);
                GameAudio.Play("altar", 1f, 0f, 0.2f, 0.7f);
                GameAudio.Play("sparkle", 0.8f, 0f);
            };
            KayipRuh.Caught += OnSpiritCaught;
            KayipRuh.Escaped += OnSpiritEscaped;
            KanAyi.Warned += OnBloodWarn;
            KanAyi.Started += OnBloodStart;
            KanAyi.Ended += OnBloodEnd;
            run.PauseChanged += p => GameAudio.Play(p ? "ui_click" : "ui_back", 0.6f, 0f);
            run.RunEnded += won => GameAudio.Play(won ? "victory" : run.NewRecord ? "record" : "defeat", 0.9f, 0f, 1f);
            if (BossDirector.Instance != null)
            {
                BossDirector.Instance.WarningStarted += () => GameAudio.Play("boss_warning", 0.9f, 0f, 2f);
                BossDirector.Instance.BossDefeated += () => { GameAudio.Play("elite_death", 1f, 0f, 0.3f, 0.6f); GameAudio.Play("sparkle", 0.7f, 0f); };
                BossDirector.Instance.MiniBossArrived += e => { GameAudio.Play("miniboss", 1f, 0f, 0.5f, 0.75f); GameAudio.Play("boss_warning", 0.5f, 0f, 2f, 1.3f); };
            }
            run.ChoiceStarting += src =>
            {
                if (stats.IsOpen) stats.Close();
                if (tuccar.IsOpen) tuccar.Close();
                var col = src == ChoiceSource.Altar ? AltarPurple : src == ChoiceSource.Silah ? SilahTuruncu : Gold;
                var fx = Effects.Instance;
                var p = run.Player.transform.position;
                if (fx)
                {
                    fx.Ring(p + Vector3.up * 0.1f, 7f, col, 0.7f, 0.5f, unscaled: true);
                    fx.Ring(p + Vector3.up * 0.12f, 4f, Color.white, 0.45f, 0.3f, unscaled: true);
                    fx.SparkCircle(p + Vector3.up * 0.5f, 1.2f, col, 36);
                    fx.LightFlash(p + Vector3.up * 2f, col, 8f, 12f, 0.6f);
                }
            };
            run.ChoiceOpened += o => StartCoroutine(OpenCards(o));
            run.ChoiceRerolled += o => { GameAudio.Play("card_open", 0.6f, 0.02f, 0.2f); StartCoroutine(SwapCards(o, -1)); };
            run.ChoiceSlotReplaced += (i, o) => { GameAudio.Play("ui_hover", 0.7f, 0.02f, 0.05f, 0.7f); StartCoroutine(SwapCards(new[] { o }, i)); };
            run.ChoiceClosed += i => { StartCoroutine(CloseCards(i)); RebuildStrip(); };
            run.PauseChanged += p =>
            {
                if (!p && stats.IsOpen) stats.Close();
                if (!p && tuccar.IsOpen) tuccar.Close();
                pausePanel.SetActive(p && !stats.IsOpen && !tuccar.IsOpen);
            };
            run.RunStarted += () =>
            {
                RebuildStrip();
                giris.Begin();
            };
            run.ShieldBlocked += () =>
            {
                var fx = Effects.Instance;
                var p = run.Player.transform.position;
                if (fx) { fx.Ring(p + Vector3.up * 1f, 3f, Gold, 0.35f, 1f); fx.Sparks(p + Vector3.up * 1.2f, Gold, 12); }
            };
            run.RunEnded += ShowEnd;
            run.PlayerHit += () => { flash = Mathf.Max(flash, 0.35f); FollowCamera.Shake(0.22f); };
            if (EnemyManager.Instance != null)
                EnemyManager.Instance.SwarmWarning += (where, count) =>
                {
                    Banner(SwarmSchedule.Uyari, new Color(1f, 0.42f, 0.3f), 2.2f, pulse: true);
                    GameAudio.Play("boss_warning", 0.55f, 0f, 1f, 1.35f);
                    FollowCamera.Shake(0.2f);
                };
            run.HeavyHit += amount => { flash = 0.75f; FollowCamera.Shake(0.55f); GameAudio.Play("player_hurt", 0.9f, 0.05f, 0.2f, 0.6f); };
            var boss = BossDirector.Instance;
            if (boss != null)
            {
                boss.WarningStarted += () => Banner($"{boss.CurrentName.ToUpper()} UYANIYOR!", boss.CurrentKind != BossKind.KemikLordu ? new Color(1f, 0.5f, 0.12f) : new Color(1f, 0.3f, 0.25f), BossDirector.WarningTime, pulse: true, acil: true);
                boss.BossArrived += () =>
                {
                    bool dragon = boss.CurrentKind != BossKind.KemikLordu;
                    bossName.text = boss.CurrentName.ToUpper();
                    bossName.color = dragon ? new Color(1f, 0.78f, 0.5f) : new Color(0.9f, 0.75f, 1f);
                    bossFill.color = dragon ? new Color(0.95f, 0.38f, 0.08f) : new Color(0.7f, 0.25f, 0.95f);
                    barTarget = boss.Boss;
                    bossBar.gameObject.SetActive(true);
                    StartCoroutine(PopIn(bossBar, 0.4f));
                };
                boss.BossDefeated += () =>
                {
                    barTarget = null;
                    bossBar.gameObject.SetActive(false);
                    eliteWarned = false; // sonsuz modda sıradaki boss için yine uyar
                    bool endless = run.Mode == RunMode.Sonsuz;
                    string fallen = boss.LastDefeatedName.ToUpper();
                    if (endless) Banner($"{fallen} DÜŞTÜ!  SIRADAKİ DAHA GÜÇLÜ", Gold, 2.5f);
                    else if (!boss.IsDefeated) Banner($"{fallen} DÜŞTÜ!  AMA YER SARSILIYOR...", Gold, 3f);
                    else Banner($"{fallen} DÜŞTÜ!", Gold, 2.5f);
                };
                boss.MiniBossArrived += e =>
                {
                    Banner($"{MiniName().ToUpper()} GELDİ!", new Color(1f, 0.6f, 0.2f), 1.8f, pulse: true);
                    // Ara bossun da can çubuğu olur (eskiden yalnız Kemik Lordu ve ejderhada vardı)
                    barTarget = e;
                    bossName.text = MiniName().ToUpper();
                    bossName.color = new Color(1f, 0.8f, 0.55f);
                    bossFill.color = new Color(0.95f, 0.5f, 0.15f);
                    bossBar.gameObject.SetActive(true);
                    StartCoroutine(PopIn(bossBar, 0.4f));
                };
            }
            var rd = RegionDirector.Instance;
            if (rd != null)
            {
                rd.PortalOpened += () => Banner($"PORTAL AÇILDI: {RegionInfo.Name(rd.NextRegion).ToUpperInvariant()}", RegionInfo.Palette(rd.NextRegion).accent, 2.2f, pulse: true);
                rd.RegionChanged += r => { eliteWarned = false; lastDangerStep = SpawnSchedule.Step(run.Elapsed); };
            }
        }

        void OnDestroy()
        {
            AyazRuzgari.Warning -= OnWind;
            Altar.TrialStarted -= OnTrialStart;
            Altar.TrialEnded -= OnTrialEnd;
            KayipRuh.Appeared -= OnSpiritAppear;
            EvrimTuccari.Geldi -= OnMerchantCame;
            EvrimTuccari.Gitti -= OnMerchantLeft;
            KayipRuh.Caught -= OnSpiritCaught;
            KayipRuh.Escaped -= OnSpiritEscaped;
            KanAyi.Warned -= OnBloodWarn;
            KanAyi.Started -= OnBloodStart;
            KanAyi.Ended -= OnBloodEnd;
            pick1.Dispose(); pick2.Dispose(); pick3.Dispose(); restart.Dispose();

            select?.Dispose();
            settings?.Dispose();
            shop?.Dispose();
            achievements?.Dispose();
            emegi?.Dispose();
            guncelleme?.Dispose();
            gecmis?.Dispose();
            kitap?.Dispose();
        }

        void Update()
        {
            var run = RunManager.Instance;
            if (run == null) return;
            BantGuncelle();
            float udt = Time.unscaledDeltaTime;
            emegi.Update();
            if (!emegi.BlocksInput) settings.Update();
            shop.Update();
            achievements.Update();
            gecmis.Update();
            kitap.Update();
            guncelleme.Update();
            giris.Update(udt);

            UpdateFps(udt);
            minimap.SetVisible(GameSettings.Minimap);
            minimap.KanAyiGuncelle(run);
            if (!settings.BlocksInput && !shop.BlocksInput && !achievements.BlocksInput && !gecmis.BlocksInput && !kitap.BlocksInput && !emegi.BlocksInput && !guncelleme.BlocksInput) select.Update();
            stats.Update();
            tuccar.Update();
            hudShown = Mathf.MoveTowards(hudShown, run.Started ? 1f : 0f, udt * 2.5f);
            hudGroup.alpha = hudShown;
            if (!run.Started || settings.BlocksInput || kitap.BlocksInput || emegi.BlocksInput) return;

            if (tab.WasPressedThisFrame() && !run.IsOver && !run.IsChoosing && !run.IntroActive)
            {
                if (stats.IsOpen) run.SetPaused(false);
                else if (!run.IsPaused) { stats.Open(); run.SetPaused(true); }
            }
            if (etkilesim.WasPressedThisFrame() && !run.IsOver && !run.IsChoosing && !run.IntroActive && !stats.IsOpen)
            {
                var tc = EvrimTuccari.Instance;
                if (tuccar.IsOpen) run.SetPaused(false);
                else if (!run.IsPaused && tc != null && tc.Yakinda) { tuccar.Open(); run.SetPaused(true); }
            }

            if (run.CanChoose)
            {
                if (pick1.WasPressedThisFrame()) run.Choose(0);
                else if (pick2.WasPressedThisFrame()) run.Choose(1);
                else if (pick3.WasPressedThisFrame()) run.Choose(2);
            }
            if (run.IsOver && restart.WasPressedThisFrame()) run.Restart();

            minimap.Update(run);

            float hp = run.PlayerHealth.Fraction;
            UiFactory.SetBar(hpFill, hp);
            hpLagValue = hp > hpLagValue ? hp : Mathf.MoveTowards(hpLagValue, hp, udt * 0.5f);
            UiFactory.SetBar(hpLag, hpLagValue);
            if (hpMat != null) { hpMat.SetFloat(FillId, hp); hpMat.SetFloat(LagId, hpLagValue); }
            int hpCur = Mathf.CeilToInt(run.PlayerHealth.Current), hpMax = Mathf.RoundToInt(run.PlayerHealth.Max);
            if (Degisti(ref hpKey, (long)hpCur << 32 | (uint)hpMax)) hpText.text = $"{hpCur} / {hpMax}";
            UiFactory.SetBar(xpFill, run.Xp.Fraction);
            if (xpMat != null) { xpMat.SetFloat(FillId, run.Xp.Fraction); xpMat.SetFloat(LagId, run.Xp.Fraction); }
            if (Degisti(ref xpKey, run.Xp.Level)) levelText.text = "Seviye " + run.Xp.Level;
            // Silah/pasif/eşya değişince şerit hemen yenilenir (kart, sandık, tüccar evrimi; eskiden bir sonraki karta kadar eski kalıyordu)
            var st = run.Stats;
            if (Degisti(ref stripKey, SeritDuzeni.Anahtar(run.Skills, st.IsEvolved, st.Levels, st.IsEvolved, run.Items.Total, run.Items.Items.Count))) RebuildStrip();
            int sec = (int)run.Elapsed;
            if (Degisti(ref timeKey, sec)) timeText.text = Format(run.Elapsed);
            var region = RegionDirector.Instance;
            if (Degisti(ref modeKey, sec * 64L + (region != null ? (int)region.Current + 1 : 0) * 8 + (int)run.Difficulty))
            {
                string mt = run.Mode == RunMode.Sonsuz
                    ? (RunManager.EndlessRecord > 0f ? $"SONSUZ  ·  rekor {Format(Mathf.Max(RunManager.EndlessRecord, run.Elapsed))}" : "SONSUZ")
                    : "BÖLÜM";
                if (region != null) mt += $"  ·  {RegionInfo.Name(region.Current)}";
                string zl = ZorlukKurallari.HudLabel(run.Difficulty);
                if (zl.Length > 0) mt += $"  ·  {zl}";
                modeText.text = mt;
            }

            var bd = BossDirector.Instance;
            if (bd != null)
            {
                if (bd.IsDefeated) bossTimeText.text = "";
                else if (bd.HasArrived || bossBar.gameObject.activeSelf) bossTimeText.text = ""; // boss çubuğu adı zaten gösteriyor
                else
                {
                    // Yalnız sıradaki karşılaşma: bir boss ölmeden sonrakinin sayacı başlamaz
                    string nth = run.Mode == RunMode.Sonsuz && bd.Defeated > 0 ? $" #{bd.Defeated + 1}" : "";
                    bool mini = !float.IsPositiveInfinity(bd.NextMiniBossTime);
                    float left = mini ? Mathf.Max(0f, bd.NextMiniBossTime - run.Elapsed) : bd.TimeUntilBoss(run.Elapsed);
                    bossTimeText.text = bd.Mini != null || (!mini && float.IsPositiveInfinity(bd.NextBossTime)) ? ""
                        : mini ? $"{MiniName()}: {Format(left)}" : $"{bd.CurrentName}{nth}: {Format(left)}";
                    bossTimeText.color = left < 30f ? Color.Lerp(new Color(1f, 0.4f, 0.35f), Color.white, Mathf.PingPong(Time.unscaledTime * 2f, 1f)) : new Color(0.85f, 0.75f, 1f);
                }
            }
            int altarsLeft = 0, altarsAll = 0;
            Altar near = null, sleeping = null;
            var pp = run.Player.transform.position;
            foreach (var a in Altar.All)
            {
                bool odul = Altar.SirayaGirer(a.type);
                if (odul) altarsAll++;
                if (a.Used) continue;
                if (odul) altarsLeft++;
                var ap = a.transform.position;
                if (!a.IsAwake && (new Vector2(ap.x - pp.x, ap.z - pp.z)).sqrMagnitude < Altar.Radius * Altar.Radius) { sleeping = a; continue; }
                if ((new Vector2(ap.x - pp.x, ap.z - pp.z)).sqrMagnitude < Altar.Radius * Altar.Radius) near = a;
            }
            if (Degisti(ref altarKey, altarsAll * 1000L + altarsLeft)) altarText.text = altarsAll > 0 ? $"Sunaklar  {altarsAll - altarsLeft} / {altarsAll}" : "";
            var trial = Altar.ActiveTrial;
            bool portalPrompt = near == null && sleeping == null && trial == null && region != null && region.PortalOpen;
            promptText.gameObject.SetActive((near != null || sleeping != null || portalPrompt || trial != null) && !run.IsChoosing);
            if (portalPrompt)
            {
                var pp2 = region.PortalPosition;
                float dist = new Vector2(pp2.x - pp.x, pp2.z - pp.z).magnitude;
                promptText.text = $"{RegionInfo.Name(region.NextRegion)} portalı açık, {Mathf.RoundToInt(dist)} m ötede";
                promptText.color = RegionInfo.Palette(region.NextRegion).accent;
            }
            if (sleeping != null && near == null)
            {
                promptText.text = $"{sleeping.Title} uyuyor, {Mathf.CeilToInt(sleeping.WakeIn)} sn sonra uyanacak";
                promptText.color = new Color(0.65f, 0.65f, 0.7f);
            }
            if (near != null)
            {
                promptText.text = $"{near.Title}: yerinde bekle, %{Mathf.RoundToInt(near.Charge * 100f)}";
                promptText.color = near.Tint;
            }
            if (trial != null)
            {
                float tl = trial.TrialTimeLeft;
                promptText.text = $"Meydan okuma: {trial.TrialRemaining} elit kaldı, {Mathf.CeilToInt(tl)} sn";
                promptText.color = tl < 8f ? Color.Lerp(new Color(1f, 0.3f, 0.25f), Color.white, Mathf.PingPong(Time.unscaledTime * 3f, 1f)) : new Color(1f, 0.45f, 0.35f);
            }
            if (Degisti(ref killKey, run.Kills)) killText.text = "Öldürülen: " + run.Kills;
            float hpMul = SpawnSchedule.HealthMultiplier(run.Elapsed);
            int step = SpawnSchedule.Step(run.Elapsed);
            float nextStep = (step + 1) * SpawnSchedule.StepLength - run.Elapsed;
            if (Degisti(ref dangerKey, Mathf.RoundToInt(hpMul * 10f) * 10000L + Mathf.CeilToInt(nextStep))) dangerText.text = $"Düşman gücü x{hpMul:0.0}  ·  artış {Mathf.CeilToInt(nextStep)} sn";
            if (step > lastDangerStep)
            {
                lastDangerStep = step;
                if (step > 0 && !run.IsChoosing) Banner($"DÜŞMANLAR GÜÇLENDİ  x{hpMul:0.0}", new Color(1f, 0.45f, 0.3f), 1.1f);
            }
            if (!eliteWarned && bd != null && !bd.HasArrived && SpawnSchedule.Phase(run.Elapsed, bd.NextBossTime, false, false) == SpawnPhase.ElitesOnly)
            {
                eliteWarned = true;
                Banner("SON DAKİKA: ARTIK SADECE ELİTLER GELİYOR", new Color(0.8f, 0.5f, 1f), 2f);
            }
            dangerText.color = Color.Lerp(new Color(1f, 0.85f, 0.6f), new Color(1f, 0.3f, 0.25f), Mathf.InverseLerp(1f, 5f, hpMul));
            // Atılma: ikon + altında hak bölmeleri (yazı yok); dolmakta olan bölme soluk dolar
            var hak = run.Atilma;
            float df = hak.Hak > 0 ? 1f : hak.DolumOrani;
            bool dashReady = hak.Hak > 0;
            LayoutDashSegs(hak.EnCok);
            for (int i = 0; i < dashSegs.Length; i++)
            {
                if (i >= hak.EnCok) continue;
                bool full = i < hak.Hak, filling = i == hak.Hak;
                UiFactory.SetBar(dashSegs[i], full ? 1f : filling ? hak.DolumOrani : 0f);
                dashSegs[i].color = full ? new Color(1f, 0.78f, 0.4f) : new Color(0.55f, 0.6f, 0.7f);
            }
            dashIcon.color = dashReady ? new Color(1f, 0.9f, 0.7f) : new Color(0.6f, 0.62f, 0.7f, 0.45f);
            if (dashBorder) dashBorder.color = dashReady ? new Color(1f, 0.6f, 0.3f, 0.85f) : new Color(0.5f, 0.5f, 0.55f, 0.5f);
            float ut = Time.unscaledTime;
            if (dashReady && !dashWasReady) dashPopAt = ut;
            if (!dashReady && dashWasReady) dashPopAt = -10f;
            dashWasReady = dashReady;
            float dashUsed = dashReady ? 0f : Mathf.Clamp01(1f - df * 6f); // kullanıldığı an ikon bir an sağa fırlar
            dashIcon.rectTransform.localScale = Vector3.one * Pop(ut - dashPopAt, 0.28f);
            dashIcon.rectTransform.anchoredPosition = new Vector2(dashUsed * 7f, 0f);
            Flash(dashFlash, ut - dashPopAt, 1.45f, new Color(1f, 0.85f, 0.55f));
            var ofke = KulOfkesi.Instance;
            if (ofke != null)
            {
                float f = ofke.Fraction;
                UiFactory.SetBar(ofkeFill, f);
                // Kül Öfkesi: ikon + altında dolan çubuk; dolunca ikon ve çerçeve nabız gibi parlar
                bool oReady = ofke.Ready;
                if (oReady && !ofkeWasReady) ofkePopAt = ut;
                ofkeWasReady = oReady;
                if (ofke.Uses != ofkeUsesSeen) { if (ofke.Uses > ofkeUsesSeen) ofkeBlastAt = ut; ofkeUsesSeen = ofke.Uses; }
                var oRt = ofkeIcon.rectTransform;
                float blast = ut - ofkeBlastAt;
                if (blast < 0.4f)
                {
                    // F'ye basıldı: ikon büyüyerek söner, sonra boş hâline döner
                    float k = blast / 0.4f;
                    oRt.localScale = Vector3.one * (1f + 0.6f * k);
                    oRt.localEulerAngles = Vector3.zero;
                    Flash(ofkeFlash, blast, 2.1f, new Color(1f, 0.7f, 0.3f));
                }
                else if (oReady)
                {
                    // Doluyken: büyük pop, ardından nabız gibi büyüyüp küçülme ve hafif sallanma
                    oRt.localScale = Vector3.one * Pop(ut - ofkePopAt, 0.45f) * (1f + 0.08f * Mathf.Sin(ut * 6f));
                    oRt.localEulerAngles = new Vector3(0f, 0f, 7f * Mathf.Sin(ut * 3.1f));
                    // Dolu kaldıkça her 1,6 sn'de bir çerçeve parlaması yayılır
                    float since = ut - ofkePopAt;
                    Flash(ofkeFlash, since < FlashTime ? since : (since - FlashTime) % 1.6f, 1.6f, new Color(1f, 0.75f, 0.35f));
                }
                else
                {
                    oRt.localScale = Vector3.one;
                    oRt.localEulerAngles = Vector3.zero;
                    Flash(ofkeFlash, 99f, 1f, Color.clear);
                }
                if (oReady)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
                    var hot = Color.Lerp(new Color(1f, 0.55f, 0.2f), new Color(1f, 0.92f, 0.6f), pulse);
                    ofkeFill.color = hot;
                    ofkeIcon.color = hot;
                    if (ofkeBorder) ofkeBorder.color = new Color(hot.r, hot.g, hot.b, 0.95f);
                }
                else
                {
                    ofkeFill.color = new Color(0.85f, 0.4f, 0.15f);
                    ofkeIcon.color = new Color(0.62f, 0.5f, 0.45f, 0.45f);
                    if (ofkeBorder) ofkeBorder.color = new Color(0.5f, 0.5f, 0.55f, 0.5f);
                }
            }

            if (bossBar.gameObject.activeSelf)
            {
                // Takip edilen boss öldüyse (ara boss) ya da havuza döndüyse çubuk kapanır
                if (barTarget == null || barTarget.index < 0 || barTarget.hp <= 0f) { barTarget = null; bossBar.gameObject.SetActive(false); }
                else UiFactory.SetBar(bossFill, Mathf.Clamp01(barTarget.hp / barTarget.maxHp));
            }

            flash = Mathf.Max(0f, flash - udt);
            vignette.color = new Color(0.9f, 0.05f, 0.05f, flash);


            float now = Time.unscaledTime;
            Shader.SetGlobalFloat(KartZamanId, now);
            foreach (var c in cards)
            {
                if (!c.rt.gameObject.activeSelf) continue;
                bool hovered = c.hover > 0f && run.CanChoose;
                if (run.CanChoose) c.rt.localScale = Vector3.one * Mathf.Lerp(c.rt.localScale.x, hovered ? 1.07f : 1f, 1f - Mathf.Exp(-14f * udt));
                // Hale: üzerine gelince güçlenir, efsanevide nabız gibi atar
                float pulse = c.legendary ? 0.25f + Mathf.Sin(now * 4f) * 0.2f : 0f;
                var gc = c.tint;
                gc.a = Mathf.Clamp01(c.glowBase + pulse + (hovered ? 0.35f : 0f));
                c.glow.color = gc;
                if (c.ornate != null) c.ornate.material.SetFloat("_Hover", hovered ? 1f : 0f);
                // Yeni kazanılacak seviye noktaları yanıp söner
                for (int p = c.pipFrom; p < c.pipTo && p < c.pips.Length; p++)
                    c.pips[p].color = Color.Lerp(c.tint, Color.white, 0.5f + Mathf.Sin(now * 8f) * 0.5f);
            }
        }

        /// <summary>Ara bossun bulunulan bölgedeki adı.</summary>
        static string MiniName() => RegionInfo.MiniBossName(RegionDirector.Instance != null ? RegionDirector.Instance.Current : RegionId.KulluOrman);

        static bool Degisti(ref long key, long value)
        {
            if (key == value) return false;
            key = value;
            return true;
        }

        static string Format(float t) => $"{(int)t / 60}:{(int)t % 60:00}";

        /// <summary>Yuva ikonu "pop": t anında büyüyüp yumuşakça geri döner (t &lt; 0 ya da süre geçtiyse 1).</summary>
        static float Pop(float t, float amount)
        {
            if (t < 0f || t > PopTime) return 1f;
            return 1f + amount * Mathf.Sin(Mathf.PI * t / PopTime) * (1f - t / PopTime * 0.4f);
        }

        /// <summary>Yuva çerçevesinin kopyası dışa doğru büyüyüp söner.</summary>
        static void Flash(Image img, float t, float maxScale, Color c)
        {
            if (img == null) return;
            if (t < 0f || t > FlashTime) { img.color = Color.clear; return; }
            float k = t / FlashTime;
            img.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, maxScale, 1f - (1f - k) * (1f - k));
            img.color = new Color(c.r, c.g, c.b, 0.9f * (1f - k));
        }

        static Image MakeFlash(RectTransform slot, RunConfig rc)
        {
            var img = rc != null && rc.cardBorder != null
                ? UiFactory.Sprite("Parlama", slot, rc.cardBorder, Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true)
                : UiFactory.Image("Parlama", slot, Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            img.raycastTarget = false;
            return img;
        }

        static string SkillLine(RunManager run)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var kv in run.Skills) sb.Append(run.SkillName(kv.Key)).Append(' ').Append(run.Stats.IsEvolved(kv.Key) ? "EVR" : kv.Value.ToString()).Append("   ");
            foreach (var kv in run.Stats.Levels) sb.Append(UpgradeOption.PassiveTitle(kv.Key)).Append(' ').Append(kv.Value).Append("   ");
            return sb.ToString();
        }

        static readonly Color AltarPurple = new Color(0.8f, 0.5f, 1f);
        static readonly Color SilahTuruncu = new Color(1f, 0.62f, 0.28f);
        static readonly Color EvoColor = new Color(1f, 0.32f, 0.5f);

        /// <summary>Sol alttaki ikon şeridi: üstte silahlar, altında pasifler (seviye rozetli), en altta eşyalar (adetli). Ayrıntılar Tab panelinde.</summary>
        void RebuildStrip()
        {
            var run = RunManager.Instance;
            if (run == null || strip == null) return;
            var cfg = run.Config;
            UiFactory.Clear(strip);
            var lay = SeritDuzeni.Varsayilan;
            float x = 0f;
            foreach (var kv in run.Skills)
            {
                bool evo = run.Stats.IsEvolved(kv.Key);
                Yuva("Silah", lay.SilahY, lay.Silah, x, cfg.SkillIcon(kv.Key), evo ? EvoColor : new Color(1f, 0.6f, 0.3f, 0.7f), SeritDuzeni.Rozet(kv.Value, evo), evo ? 13 : 17);
                x += lay.Silah + lay.Ara;
            }
            x = 0f;
            foreach (var kv in run.Stats.Levels)
            {
                bool evo = run.Stats.IsEvolved(kv.Key);
                Yuva("Pasif", lay.PasifY, lay.Pasif, x, cfg.PassiveIcon(kv.Key), evo ? EvoColor : new Color(0.55f, 0.75f, 1f, 0.7f), SeritDuzeni.Rozet(kv.Value, evo), evo ? 11 : 14);
                x += lay.Pasif + lay.Ara;
            }
            x = 0f;
            foreach (var id in run.Items.Items)
            {
                int count = run.Items.Count(id);
                Yuva("Esya", lay.EsyaY, lay.Esya, x, cfg.ItemIcon(id), RarityColor(ItemInfo.RarityOf(id)), count > 1 ? count.ToString() : null, 13);
                x += lay.Esya + lay.Ara;
            }

            void Yuva(string ad, float y, float boy, float sol, Sprite ikon, Color kenar, string rozet, int font)
            {
                var slot = UiFactory.Rect(ad, strip, Vector2.zero, Vector2.zero, new Vector2(sol, y), new Vector2(sol + boy, y + boy));
                UiFactory.Sprite("Zemin", slot, cfg.cardFill, new Color(0.05f, 0.055f, 0.08f, 0.8f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
                float pay = Mathf.Round(boy * 0.09f);
                UiFactory.Sprite("Ikon", slot, ikon, Color.white, Vector2.zero, Vector2.one, new Vector2(pay, pay), new Vector2(-pay, -pay));
                UiFactory.Sprite("Kenar", slot, cfg.cardBorder, kenar, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
                if (rozet != null) UiFactory.Title("Sv", slot, rozet, font, TextAnchor.LowerRight, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-4, 1)).color = Gold;
            }
        }

        // ---------- Animasyonlar ----------

        static IEnumerator Tween(float duration, Action<float> step)
        {
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                step(t / duration);
                yield return null;
            }
            step(1f);
        }

        static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

        static readonly Color SpiritCol = KayipRuh.Glow;
        void OnMerchantCame() => Banner("EVRİM TÜCCARI GELDİ", Color.white, 1.5f);
        void OnMerchantLeft()
        {
            if (tuccar.IsOpen) RunManager.Instance.SetPaused(false);
            Banner("EVRİM TÜCCARI GİTTİ", new Color(0.7f, 0.72f, 0.78f), 1.1f);
        }
        void OnSpiritAppear() => Banner("BİR KAYIP RUH BELİRDİ, YAKALA!", SpiritCol, 1.4f);
        void OnSpiritCaught(RuhLutfu l) => Banner($"{KayipRuhRules.Name(l).ToUpperInvariant()}: {KayipRuhRules.Description(l)}", SpiritCol, 1.6f);
        static readonly Color BloodCol = new Color(1f, 0.32f, 0.28f);
        void OnBloodWarn() => Banner($"GÖK KIZARIYOR: {KanAyiRules.Warning:0} SN SONRA KAN AYI", BloodCol, 1.6f);
        void OnBloodStart() => Banner($"KAN AYI DOĞDU: {KanAyiRules.Duration:0} SN BOYUNCA DAHA ÇOK DÜŞMAN, İKİ KAT TECRÜBE", BloodCol, 1.8f, true);
        void OnBloodEnd() => Banner("KAN AYI SÖNDÜ", new Color(0.75f, 0.6f, 0.6f), 1.1f);
        void OnSpiritEscaped() => Banner("KAYIP RUH KAÇTI", new Color(0.6f, 0.65f, 0.7f), 1.1f);
        void OnTrialStart(int n) => Banner($"MEYDAN OKUMA: {n} ELİTİ {Mathf.RoundToInt(TrialRules.TimeLimit)} SN İÇİNDE ÖLDÜR", new Color(1f, 0.4f, 0.3f), 1.8f);
        void OnTrialEnd(bool won) => Banner(won ? "MEYDAN OKUMAYI KAZANDIN, ÖDÜL İKİ KAT!" : "MEYDAN OKUMAYI KAYBETTİN", won ? new Color(1f, 0.85f, 0.4f) : new Color(0.7f, 0.7f, 0.75f), 1.6f);
        void OnWind(string where) => Banner($"AYAZ RÜZGÂRI {where.ToUpperInvariant()} ESİYOR", new Color(0.7f, 0.88f, 1f), 1.6f);

        sealed class BantYazisi
        {
            public string text; public Color color; public bool pulse;
            public override bool Equals(object o) => o is BantYazisi b && b.text == text;
            public override int GetHashCode() => text.GetHashCode();
        }

        readonly BantKuyrugu<BantYazisi> bantlar = new BantKuyrugu<BantYazisi>();
        float bantYas;

        /// <summary>Ekrana yazı: sıraya girer, her yazı en az 3 sn okunur, sonraki onun bitmesini bekler.</summary>
        void Banner(string text, Color color, float hold, bool pulse = false, bool acil = false)
        {
            if (RunManager.Instance != null && RunManager.Instance.IsOver) return;
            bantlar.Ekle(new BantYazisi { text = text, color = color, pulse = pulse }, Mathf.Max(BantKuyrugu<BantYazisi>.EnAz, hold) + BantGiris + BantCikis, acil);
        }

        const float BantGiris = 0.25f, BantCikis = 0.3f;

        /// <summary>Her kare: duraklama ve kart seçiminde süre işlemez (yazı okunmadan geçmesin).</summary>
        void BantGuncelle()
        {
            var run = RunManager.Instance;
            if (run != null && run.IsOver) { bantlar.Temizle(); bannerRt.gameObject.SetActive(false); return; }
            bool durdu = Time.timeScale <= 0f || (run != null && (run.IsChoosing || run.IsPaused));
            var b = bantlar.Ilerlet(durdu ? 0f : Time.unscaledDeltaTime);
            // Kart ekranı ve duraklamada gizli bekler (başlığın üstüne binmesin), sonra kaldığı yerden sürer
            bool goster = b != null && !durdu;
            if (bannerRt.gameObject.activeSelf != goster) bannerRt.gameObject.SetActive(goster);
            if (b == null) return;
            if (bantlar.YeniBasladi)
            {
                bannerText.text = b.text;
                bannerText.color = b.color;
                bantYas = 0f;
            }
            if (!goster) return;
            if (!durdu) bantYas += Time.unscaledDeltaTime;
            float kalan = bantlar.Kalan;
            if (bantYas < BantGiris)
            {
                float t = bantYas / BantGiris;
                bannerGroup.alpha = t;
                bannerRt.localScale = Vector3.one * Mathf.LerpUnclamped(1.25f, 1f, EaseOutBack(t));
            }
            else if (kalan < BantCikis)
            {
                float t = 1f - Mathf.Clamp01(kalan / BantCikis);
                bannerGroup.alpha = 1f - t;
                bannerRt.localScale = Vector3.one * (1f + t * 0.06f);
            }
            else
            {
                bannerGroup.alpha = 1f;
                bannerRt.localScale = Vector3.one * (b.pulse ? 1f + Mathf.Sin(bantYas * 8f) * 0.02f : 1f);
            }
        }

        static IEnumerator PopIn(RectTransform rt, float d)
        {
            yield return Tween(d, t => rt.localScale = new Vector3(Mathf.LerpUnclamped(0.2f, 1f, EaseOutBack(t)), 1f, 1f));
        }

        IEnumerator OpenCards(IReadOnlyList<UpgradeOption> options)
        {
            var run = RunManager.Instance;
            switch (run.CurrentSource)
            {
                case ChoiceSource.Altar: choiceTitle.text = "Güç Sunağı"; choiceTitle.color = AltarPurple; choiceSub.text = "Sunağın lütfu: bir kutsama seç"; break;
                case ChoiceSource.Silah: choiceTitle.text = "Silah Sunağı"; choiceTitle.color = SilahTuruncu; choiceSub.text = "Bir silah kartı seç"; break;
                case ChoiceSource.Treasure: choiceTitle.text = "Hazine!"; choiceTitle.color = Gold; choiceSub.text = options.Count > 0 && options[0].Kind == UpgradeKind.Boon ? "Eşyaların tamam: bir kutsama buldun" : "Yeni bir eşya buldun"; break;
                default: choiceTitle.text = $"Seviye {run.Xp.Level}!"; choiceTitle.color = Gold; choiceSub.text = "Bir güçlendirme seç"; break;
            }
            choicePanel.SetActive(true);
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                bool on = i < options.Count;
                c.home = new Vector2((i - (options.Count - 1) / 2f) * (CardW + 50f), -20f);
                c.rt.anchoredPosition = c.home;
                c.rt.gameObject.SetActive(on);
                c.hover = 0f;
                c.button.interactable = on;
                if (!on) continue;
                Fill(c, options[i], i);
                c.group.alpha = 0f;
                c.rt.localScale = Vector3.one;
            }
            choiceGroup.alpha = 0f;
            yield return Tween(0.18f, t => choiceGroup.alpha = t);
            StartCoroutine(Tween(0.35f, t => { choiceTitleRt.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, EaseOutBack(t)); }));
            UpdateRights();
            for (int i = 0; i < options.Count && i < cards.Count; i++)
            {
                StartCoroutine(CardIn(cards[i]));
                yield return Tween(0.08f, _ => { });
            }
        }

        /// <summary>Yeniden Seç (slot -1: hepsi) ya da Ele (yalnız o yuva): kart aşağı kayıp söner, yenisi gelir.</summary>
        IEnumerator SwapCards(IReadOnlyList<UpgradeOption> options, int slot)
        {
            var run = RunManager.Instance;
            int from = slot < 0 ? 0 : slot, to = slot < 0 ? cards.Count : slot + 1;
            busySwap++;
            UpdateRights();
            for (int i = from; i < to; i++)

            {
                var c = cards[i];
                c.button.interactable = false;
                StartCoroutine(Tween(0.16f, t => { c.rt.anchoredPosition = c.home + new Vector2(0f, -EaseOutCubic(t) * 120f); c.group.alpha = 1f - t; }));
            }
            yield return Tween(0.17f, _ => { });
            for (int i = from; i < to; i++)
            {
                var c = cards[i];
                if (slot < 0)
                {
                    // Havuz azaldıysa yeniden seçim 3'ten az kart getirebilir: kalanları gizle, ortala
                    bool on = i < options.Count;
                    c.rt.gameObject.SetActive(on);
                    c.button.interactable = false;
                    if (!on) continue;
                    c.home = new Vector2((i - (options.Count - 1) / 2f) * (CardW + 50f), -20f);
                }
                Fill(c, options[i - from], i);
                c.button.interactable = run.CanChoose;
                StartCoroutine(CardIn(c));
            }

            busySwap--;
            UpdateRights();
        }

        int busySwap;

        /// <summary>Hak bölmelerini çubuğa eşit böler (2 px ara); fazlası gizlenir.</summary>
        void LayoutDashSegs(int count)
        {
            if (count == dashSegCount) return;
            dashSegCount = count;
            const float gap = 2f;
            for (int i = 0; i < dashSegBgs.Length; i++)
            {
                var rt = dashSegBgs[i].rectTransform;
                bool on = i < count;
                rt.gameObject.SetActive(on);
                if (!on) continue;
                rt.anchorMin = new Vector2((float)i / count, 0f);
                rt.anchorMax = new Vector2((float)(i + 1) / count, 1f);
                rt.offsetMin = new Vector2(i == 0 ? 0f : gap / 2f, 0f);
                rt.offsetMax = new Vector2(i == count - 1 ? 0f : -gap / 2f, 0f);
            }
        }

        /// <summary>Çarpı / yenile düğmeleri ve hak notu: geliştirme yoksa gizli, hak yoksa sönük ve tıklanamaz.</summary>
        void UpdateRights()
        {
            var run = RunManager.Instance;
            bool levelUp = run.CurrentSource == ChoiceSource.LevelUp;
            bool showBan = levelUp && ChoiceRules.ShowButtons(run.BanishesOwned);
            bool showRe = levelUp && ChoiceRules.ShowButtons(run.RerollsShown);

            bool canRe = run.CanReroll && busySwap == 0;
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                bool heal = run.CanChoose && !run.CanBanishAt(i) && run.CanBanish;
                c.banish.gameObject.SetActive(showBan && !heal);
                c.banish.interactable = run.CanBanishAt(i) && busySwap == 0;
                c.banishGroup.alpha = run.BanishesLeft > 0 ? 1f : 0.3f;
            }
            rerollButton.gameObject.SetActive(showRe);
            rerollButton.interactable = canRe;
            rerollGroup.alpha = run.RerollsAvailable > 0 ? 1f : 0.3f;
            rightsNote.gameObject.SetActive(showBan || showRe);
            rightsNote.text = showBan && showRe ? ChoiceRules.RightsNote(run.BanishesLeft, run.RerollsAvailable)
                : showBan ? $"Eleme hakkı: {run.BanishesLeft}" : $"Yeniden seçme: {run.RerollsAvailable}";
        }

        IEnumerator CardIn(Card c)
        {
            yield return Tween(0.42f, t =>
            {
                float e = EaseOutBack(t);
                c.rt.anchoredPosition = c.home + new Vector2(0f, Mathf.LerpUnclamped(-420f, 0f, e));
                c.rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(8f, 0f, e));
                c.group.alpha = Mathf.Clamp01(t * 2.5f);
                c.icon.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(0.3f, 1f, EaseOutBack(Mathf.Clamp01(t * 1.3f)));
            });
            StartCoroutine(Shine(c));
        }

        /// <summary>Kartın üstünden çapraz ışık bandı geçer; efsanevide tekrarlanır.</summary>
        IEnumerator Shine(Card c)
        {
            do
            {
                c.shine.gameObject.SetActive(true);
                yield return Tween(0.65f, t => c.shine.anchoredPosition = new Vector2(Mathf.Lerp(-320f, 320f, EaseOutCubic(t)), 0f));
                c.shine.gameObject.SetActive(false);
                if (!c.legendary) yield break;
                for (float w = 0f; w < 1.6f && c.rt.gameObject.activeSelf; w += Time.unscaledDeltaTime) yield return null;
            } while (c.legendary && c.rt.gameObject.activeSelf && RunManager.Instance.CanChoose);
        }

        IEnumerator CloseCards(int chosen)
        {
            rerollButton.interactable = false;
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                c.button.interactable = false;
                c.banish.interactable = false;
                if (!c.rt.gameObject.activeSelf) continue;
                if (i == chosen) StartCoroutine(Tween(0.33f, t =>
                {
                    c.rt.localScale = Vector3.one * (1.06f + Mathf.Sin(t * Mathf.PI) * 0.12f);
                    c.flash.color = new Color(1f, 1f, 1f, Mathf.Sin(t * Mathf.PI) * 0.55f);
                    c.rt.anchoredPosition = c.home + new Vector2(0f, EaseOutCubic(t) * 60f);
                    c.group.alpha = 1f - Mathf.Clamp01((t - 0.55f) / 0.45f);
                }));
                else StartCoroutine(Tween(0.25f, t =>
                {
                    c.rt.anchoredPosition = c.home + new Vector2(0f, -EaseOutCubic(t) * 260f);
                    c.group.alpha = 1f - t;
                }));
            }
            yield return Tween(0.33f, t => choiceGroup.alpha = 1f - Mathf.Clamp01((t - 0.4f) / 0.6f));
            foreach (var c in cards) c.flash.color = Color.clear;
            choicePanel.SetActive(false);
        }

        void Fill(Card c, UpgradeOption o, int i)
        {
            var cfg = RunManager.Instance.Config;
            var tint = o.Kind == UpgradeKind.Heal ? new Color(0.4f, 0.92f, 0.5f) : o.Kind == UpgradeKind.Evolution ? EvoColor : RarityColor(o.Rarity);
            bool single = RunManager.Instance.CurrentSource == ChoiceSource.Treasure;
            c.tint = tint;
            c.legendary = o.Rarity == Rarity.Efsanevi && o.Kind != UpgradeKind.Heal;
            c.glowBase = o.Rarity switch { Rarity.Efsanevi => 0.34f, Rarity.Destansi => 0.24f, Rarity.Nadir => 0.16f, _ => 0.06f };
            c.border.color = tint;
            int tier = o.Kind == UpgradeKind.Evolution ? 3 : o.Kind == UpgradeKind.Heal ? 0 : o.Rarity switch { Rarity.Efsanevi => 3, Rarity.Destansi => 2, Rarity.Nadir => 1, _ => 0 };
            foreach (var img in new[] { c.ornate, c.texture })
            {
                if (img == null) continue;
                img.material.SetColor("_Tint", tint);
                img.material.SetFloat("_Tier", tier);
            }
            c.wash.color = new Color(tint.r, tint.g, tint.b, 0.16f);
            c.iconBg.color = new Color(tint.r, tint.g, tint.b, c.texture != null ? 0.14f : 0.3f);

            string kind = o.Kind switch
            {
                UpgradeKind.Skill => o.CurrentLevel == 0 ? "YENİ SİLAH" : "SİLAH",
                UpgradeKind.Heal => "İKSİR",
                UpgradeKind.Evolution => "SİLAH EVRİMİ",
                UpgradeKind.Item => "EŞYA",
                UpgradeKind.Boon => "KUTSAMA",
                _ => "PASİF",
            };
            c.rarity.text = o.Kind == UpgradeKind.Heal || o.Kind == UpgradeKind.Evolution ? kind : $"{RarityInfo.Name(o.Rarity)}  ·  {kind}";
            c.rarity.color = tint;

            Sprite icon = o.Kind switch
            {
                UpgradeKind.Skill or UpgradeKind.Evolution => cfg.skillIcons != null && (int)o.Skill < cfg.skillIcons.Length ? cfg.skillIcons[(int)o.Skill] : null,
                UpgradeKind.Passive => cfg.passiveIcons != null && (int)o.Passive < cfg.passiveIcons.Length ? cfg.passiveIcons[(int)o.Passive] : null,
                UpgradeKind.Item => cfg.ItemIcon(o.Item),
                UpgradeKind.Boon => o.Boon == BoonId.Atilma ? UiIcons.Dash : cfg.BoonIcon(o.Boon),
                _ => cfg.healIcon,
            };
            c.icon.sprite = icon;
            c.icon.enabled = icon != null;
            c.icon.preserveAspect = true;

            c.title.text = o.Title;
            c.desc.text = o.Description;
            c.key.text = single ? "[ 1 ]  Al" : $"[ {i + 1} ]";

            // Seviye noktaları: dolu (mevcut), yanıp sönen (kazanılacak), boş
            int max = o.Kind == UpgradeKind.Skill ? SkillInfo.MaxLevel : o.Kind == UpgradeKind.Passive ? PlayerStats.PassiveMaxLevel : 0;
            int target = o.Kind == UpgradeKind.Skill ? o.TargetLevel : o.CurrentLevel + 1;
            c.pipFrom = o.CurrentLevel;
            c.pipTo = target;
            float spacing = 26f, startX = -(max - 1) * spacing / 2f;
            for (int p = 0; p < c.pips.Length; p++)
            {
                bool on = p < max;
                c.pips[p].gameObject.SetActive(on);
                if (!on) continue;
                c.pips[p].rectTransform.anchoredPosition = new Vector2(startX + p * spacing, 0f);
                c.pips[p].color = p < o.CurrentLevel ? new Color(1f, 1f, 1f, 0.9f) : new Color(1f, 1f, 1f, 0.14f);
            }
            c.level.text = o.Kind switch
            {
                UpgradeKind.Heal => "Tek kullanımlık",
                UpgradeKind.Item => o.CurrentLevel == 0 ? "Yeni eşya!" : $"Elinde {o.CurrentLevel} tane var, üst üste biner",
                UpgradeKind.Boon => "Kalıcı, sınırı yok",
                UpgradeKind.Evolution => $"{SkillInfo.Title(o.Skill)} evrimleşir",
                _ => o.CurrentLevel == 0 ? "Yeni!" : $"Seviye {o.CurrentLevel} → {target}",
            };
            c.level.color = new Color(0.75f, 0.78f, 0.86f);
        }


        void ShowEnd(bool won)
        {
            var run = RunManager.Instance;
            if (stats.IsOpen) stats.Close();
            if (tuccar.IsOpen) tuccar.Close();
            pausePanel.SetActive(false);
            bantlar.Temizle();
            bannerRt.gameObject.SetActive(false);
            bool endless = run.Mode == RunMode.Sonsuz;
            endTitle.text = won ? "ZAFER!" : endless ? (run.NewRecord ? "YENİ REKOR!" : "Öldün") : "Öldün";
            endTitle.color = won || run.NewRecord ? Gold : new Color(1f, 0.45f, 0.45f);
            var bdEnd = BossDirector.Instance;
            string head = won ? (bdEnd != null ? $"{bdEnd.LastDefeatedName} yenildi!" : "Zafer!") : bdEnd != null && bdEnd.HasArrived ? $"{bdEnd.CurrentName} seni alt etti." : "Kül seni yuttu.";
            if (endless)
            {
                int bosses = BossDirector.Instance != null ? BossDirector.Instance.Defeated : 0;
                head = $"Sonsuz modda {Format(run.Elapsed)} dayandın, {bosses} boss yendin\n" +
                       (run.NewRecord ? "Yeni rekor!" : $"Rekor: {Format(RunManager.EndlessRecord)}");
            }
            endSummary.text = $"{head}\n{CharacterInfo.Name(run.Character)}  ·  Süre {Format(run.Elapsed)}  ·  Seviye {run.Xp.Level}  ·  {run.Kills} düşman  ·  {run.Items.Total} eşya  ·  <color=#FF9A48>+{run.KulEarned} Kül</color>";
            BuildDamageTable(run);
            BuildEndAchievements(run);
            BuildEndHistory(run);

            endPanel.SetActive(true);
            var rt = (RectTransform)endTitle.transform;
            StartCoroutine(Tween(0.5f, t => rt.localScale = Vector3.one * Mathf.LerpUnclamped(2f, 1f, EaseOutBack(t))));
        }

        /// <summary>
        /// Solda "Son oyunlar": bu oyun, aynı moddaki en iyi oyun (★) ve önceki 3 oyun.
        /// Süre ve seviye kazanılanda yeşil, ölünende kırmızı.
        /// </summary>
        void BuildEndHistory(RunManager run)
        {
            UiFactory.Clear(endHist);
            var bu = run.SonKayit;
            var l = KosuGecmisi.Yukle();
            if (l.Count == 0 || l[0].zaman != bu.zaman) KosuGecmisi.Ekle(l, bu); // bot koşusu kayda yazılmaz ama burada görünür
            int best = KosuGecmisi.EnIyi(l, bu.mod);
            var satirlar = new List<(string sol, GecmisKaydi k, bool vurgu, bool yildiz)>();
            satirlar.Add(((best == 0 ? "★ " : "") + "Bu oyun · " + CharacterInfo.Name(bu.kahraman), bu, true, best == 0));
            if (best > 0) satirlar.Add(("★ En iyi · " + CharacterInfo.Name(l[best].kahraman), l[best], false, true));
            var simdi = System.DateTime.Now;
            for (int i = 1; i < l.Count && i <= 3; i++)
                satirlar.Add((KosuGecmisi.GoreliGun(simdi, l[i].Tarih) + " · " + CharacterInfo.Name(l[i].kahraman), l[i], false, false));

            float h = 46f + satirlar.Count * 32f + 8f;
            var kutu = UiFactory.Image("Kutu", endHist, new Color(0.08f, 0.063f, 0.047f, 0.82f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -h), Vector2.zero);
            var cc = new Color(0.54f, 0.44f, 0.27f, 0.9f); // ince altın çerçeve
            UiFactory.Image("CerUst", kutu.transform, cc, new Vector2(0, 1), Vector2.one, new Vector2(0, -2), Vector2.zero);
            UiFactory.Image("CerAlt", kutu.transform, cc, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 2));
            UiFactory.Image("CerSol", kutu.transform, cc, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(2, 0));
            UiFactory.Image("CerSag", kutu.transform, cc, new Vector2(1, 0), Vector2.one, new Vector2(-2, 0), Vector2.zero);
            UiFactory.Title("Baslik", kutu.transform, "Son oyunlar", 22, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -40), new Vector2(0, -6)).color = new Color(0.85f, 0.7f, 0.42f);
            float y = -46f;
            foreach (var s in satirlar)
            {
                var row = UiFactory.Rect("Satir", kutu.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(8, y - 30), new Vector2(-8, y));
                if (s.vurgu) UiFactory.Image("Vurgu", row, new Color(1f, 0.85f, 0.6f, 0.09f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var sol = UiFactory.Text("Sol", row, s.sol, 18, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-120, 0), FontStyle.Normal);
                sol.color = s.vurgu ? Color.white : s.yildiz ? Gold : new Color(0.67f, 0.67f, 0.73f);
                sol.horizontalOverflow = HorizontalWrapMode.Overflow;
                var sag = UiFactory.Text("Sag", row, KosuGecmisi.SureSeviye(s.k), 18, TextAnchor.MiddleRight, new Vector2(1, 0), Vector2.one, new Vector2(-130, 0), new Vector2(-6, 0), FontStyle.Normal);
                sag.color = s.k.kazandi ? GecmisPaneli.Yesil : GecmisPaneli.Kirmizi;
                y -= 32f;
            }
        }

        /// <summary>Bitiş ekranında silah başına verilen hasar: en çoktan aza, çubuk ve yüzde ile.</summary>
        /// <summary>Bu koşuda açılan başarımlar sağ sütunda; varsa hasar tablosu sola kayar.</summary>
        void BuildEndAchievements(RunManager run)
        {
            UiFactory.Clear(endAch);
            var list = run.NewAchievements;
            bool any = list.Count > 0;
            // Solda "Son oyunlar" penceresi var; başarım varsa hasar tablosu ortaya, başarımlar sağa
            endDamage.offsetMin = new Vector2(any ? -490 : -400, -175);
            endDamage.offsetMax = new Vector2(any ? 310 : 400, 125);
            endAch.offsetMin = new Vector2(350, -175);
            endAch.offsetMax = new Vector2(730, 125);
            endAch.gameObject.SetActive(any);
            if (!any) return;
            var head = UiFactory.Text("Baslik", endAch, $"Yeni başarım  ·  +{run.AchievementKul} Kül", 22, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -36), Vector2.zero, FontStyle.Normal);
            head.color = AchievementsPanel.Gold;
            const int shown = 5;
            float y = -50f;
            for (int i = 0; i < list.Count && i < shown; i++)
            {
                var a = list[i];
                var row = UiFactory.Image("Satir", endAch, new Color(1f, 0.78f, 0.3f, 0.08f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y - 42), new Vector2(0, y));
                UiFactory.Image("Serit", row.transform, AchievementsPanel.Gold, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(3, 0));
                UiFactory.Text("Ad", row.transform, AchievementInfo.Title(a), 20, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(14, 0), new Vector2(-90, 0)).color = Color.white;
                UiFactory.Text("Odul", row.transform, $"+{AchievementInfo.Reward(a)}", 20, TextAnchor.MiddleRight, new Vector2(1, 0), Vector2.one, new Vector2(-90, 0), new Vector2(-10, 0)).color = KulShopPanel.Ember;
                y -= 48f;
            }
            if (list.Count > shown)
                UiFactory.Text("Daha", endAch, $"+{list.Count - shown} başarım daha", 18, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y - 26), new Vector2(0, y), FontStyle.Normal).color = Muted;
        }

        void BuildDamageTable(RunManager run)
        {
            UiFactory.Clear(endDamage);
            var cfg = run.Config;
            var list = new List<SkillId>(run.Skills.Keys);
            list.Sort((a, b) => run.DamageOf(b).CompareTo(run.DamageOf(a)));
            float total = 0f, best = 1f;
            foreach (var id in list) { total += run.DamageOf(id); best = Mathf.Max(best, run.DamageOf(id)); }
            var head = UiFactory.Text("Baslik", endDamage, $"Verilen hasar  ·  {Short(total)}", 22, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -36), Vector2.zero, FontStyle.Normal);
            head.color = Gold;
            // En fazla 5 satır görünür, fazlası tekerlekle kaydırılır (6+ silahta düğmelerin üstüne taşıyordu)
            var alan = UiFactory.Rect("Liste", endDamage, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -50f - HasarListesiBoyu), new Vector2(0, -50f));
            var inner = list.Count > HasarSatiri ? UiFactory.Kaydirilir(alan) : alan;
            float y = 0f;
            foreach (var id in list)
            {
                float d = run.DamageOf(id);
                bool evo = run.Stats.IsEvolved(id);
                var row = UiFactory.Rect("Satir", inner, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y - 40), new Vector2(0, y));
                UiFactory.Sprite("Ikon", row, cfg.SkillIcon(id), Color.white, Vector2.zero, Vector2.zero, new Vector2(0, 2), new Vector2(36, 38));
                var name = UiFactory.Text("Ad", row, $"{run.SkillName(id)}  {(evo ? "EVR" : run.LevelOf(id).ToString())}", 20, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(0, 1), new Vector2(46, 0), new Vector2(300, 0), FontStyle.Normal);
                name.color = evo ? EvoColor : Color.white;
                UiFactory.Image("Zemin", row, new Color(1f, 1f, 1f, 0.08f), Vector2.zero, Vector2.zero, new Vector2(310, 12), new Vector2(620, 28));
                float w = 310f * Mathf.Clamp01(d / best);
                if (w > 1f) UiFactory.Image("Dolgu", row, evo ? EvoColor : new Color(1f, 0.6f, 0.3f, 0.9f), Vector2.zero, Vector2.zero, new Vector2(310, 12), new Vector2(310 + w, 28));
                int pct = total > 0f ? Mathf.RoundToInt(d / total * 100f) : 0;
                var val = UiFactory.Text("Deger", row, $"{Short(d)}  ·  %{pct}", 20, TextAnchor.MiddleRight, new Vector2(1, 0), Vector2.one, new Vector2(-170, 0), Vector2.zero, FontStyle.Normal);
                val.color = Muted;
                y -= SatirAraligi;
            }
            if (inner != alan) UiFactory.Boy(inner, y + 10f);
        }

        /// <summary>Bitiş ekranındaki hasar listesinde aynı anda görünen satır sayısı ve satır aralığı.</summary>
        public const int HasarSatiri = 5;
        public const float SatirAraligi = 44f;
        public const float HasarListesiBoyu = HasarSatiri * SatirAraligi;

        /// <summary>12.345 → "12.3K", 1.234.567 → "1.2M".</summary>
        public static string Short(float v)
        {
            if (v >= 1e6f) return (v / 1e6f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "M";
            if (v >= 1e4f) return (v / 1e3f).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "K";
            if (v >= 1e3f) return (v / 1e3f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "K";
            return Mathf.RoundToInt(v).ToString();
        }

        // ---------- Kurulum ----------

        static void BuildEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(es);
        }

        void BuildCanvas()
        {
            var canvasGo = new GameObject("Arayuz", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f; // geniş ekranda yükseklik sabit: alt/üst taşmaz
            var canvas0 = canvasGo.transform;
            canvasRoot = canvas0;
            vignette = UiFactory.Image("HasarFlas", canvas0, new Color(1, 0, 0, 0), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hud = UiFactory.Fill("Hud", canvas0);
            hudGroup = hud.gameObject.AddComponent<CanvasGroup>();
            hudGroup.blocksRaycasts = false;
            hudGroup.alpha = 0f;
            var root = (Transform)hud;

            var xpBg = UiFactory.Image("XpZemin", root, new Color(0, 0, 0, 0.55f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -14), Vector2.zero);
            xpFill = UiFactory.Image("XpDolgu", xpBg.transform, new Color(0.3f, 0.82f, 0.95f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            // Tecrübe: ekranın üst kenarı boyunca ince çubuk, altta metal çizgi
            xpMat = HudCubugu(xpBg, 1920f, 14f, 0f, 2f, new Color(0.3f, 0.82f, 0.95f), new Color(0.75f, 0.95f, 1f, 0.5f), new Color(0.45f, 0.5f, 0.58f), 0f);
            levelText = UiFactory.Text("Seviye", root, "Seviye 1", 22, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-200, -50), new Vector2(200, -18));

            var hpBg = UiFactory.Image("CanZemin", root, new Color(0, 0, 0, 0.6f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -66), new Vector2(404, -34));
            hpLag = UiFactory.Image("CanGecikme", hpBg.transform, new Color(1f, 0.85f, 0.75f, 0.9f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hpFill = UiFactory.Image("CanDolgu", hpBg.transform, new Color(0.9f, 0.25f, 0.28f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hpMat = HudCubugu(hpBg, 380f, 32f, 9f, 3f, new Color(0.88f, 0.16f, 0.14f), new Color(1f, 0.58f, 0.42f, 0.8f), new Color(0.66f, 0.6f, 0.52f), 0.3f);
            // Sayılar çubuğun içinde (çubuk shader'la çiziliyorsa), değilse altında
            hpText = hpMat != null
                ? UiFactory.Text("CanYazi", hpBg.transform, "100 / 100", 17, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0, 1), new Vector2(0, 1))
                : UiFactory.Text("CanYazi", root, "100 / 100", 18, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -98), new Vector2(404, -68));

            modeText = UiFactory.Text("Mod", root, "", 16, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(0, 1), hpMat != null ? new Vector2(26, -96) : new Vector2(26, -122), hpMat != null ? new Vector2(500, -72) : new Vector2(500, -100), FontStyle.Normal);
            modeText.color = new Color(0.8f, 0.72f, 0.95f);
            timeText = UiFactory.Text("Sure", root, "0:00", 40, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-250, -110), new Vector2(250, -48));
            killText = UiFactory.Text("Olum", root, "Öldürülen: 0", 22, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-400, -64), new Vector2(-24, -30));
            dangerText = UiFactory.Text("Tehlike", root, "Düşman gücü x1.0", 20, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-400, -94), new Vector2(-24, -64));
            // Atılma yuvası: sağ altta kare ikon, hemen altında bekleme çubuğu
            var rc = RunManager.Instance != null ? RunManager.Instance.Config : null;
            var dashSlot = UiFactory.Rect("Atilma", root, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-94, 34), new Vector2(-24, 104));
            if (rc != null && rc.cardFill != null)
                UiFactory.Sprite("Zemin", dashSlot, rc.cardFill, new Color(0.05f, 0.055f, 0.08f, 0.8f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
            else
                UiFactory.Image("Zemin", dashSlot, new Color(0.05f, 0.055f, 0.08f, 0.8f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dashIcon = UiFactory.Sprite("Ikon", dashSlot, UiIcons.Dash, Color.white, Vector2.zero, Vector2.one, new Vector2(9, 9), new Vector2(-9, -9));
            if (rc != null && rc.cardBorder != null)
                dashBorder = UiFactory.Sprite("Kenar", dashSlot, rc.cardBorder, new Color(1f, 0.6f, 0.3f, 0.85f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
            var dashBar = UiFactory.Rect("AtilmaHaklari", root, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-94, 18), new Vector2(-24, 24));
            for (int i = 0; i < dashSegs.Length; i++)
            {
                dashSegBgs[i] = UiFactory.Image("HakZemin" + i, dashBar, new Color(0, 0, 0, 0.6f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                dashSegs[i] = UiFactory.Image("HakDolgu", dashSegBgs[i].transform, new Color(1f, 0.78f, 0.4f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }
            // Kül Öfkesi yuvası: atılmanın üstünde, silah yuvalarıyla aynı boyda (70)
            var ofkeSlot = UiFactory.Rect("Ofke", root, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-94, 132), new Vector2(-24, 202));
            if (rc != null && rc.cardFill != null)
                UiFactory.Sprite("Zemin", ofkeSlot, rc.cardFill, new Color(0.05f, 0.055f, 0.08f, 0.8f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
            else
                UiFactory.Image("Zemin", ofkeSlot, new Color(0.05f, 0.055f, 0.08f, 0.8f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            ofkeIcon = UiFactory.Sprite("Ikon", ofkeSlot, UiIcons.Ofke, Color.white, Vector2.zero, Vector2.one, new Vector2(7, 7), new Vector2(-7, -7));
            if (rc != null && rc.cardBorder != null)
                ofkeBorder = UiFactory.Sprite("Kenar", ofkeSlot, rc.cardBorder, new Color(0.5f, 0.5f, 0.55f, 0.5f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
            var ofkeBg = UiFactory.Image("OfkeZemin", root, new Color(0, 0, 0, 0.6f), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-94, 116), new Vector2(-24, 122));
            ofkeFill = UiFactory.Image("OfkeDolgu", ofkeBg.transform, new Color(0.85f, 0.4f, 0.15f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UiFactory.SetBar(ofkeFill, 0f);
            dashFlash = MakeFlash(dashSlot, rc);
            ofkeFlash = MakeFlash(ofkeSlot, rc);



            strip = UiFactory.Rect("Serit", root, Vector2.zero, Vector2.zero, new Vector2(24, 20), new Vector2(900, 180));
            bossTimeText = UiFactory.Text("BossSuresi", root, "", 24, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-600, -146), new Vector2(600, -110));
            altarText = UiFactory.Text("Sunaklar", root, "", 20, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-400, -124), new Vector2(-24, -94));
            altarText.color = new Color(0.85f, 0.65f, 1f);
            promptText = UiFactory.Text("SunakIstemi", root, "", 28, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-500, 170), new Vector2(500, 214));
            promptText.gameObject.SetActive(false);


            // Boss çubuğu
            bossBar = UiFactory.Rect("BossCubugu", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-420, -176), new Vector2(420, -150));
            var bossBg = UiFactory.Image("Zemin", bossBar, new Color(0, 0, 0, 0.7f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bossFill = UiFactory.Image("Dolgu", bossBg.transform, new Color(0.7f, 0.25f, 0.95f), Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3));
            bossName = UiFactory.Text("Ad", bossBar, "KEMİK LORDU", 22, TextAnchor.LowerCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 2), new Vector2(0, 34));
            bossName.color = new Color(0.9f, 0.75f, 1f);
            bossBar.gameObject.SetActive(false);

            root = canvas0;
            // Bant (seviye atlama, boss uyarısı)
            bannerRt = UiFactory.Rect("Bant", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-620, 200), new Vector2(620, 270));
            bannerGroup = bannerRt.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.blocksRaycasts = false;
            bannerText = UiFactory.Text("Yazi", bannerRt, "", 34, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bannerText.resizeTextForBestFit = true;
            bannerText.resizeTextMinSize = 20;
            bannerText.resizeTextMaxSize = 34;
            var bo = bannerText.gameObject.AddComponent<Outline>();
            bo.effectColor = new Color(0, 0, 0, 0.8f);
            bo.effectDistance = new Vector2(2, -2);
            bannerRt.gameObject.SetActive(false);

            BuildChoicePanel(root);
            BuildPausePanel(root);
            BuildRevivePanel(root);
            BuildEndPanel(root);
        }

        static readonly int KartZamanId = Shader.PropertyToID("_KartZaman");

        /// <summary>Zemin görüntüsünü HudCubuk malzemesiyle çizilen tek parça çubuğa çevirir (eski dolgu görüntüleri gizlenir). Gölgelendirici yoksa null.</summary>
        static Material HudCubugu(Image bg, float w, float h, float radius, float border, Color fill, Color lag, Color frame, float low)
        {
            var sh = Resources.Load<Shader>("HudCubuk");
            if (sh == null) return null;
            var m = new Material(sh) { name = "HudCubuk_" + bg.name };
            m.SetColor("_FillColor", fill);
            m.SetColor("_LagColor", lag);
            m.SetColor("_FrameColor", frame);
            m.SetVector("_Size", new Vector4(w, h, 0f, 0f));
            m.SetFloat("_Radius", radius);
            m.SetFloat("_Border", border);
            m.SetFloat("_Low", low);
            bg.color = Color.white;
            bg.material = m;
            foreach (var child in bg.GetComponentsInChildren<Image>(true))
                if (child != bg) child.enabled = false;
            return m;
        }

        /// <summary>Panel içeriğinin arkasına kartlarla aynı dilde levha koyar: dumanlı gövde + süslü metal çerçeve.
        /// En arkaya (karartmanın hemen önüne) yerleşir. Gölgelendirici yoksa hiçbir şey yapmaz.</summary>
        static void SusluLevha(Transform panel, Vector2 min, Vector2 max, Color tint, int tier)
        {
            var c = new Vector2(0.5f, 0.5f);
            var rt = UiFactory.Rect("Levha", panel, c, c, min, max);
            rt.SetAsFirstSibling();
            float w = max.x - min.x, h = max.y - min.y;
            var govde = KartMalzemesi("LevhaGovde", rt, 1f, w, h);
            var cerceve = KartMalzemesi("LevhaCerceve", rt, 0f, w, h);
            if (govde == null || cerceve == null) { UnityEngine.Object.Destroy(rt.gameObject); return; }
            foreach (var img in new[] { govde, cerceve })
            {
                img.material.SetColor("_Tint", tint);
                img.material.SetFloat("_Tier", tier);
                img.material.SetFloat("_Layout", 0f);   // düz levha: madalyon/kurdele yok
            }
        }

        /// <summary>Kart çerçevesi (mod 0) ya da gövde dokusu (mod 1) için kendi malzemeli, dokusuz görüntü. Gölgelendirici yoksa null.</summary>
        static Image KartMalzemesi(string name, Transform parent, float mode, float w, float h)
        {
            var sh = Resources.Load<Shader>("KartCerceve");
            if (sh == null) return null;
            var img = UiFactory.Image(name, parent, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            img.raycastTarget = false;
            var m = new Material(sh) { name = name };
            m.SetFloat("_Mode", mode);
            m.SetVector("_Size", new Vector4(w, h, 0f, 0f));
            img.material = m;
            return img;
        }

        void BuildChoicePanel(Transform root)
        {
            var cfg = RunManager.Instance.Config;
            var bg = UiFactory.Image("KartPaneli", root, new Color(0.02f, 0.025f, 0.05f, 0.82f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            choicePanel = bg.gameObject;
            choiceGroup = choicePanel.AddComponent<CanvasGroup>();
            choiceTitle = UiFactory.Title("Baslik", bg.transform, "Seviye atladın!", 52, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-600, 280), new Vector2(600, 370));
            choiceTitle.color = Gold;
            choiceTitleRt = choiceTitle.rectTransform;
            choiceSub = UiFactory.Text("Alt", bg.transform, "Bir güçlendirme seç", 24, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-600, 245), new Vector2(600, 280), FontStyle.Normal);
            choiceSub.color = Muted;

            const float W = CardW, H = 470f;
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * (W + 50f);
                var rt = UiFactory.Rect("Kart" + (i + 1), bg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x - W / 2, -H / 2 - 20), new Vector2(x + W / 2, H / 2 - 20));
                var c = new Card { rt = rt, group = rt.gameObject.AddComponent<CanvasGroup>(), home = rt.anchoredPosition, pips = new Image[6] };

                // Dış hale (kartın dışına taşar)
                c.glow = UiFactory.Image("Hale", rt, Color.clear, Vector2.zero, Vector2.one, new Vector2(-46, -46), new Vector2(46, 46));
                c.glow.sprite = cfg.cardGlow;
                c.glow.type = Image.Type.Sliced;

                // Gövde: koyu dolgu + ışık bandı için maske
                c.frame = UiFactory.Image("Govde", rt, new Color(0.075f, 0.08f, 0.11f, 0.98f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                c.frame.sprite = cfg.cardFill;
                c.frame.type = Image.Type.Sliced;
                c.frame.raycastTarget = true;
                c.frame.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(8, 8);
                var body = c.frame.transform;

                c.texture = KartMalzemesi("GovdeDokusu", body, 1f, W, H);
                c.wash = UiFactory.Image("RenkYikamasi", body, Color.clear, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-260, -330), new Vector2(260, 120));
                c.wash.sprite = cfg.circleSoft;

                c.rarity = UiFactory.Title("Nadirlik", body, "", 17, TextAnchor.UpperCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -46), new Vector2(-16, -16));
                c.iconBg = UiFactory.Image("IkonZemin", body, Color.clear, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-115, -275), new Vector2(115, -45));
                c.iconBg.sprite = cfg.circleSoft;
                c.icon = UiFactory.Image("Ikon", body, Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-82, -242), new Vector2(82, -78));

                c.title = UiFactory.Title("Ad", body, "", 30, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(12, -322), new Vector2(-12, -278));
                var pipRow = UiFactory.Rect("Noktalar", body, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -342), new Vector2(0, -342));
                for (int p = 0; p < 6; p++)
                {
                    var pip = UiFactory.Image("Nokta" + p, pipRow, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-8, -8), new Vector2(8, 8));
                    pip.sprite = cfg.pip;
                    c.pips[p] = pip;
                }
                c.level = UiFactory.Text("Seviye", body, "", 17, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(12, -378), new Vector2(-12, -354), FontStyle.Normal);
                c.desc = UiFactory.Text("Aciklama", body, "", 20, TextAnchor.UpperCenter, new Vector2(0, 0), new Vector2(1, 1), new Vector2(18, 34), new Vector2(-18, -382), FontStyle.Normal);
                c.desc.resizeTextForBestFit = true; // uzun metin tuş etiketine taşmasın, küçülsün
                c.desc.resizeTextMinSize = 13;
                c.desc.resizeTextMaxSize = 20;
                c.desc.verticalOverflow = VerticalWrapMode.Truncate;
                c.desc.color = new Color(0.88f, 0.9f, 0.95f);
                c.key = UiFactory.Title("Tus", body, "", 16, TextAnchor.LowerCenter, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 8), new Vector2(0, 30));
                c.key.color = Muted;

                c.shine = UiFactory.Rect("IsikBandi", body, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-55, -420), new Vector2(55, 420));
                var shineImg = c.shine.gameObject.AddComponent<Image>();
                shineImg.sprite = cfg.shineBand;
                shineImg.color = new Color(1f, 1f, 1f, 0.22f);
                shineImg.raycastTarget = false;
                c.shine.localRotation = Quaternion.Euler(0f, 0f, -18f);
                c.shine.gameObject.SetActive(false);

                c.flash = UiFactory.Image("SecimParlamasi", body, Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

                // Kenarlık en üstte
                c.border = UiFactory.Image("Kenar", rt, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                c.border.sprite = cfg.cardBorder;
                c.border.type = Image.Type.Sliced;
                c.ornate = KartMalzemesi("SusluCerceve", rt, 0f, W, H);
                if (c.ornate != null) c.border.enabled = false;

                var b = rt.gameObject.AddComponent<Button>();
                b.targetGraphic = c.frame;
                var colors = b.colors;
                colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
                colors.disabledColor = Color.white;
                b.colors = colors;
                c.button = b;
                var hover = rt.gameObject.AddComponent<CardHover>();
                hover.Changed = h => c.hover = h ? 1f : 0f;
                int index = i;
                b.onClick.AddListener(() => RunManager.Instance.Choose(index));

                // Ele: kartın altında çarpı (yalnız fare)
                var ban = IconButton("Ele", rt, UiIcons.Cross, new Color(0.95f, 0.4f, 0.32f), new Vector2(0.5f, 0f), new Vector2(0f, -50f), 50f);
                ban.onClick.AddListener(() => RunManager.Instance.Banish(index));
                c.banish = ban;
                c.banishGroup = ban.gameObject.AddComponent<CanvasGroup>();
                cards.Add(c);
            }

            // Yeniden Seç: kartların altında ortada yenile simgesi
            rerollButton = IconButton("YenidenSec", bg.transform, UiIcons.Refresh, Gold, new Vector2(0.5f, 0.5f), new Vector2(0f, -H / 2 - 20 - 155f), 60f); // kart büyüyünce çarpıyla çakışmasın

            rerollButton.onClick.AddListener(() => RunManager.Instance.Reroll());
            rerollGroup = rerollButton.gameObject.AddComponent<CanvasGroup>();
            rightsNote = UiFactory.Text("HakNotu", bg.transform, "", 20, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-400, -H / 2 - 20 - 207f), new Vector2(400, -H / 2 - 20 - 183f), FontStyle.Normal);

            rightsNote.color = Muted;
            choicePanel.SetActive(false);
        }

        /// <summary>Koyu yuvarlak zemin üstünde simge; üzerine gelince parlar.</summary>
        Button IconButton(string name, Transform parent, Sprite icon, Color color, Vector2 anchor, Vector2 center, float size)
        {
            var cfg = RunManager.Instance.Config;
            var bgImg = UiFactory.Image(name, parent, new Color(0.06f, 0.06f, 0.08f, 0.92f), anchor, anchor, center - Vector2.one * size / 2f, center + Vector2.one * size / 2f);
            bgImg.sprite = cfg.pip;
            bgImg.raycastTarget = true;
            var ring = UiFactory.Image("Halka", bgImg.transform, new Color(color.r, color.g, color.b, 0.55f), Vector2.zero, Vector2.one, new Vector2(-3, -3), new Vector2(3, 3));
            ring.sprite = cfg.pip;
            ring.transform.SetAsFirstSibling();
            var ic = UiFactory.Image("Simge", bgImg.transform, color, Vector2.zero, Vector2.one, new Vector2(size * 0.18f, size * 0.18f), new Vector2(-size * 0.18f, -size * 0.18f));
            ic.sprite = icon;
            ic.preserveAspect = true;
            var b = bgImg.gameObject.AddComponent<Button>();
            b.targetGraphic = bgImg;
            var colors = b.colors;
            colors.highlightedColor = new Color(1.6f, 1.6f, 1.6f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.disabledColor = Color.white; // sönüklük CanvasGroup alfasıyla
            b.colors = colors;
            b.onClick.AddListener(() => GameAudio.Play("ui_click", 0.6f, 0.03f));
            return b;
        }


        void BuildPausePanel(Transform root)
        {
            var bg = UiFactory.Image("DuraklatPaneli", root, new Color(0.04f, 0.055f, 0.08f, 0.75f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            pausePanel = bg.gameObject;
            var pt = UiFactory.Title("Baslik", bg.transform, "DURAKLATILDI", 52, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-600, 110), new Vector2(600, 200));
            pt.color = Gold;
            var c = new Vector2(0.5f, 0.5f);
            var b = UiFactory.Button("Devam", bg.transform, "Devam (P)", 28, Accent, c, c, new Vector2(-170, 30), new Vector2(170, 90));
            b.onClick.AddListener(() => RunManager.Instance.SetPaused(false));
            var s = UiFactory.Button("Ayarlar", bg.transform, "Ayarlar", 24, new Color(0.95f, 0.8f, 0.45f), c, c, new Vector2(-170, -40), new Vector2(170, 14));
            s.onClick.AddListener(() => { pausePanel.SetActive(false); settings.Open(); });
            var k = UiFactory.Button("EvrimKitabi", bg.transform, "Evrim Kitabı", 24, new Color(1f, 0.62f, 0.95f), c, c, new Vector2(-170, -110), new Vector2(170, -56));
            k.onClick.AddListener(() => { pausePanel.SetActive(false); kitap.Open(); });
            var m = UiFactory.Button("Secim", bg.transform, "Seçim ekranına dön", 24, new Color(0.75f, 0.78f, 0.85f), c, c, new Vector2(-170, -180), new Vector2(170, -126));
            m.onClick.AddListener(() => RunManager.Instance.Restart());
            var a = UiFactory.Button("AnaMenu", bg.transform, "Ana menü", 24, new Color(0.75f, 0.78f, 0.85f), c, c, new Vector2(-170, -250), new Vector2(170, -196));
            a.onClick.AddListener(() => RunManager.Instance.MainMenu());
            var q = UiFactory.Button("Cik", bg.transform, "Oyundan çık", 24, new Color(0.75f, 0.78f, 0.85f), c, c, new Vector2(-170, -320), new Vector2(170, -266));
            q.onClick.AddListener(() => RunManager.Instance.Quit());
            SusluLevha(bg.transform, new Vector2(-330, -370), new Vector2(330, 260), new Color(0.85f, 0.7f, 0.42f), 1);
            pausePanel.SetActive(false);
        }

        /// <summary>Düşünce: "Diril (kalan hak)" ya da "Pes et". Oyun bu sırada durur.</summary>
        void BuildRevivePanel(Transform root)
        {
            var bg = UiFactory.Image("DiriltmePaneli", root, new Color(0.08f, 0.02f, 0.02f, 0.72f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            revivePanel = bg.gameObject;
            var c = new Vector2(0.5f, 0.5f);
            var t = UiFactory.Title("Baslik", bg.transform, "DÜŞTÜN", 58, TextAnchor.MiddleCenter, c, c, new Vector2(-600, 100), new Vector2(600, 200));
            t.color = KulShopPanel.Ember;
            var b = UiFactory.Button("Diril", bg.transform, DeathRules.ReviveLabel(1), 30, Gold, c, c, new Vector2(-220, 10), new Vector2(220, 76));
            reviveLabel = b.GetComponentInChildren<Text>();
            b.onClick.AddListener(() => RunManager.Instance.AcceptRevive());
            var g = UiFactory.Button("PesEt", bg.transform, "Pes et", 24, new Color(0.75f, 0.78f, 0.85f), c, c, new Vector2(-170, -66), new Vector2(170, -14));
            g.onClick.AddListener(() => { revivePanel.SetActive(false); RunManager.Instance.GiveUp(); });
            SusluLevha(bg.transform, new Vector2(-340, -116), new Vector2(340, 250), KulShopPanel.Ember, 1);
            revivePanel.SetActive(false);
        }

        void BuildEndPanel(Transform root)

        {
            var bg = UiFactory.Image("SonPaneli", root, new Color(0.04f, 0.055f, 0.08f, 0.85f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            endPanel = bg.gameObject;
            endTitle = UiFactory.Text("Baslik", bg.transform, "", 60, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-600, 250), new Vector2(600, 350));
            endSummary = UiFactory.Text("Ozet", bg.transform, "", 26, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-800, 135), new Vector2(800, 245), FontStyle.Normal);
            endSummary.color = Muted;
            endDamage = UiFactory.Rect("Hasar", bg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-400, -175), new Vector2(400, 125));
            endAch = UiFactory.Rect("Basarimlar", bg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(240, -175), new Vector2(620, 125));
            endHist = UiFactory.Rect("SonOyunlar", bg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-840, -175), new Vector2(-510, 125));
            var b = UiFactory.Button("Tekrar", bg.transform, "Yeniden dene (R)", 28, Accent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-170, -250), new Vector2(170, -190));
            b.onClick.AddListener(() => RunManager.Instance.Restart());
            var q = UiFactory.Button("AnaMenu", bg.transform, "Ana menü", 24, new Color(0.75f, 0.78f, 0.85f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-170, -326), new Vector2(170, -270));
            q.onClick.AddListener(() => RunManager.Instance.MainMenu());
            SusluLevha(bg.transform, new Vector2(-860, -370), new Vector2(860, 380), new Color(0.62f, 0.64f, 0.7f), 0);

            endPanel.SetActive(false);
        }
    }

    /// <summary>Kartın üstüne fare gelince haber verir.</summary>
    public sealed class CardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action<bool> Changed;
        public void OnPointerEnter(PointerEventData e) => Changed?.Invoke(true);
        public void OnPointerExit(PointerEventData e) => Changed?.Invoke(false);
    }
}
