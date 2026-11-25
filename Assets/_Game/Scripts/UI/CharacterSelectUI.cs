using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>
    /// Koşu öncesi seçim: önce oyun modu (Bölüm / Sonsuz), sonra kahraman. Kahraman kartının üstüne gelince arkadaki model değişir,
    /// seçince kartlar dağılır ve koşu başlar. Esc ile kahramandan mod seçimine dönülür.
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

        readonly GameObject root;
        readonly RectTransform heroPage, modePage;
        readonly Text subtitle;
        readonly List<ModeCard> modeCards = new List<ModeCard>();
        readonly InputAction back;
        bool modeStage = true, modePicking;
        RunMode focusedMode;
        float firstOpen;
        readonly CanvasGroup group;
        readonly RectTransform title;
        readonly List<HeroCard> cards = new List<HeroCard>();
        readonly InputAction[] keys = new InputAction[4];
        readonly InputAction confirm, left, right;
        readonly MonoBehaviour host;
        CharacterId focused;
        bool picking;
        float openTime;

        public bool IsOpen => root.activeSelf;

        public CharacterSelectUI(Transform canvas, MonoBehaviour host)
        {
            this.host = host;
            var cfg = RunManager.Instance.Config;
            var bg = UiFactory.Image("KahramanSecimi", canvas, new Color(0.02f, 0.02f, 0.04f, 0.5f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            root = bg.gameObject;
            group = root.AddComponent<CanvasGroup>();
            // Üst ve alt kararma: başlık ve kartlar okunaklı olsun, ortadaki kahraman görünsün

            title = UiFactory.Box("Baslik", bg.transform, 0f, 410f, 1400f, 200f);
            var t = UiFactory.Title("Oyun", title, "KÜL SUNAĞI", 96, TextAnchor.MiddleCenter, new Vector2(0, 0.4f), Vector2.one, Vector2.zero, Vector2.zero);
            t.color = Gold;
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.25f, 0.08f, 0f, 0.8f);
            o.effectDistance = new Vector2(3, -3);
            subtitle = UiFactory.Text("Alt", title, "Oyun modunu seç", 30, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1, 0.4f), Vector2.zero, Vector2.zero, FontStyle.Normal);
            subtitle.color = new Color(0.9f, 0.88f, 0.95f);

            modePage = UiFactory.Fill("Modlar", bg.transform);
            heroPage = UiFactory.Fill("Kahramanlar", bg.transform);
            for (int i = 0; i < 2; i++)
                modeCards.Add(BuildModeCard(modePage, cfg, (RunMode)i, i, (i - 0.5f) * 600f, -200f, 560f, 470f));
            UiFactory.Text("Ipucu", modePage, "1-2 ya da fare ile seç  ·  ← → gez, Enter devam", 20, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-600, 18), new Vector2(600, 46), FontStyle.Normal).color = Muted;

            const float W = 330f, H = 462f, Gap = 34f;
            var heroes = CharacterInfo.All;
            for (int i = 0; i < heroes.Length; i++)
            {
                var id = heroes[i];
                float x = (i - (heroes.Length - 1) / 2f) * (W + Gap);
                cards.Add(BuildCard(heroPage, cfg, id, i, x, -238f, W, H));
            }

            UiFactory.Text("Ipucu", heroPage, "1-4 ya da fare ile seç  ·  ← → gez, Enter başla  ·  Esc mod seçimi", 20, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-600, 18), new Vector2(600, 46), FontStyle.Normal).color = Muted;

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

            focused = RunManager.LastCharacter;
            focusedMode = RunManager.LastMode;
            heroPage.gameObject.SetActive(false);
            openTime = firstOpen = Time.unscaledTime;
        }

        public void Dispose()
        {
            foreach (var k in keys) k?.Dispose();
            confirm.Dispose(); left.Dispose(); right.Dispose(); back.Dispose();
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
            UiFactory.Text("Alt", b, endless ? "Süre yok · ne kadar dayanabilirsin?" : "15 dakika · Kemik Lordu ve Kül Ejderhası", 22, TextAnchor.MiddleCenter,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(10, -150), new Vector2(-10, -114), FontStyle.Italic).color = new Color(0.9f, 0.88f, 0.95f);
            UiFactory.Image("Cizgi", b, new Color(col.r, col.g, col.b, 0.45f), new Vector2(0.12f, 1), new Vector2(0.88f, 1), new Vector2(0, -166), new Vector2(0, -164));
            string bullets = endless
                ? "•  Güçlenme hiç durmaz: düşmanlar katlanarak artar\n•  Her 10 dakikada sırayla Kemik Lordu ya da Kül Ejderhası\n•  Ara bosslar portal açar, bölgeler döner\n•  Ölünce biter — rekorunu kır"
                : "•  Düşmanlar her 30 saniyede güçlenir\n•  5:00 ve 10:00 — ara boss, portal: yeni bölge\n•  14:00 — yalnız elitler gelir\n•  15:00 — Kemik Lordu, ardından Kül Ejderhası";
            var bl = UiFactory.Text("Maddeler", b, bullets, 21, TextAnchor.UpperLeft, new Vector2(0, 0), new Vector2(1, 1), new Vector2(46, 80), new Vector2(-30, -186), FontStyle.Normal);
            bl.lineSpacing = 1.35f;
            bl.color = new Color(0.86f, 0.88f, 0.94f);
            float rec = RunManager.EndlessRecord;
            string foot = endless ? (rec > 0f ? $"Rekorun: {ModeRules.FormatTime(rec)}" : "Henüz rekor yok") : "Önerilen ilk mod";
            UiFactory.Title("Alt2", b, foot, 22, TextAnchor.MiddleCenter, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 42), new Vector2(0, 74)).color = col;
            UiFactory.Title("Tus", b, $"[ {index + 1} ]", 17, TextAnchor.LowerCenter, Vector2.zero, new Vector2(1, 0), new Vector2(0, 10), new Vector2(0, 34)).color = Muted;
            c.border = UiFactory.Sprite("Kenar", c.rt, cfg.cardBorder, new Color(col.r, col.g, col.b, 0.5f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
            var btn = c.rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = body;
            btn.onClick.AddListener(() => PickMode(mode));
            var hover = c.rt.gameObject.AddComponent<CardHover>();
            hover.Changed = h => { if (h && !modePicking && focusedMode != mode) { focusedMode = mode; GameAudio.Play("ui_hover", 0.5f, 0.04f); } };
            return c;
        }

        void UpdateModes(float now, float udt)
        {
            if (!modePicking)
            {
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
            heroPage.gameObject.SetActive(true);
            subtitle.text = $"Kahramanını seç  ·  {ModeRules.Name(mode)}";
            foreach (var c in cards) { c.group.alpha = 0f; c.rt.anchoredPosition = c.home + new Vector2(0f, -380f); }
            openTime = Time.unscaledTime;
        }

        void BackToModes()
        {
            GameAudio.Play("ui_back", 0.7f, 0f);
            modeStage = true;
            heroPage.gameObject.SetActive(false);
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
            UiFactory.Title("Tus", b, $"[ {index + 1} ]", 17, TextAnchor.LowerCenter, Vector2.zero, new Vector2(1, 0), new Vector2(0, 8), new Vector2(0, 32)).color = Muted;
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
            float intro = Mathf.Clamp01((now - firstOpen) / 0.6f);
            if (!picking)
            {
                group.alpha = intro;
                title.localScale = Vector3.one * Mathf.LerpUnclamped(1.25f, 1f, 1f - Mathf.Pow(1f - intro, 3f));
            }
            if (modeStage) { UpdateModes(now, udt); return; }
            if (!picking)
            {
                if (back.WasPressedThisFrame()) { BackToModes(); return; }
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
            var fx = Effects.Instance;
            var p = RunManager.Instance.Player.transform.position;
            if (fx)
            {
                fx.Ring(p + Vector3.up * 0.1f, 7f, HeroColor(id), 0.7f, 0.5f, unscaled: true);
                fx.SparkCircle(p + Vector3.up * 0.6f, 1.4f, HeroColor(id), 40);
            }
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
                group.alpha = 1f - Mathf.Clamp01((k - 0.4f) / 0.6f);
                yield return null;
            }
            root.SetActive(false);
            RunManager.Instance.StartRun(id);
        }
    }
}
