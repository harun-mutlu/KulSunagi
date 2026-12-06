using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>
    /// Tab ile açılan karakter ekranı: silahlar, pasifler, sunak kutsamaları, envanter ve bütün istatistikler.
    /// Bir silahın, pasifin ya da eşyanın üstüne gelince fareyi izleyen ayrıntı kutusu açılır.
    /// </summary>
    public sealed class StatsPanel
    {
        static readonly Color Gold = new Color(1f, 0.78f, 0.3f);
        static readonly Color Muted = new Color(0.66f, 0.71f, 0.8f);
        static readonly Color Slot = new Color(0.06f, 0.065f, 0.09f, 0.95f);
        static readonly Color Line = new Color(1f, 1f, 1f, 0.08f);
        static readonly Color Evo = new Color(1f, 0.55f, 0.95f);
        const float TipW = 440f;

        readonly GameObject root;
        readonly RectTransform content;
        readonly CanvasGroup group;
        RectTransform tip;
        float openTime;

        public bool IsOpen => root.activeSelf;

        public StatsPanel(Transform canvas)
        {
            var bg = UiFactory.Image("KarakterPaneli", canvas, new Color(0.02f, 0.025f, 0.045f, 0.9f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            root = bg.gameObject;
            group = root.AddComponent<CanvasGroup>();
            content = UiFactory.Fill("Icerik", bg.transform);
            root.SetActive(false);
        }

        public void Open()
        {
            Build();
            root.SetActive(true);
            openTime = Time.unscaledTime;
            group.alpha = 0f;
        }

        public void Close() { TipGizle(); root.SetActive(false); }

        public void Update()
        {
            if (!IsOpen) return;
            TipKonumla();
            float t = Mathf.Clamp01((Time.unscaledTime - openTime) / 0.18f);
            group.alpha = t;
            content.localScale = Vector3.one * Mathf.Lerp(1.04f, 1f, 1f - (1f - t) * (1f - t));
        }

        // ---------- kurulum ----------

        void Build()
        {
            UiFactory.Clear(content);
            tip = null;
            var run = RunManager.Instance;
            var cfg = run.Config;

            // Çerçeve
            var frame = UiFactory.Box("Cerceve", content, 0f, -10f, 1780f, 940f);
            UiFactory.Sprite("Hale", frame, cfg.cardGlow, new Color(0.55f, 0.4f, 1f, 0.18f), Vector2.zero, Vector2.one, new Vector2(-50, -50), new Vector2(50, 50), sliced: true);
            UiFactory.Sprite("Govde", frame, cfg.cardFill, new Color(0.075f, 0.08f, 0.11f, 0.97f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
            UiFactory.Sprite("Kenar", frame, cfg.cardBorder, new Color(0.6f, 0.5f, 0.9f, 0.6f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);

            // Başlık: portre + ad + özet
            var head = UiFactory.Box("Baslik", frame, 0f, 400f, 1700f, 110f);
            UiFactory.Sprite("PortreZemin", head, cfg.circleSoft, new Color(0.6f, 0.45f, 1f, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(-10, -75), new Vector2(140, 75));
            UiFactory.Sprite("Portre", head, cfg.Portrait(run.Character), Color.white, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(5, -60), new Vector2(125, 60));
            UiFactory.Title("Ad", head, CharacterInfo.Name(run.Character).ToUpper(), 46, TextAnchor.UpperLeft, new Vector2(0, 0), new Vector2(1, 1), new Vector2(150, 40), new Vector2(0, 0)).color = Gold;
            var sub = UiFactory.Text("Ozet", head, $"{CharacterInfo.Role(run.Character)}   ·   Seviye {run.Xp.Level}   ·   {Format(run.Elapsed)}   ·   {run.Kills} düşman   ·   {run.Items.Total} eşya",
                21, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, new Vector2(152, 6), new Vector2(0, -60), FontStyle.Normal);
            sub.color = Muted;

            var w = UiFactory.Kaydirilir(UiFactory.Box("Silahlar", frame, -585f, -55f, 540f, 780f));
            UiFactory.Boy(w, BuildWeapons(w, run, cfg));
            var p = UiFactory.Kaydirilir(UiFactory.Box("Pasifler", frame, -15f, -55f, 540f, 780f));
            UiFactory.Boy(p, BuildPassives(p, run, cfg));
            var e = UiFactory.Kaydirilir(UiFactory.Box("Envanter", frame, 575f, -55f, 560f, 780f));
            UiFactory.Boy(e, BuildInventory(e, run, cfg));
        }

        static Text Header(RectTransform col, string text, float y)
        {
            var t = UiFactory.Title("Baslik", col, text, 26, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y - 36), new Vector2(0, y));
            t.color = Gold;
            UiFactory.Image("Cizgi", col, new Color(1f, 0.78f, 0.3f, 0.35f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y - 42), new Vector2(0, y - 40));
            return t;
        }

        static void Pips(RectTransform parent, Sprite pip, int level, int max, Color on, float x, float y)
        {
            for (int i = 0; i < max; i++)
            {
                var p = UiFactory.Sprite("Nokta", parent, pip, i < level ? on : new Color(1f, 1f, 1f, 0.13f), new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(x + i * 20f, y - 12f), new Vector2(x + i * 20f + 12f, y));
                p.preserveAspect = false;
            }
        }

        // ---------- silahlar ----------

        float BuildWeapons(RectTransform col, RunManager run, RunConfig cfg)
        {
            Header(col, "SİLAHLAR", 0f);
            float y = -56f;
            var s = run.Stats;
            foreach (var kv in run.Skills)
            {
                var row = UiFactory.Rect("Satir", col, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y - 100), new Vector2(0, y));
                UiFactory.Sprite("Zemin", row, cfg.cardFill, Slot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true).raycastTarget = true;
                var sid = kv.Key;
                row.gameObject.AddComponent<CardHover>().Changed = h => { if (h) SilahTip(sid, run); else TipGizle(); };
                UiFactory.Sprite("IkonZemin", row, cfg.circleSoft, new Color(1f, 0.6f, 0.3f, 0.35f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4, -46), new Vector2(96, 46));
                UiFactory.Sprite("Ikon", row, cfg.SkillIcon(kv.Key), Color.white, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, -36), new Vector2(86, 36));
                UiFactory.Title("Ad", row, run.SkillName(kv.Key), 24, TextAnchor.UpperLeft, new Vector2(0, 0), new Vector2(1, 1), new Vector2(108, 0), new Vector2(-10, -10));
                UiFactory.Text("Seviye", row, $"Sv {kv.Value}", 18, TextAnchor.UpperRight, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-14, -12), FontStyle.Normal).color = Muted;
                Pips(row, cfg.pip, kv.Value, SkillInfo.MaxLevel, Gold, 110f, -44f);
                var d = UiFactory.Text("Ayrinti", row, WeaponLine(kv.Key, kv.Value, s), 17, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, new Vector2(108, 10), new Vector2(-10, 0), FontStyle.Normal);
                d.color = new Color(0.85f, 0.88f, 0.94f);
                y -= 110f;
            }
            int free = YuvaKurallari.Silah(s) - run.Skills.Count;
            if (free > 0)
            {
                var t = UiFactory.Text("Bos", col, $"{free} silah yuvası boş. Seviye atladıkça yeni silahlar çıkabilir.", 18, TextAnchor.UpperLeft,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(4, y - 60), new Vector2(0, y - 6), FontStyle.Italic);
                t.color = Muted;
                y -= 60f;
            }
            return y;
        }

        static string WeaponLine(SkillId id, int l, PlayerStats s)
        {
            float dm = s.DamageMul * s.SkillDamageMul(id), cm = s.CooldownMul, am = s.AreaMul;
            int extra = s.ExtraProjectiles;
            return id switch
            {
                SkillId.Kivilcim => $"Hasar {SparkBoltStats.Damage(l) * dm:0}  ·  {SparkBoltStats.Count(l) + extra} ok  ·  delme {SparkBoltStats.Pierce(l)}  ·  {SparkBoltStats.Cooldown(l, cm):0.00} sn",
                SkillId.Bicak => $"Hasar {BladeStats.Damage(l) * dm:0}  ·  {BladeStats.Count(l)} kılıç  ·  yarıçap {BladeStats.Radius(l, am):0.0} m",
                SkillId.Halka => $"Hasar {ShockStats.Damage(l) * dm:0}  ·  yarıçap {ShockStats.Radius(l, am):0.0} m  ·  {ShockStats.Cooldown(l, cm):0.00} sn",
                SkillId.Yildirim => $"Hasar {LightningStats.Damage(l) * dm:0}  ·  {LightningStats.Strikes(l)} şimşek  ·  {LightningStats.Cooldown(l, cm):0.00} sn",
                SkillId.Balta => $"Hasar {AxeStats.Damage(l) * dm:0}  ·  {AxeStats.Count(l) + extra} balta  ·  {AxeStats.Cooldown(l, cm):0.00} sn",
                SkillId.Alev => $"Hasar {FlameStats.Damage(l) * dm:0}/0.5 sn  ·  {FlameStats.TutusmaSayisi(l, s.IsEvolved(id))} düşman/sn  ·  menzil {FlameStats.Menzil(l, am) * s.EvoArea(id):0.0} m  ·  {FlameStats.Duration(l):0.0} sn",
                SkillId.Meteor => $"Hasar {MeteorStats.Damage(l) * dm:0}  ·  {MeteorStats.Count(l) + s.EvoCount(id)} taş  ·  yarıçap {MeteorStats.Radius(l, am):0.0} m  ·  {MeteorStats.Cooldown(l, cm):0.00} sn",
                SkillId.Kasirga => $"Hasar {TornadoStats.Damage(l) * dm:0}/{TornadoStats.Tick:0.0} sn  ·  {TornadoStats.Count(l) + s.EvoCount(id)} hortum  ·  yarıçap {TornadoStats.Radius(l, am):0.0} m  ·  {TornadoStats.Cooldown(l, cm):0.00} sn",
                SkillId.Zincir => $"Hasar {ChainStats.Damage(l) * dm:0}  ·  {ChainStats.Hops(l) + s.EvoCount(id)} sekme  ·  {ChainStats.Cooldown(l, cm):0.00} sn",
                SkillId.Buz => $"Hasar {FrostStats.Damage(l) * dm:0}  ·  {FrostStats.Count(l) + extra + s.EvoCount(id)} mızrak  ·  {FrostStats.Cooldown(l, cm):0.00} sn",
                _ => $"Hasar {DaggerStats.Damage(l) * dm:0}  ·  {DaggerStats.Count(l) + extra} hançer  ·  {DaggerStats.Cooldown(l, cm):0.00} sn",
            };
        }

        // ---------- pasifler ve kutsamalar ----------

        float BuildPassives(RectTransform col, RunManager run, RunConfig cfg)
        {
            Header(col, "PASİFLER", 0f);
            float y = -56f;
            var s = run.Stats;
            if (s.Levels.Count == 0)
            {
                UiFactory.Text("Bos", col, "Henüz pasif yok.", 18, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(4, y - 30), new Vector2(0, y), FontStyle.Italic).color = Muted;
                y -= 40f;
            }
            foreach (var kv in s.Levels)
            {
                var row = UiFactory.Rect("Satir", col, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y - 70), new Vector2(0, y));
                UiFactory.Sprite("Zemin", row, cfg.cardFill, Slot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true).raycastTarget = true;
                var pid = kv.Key;
                row.gameObject.AddComponent<CardHover>().Changed = h => { if (h) PasifTip(pid, run); else TipGizle(); };
                UiFactory.Sprite("Ikon", row, cfg.PassiveIcon(kv.Key), Color.white, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, -28), new Vector2(66, 28));
                var ad = UiFactory.Title("Ad", row, s.IsEvolved(kv.Key) ? PasifEvrimInfo.Title(kv.Key) : UpgradeOption.PassiveTitle(kv.Key), 21, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(78, 0), new Vector2(-10, -8));
                if (s.IsEvolved(kv.Key)) ad.color = new Color(1f, 0.55f, 0.95f);
                Pips(row, cfg.pip, kv.Value, PlayerStats.PassiveMaxLevel, new Color(0.45f, 0.75f, 1f), 80f, -38f);
                float total = s.PassiveTotals.TryGetValue(kv.Key, out var t) ? t : 0f;
                UiFactory.Text("Etki", row, UpgradeOption.FormatPassive(kv.Key, total), 17, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-14, 0), FontStyle.Normal).color = new Color(0.6f, 0.95f, 0.65f);
                y -= 78f;
            }

            y -= 14f;
            Header(col, "SUNAK KUTSAMALARI", y);
            y -= 56f;
            if (s.BoonTotals.Count == 0)
            {
                UiFactory.Text("Bos", col, "Haritadaki mor sunakların içinde dur: dolunca bir kutsama seçersin.", 18, TextAnchor.UpperLeft,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(4, y - 60), new Vector2(0, y), FontStyle.Italic).color = Muted;
                return y - 60f;
            }
            foreach (var kv in s.BoonTotals)
            {
                var row = UiFactory.Rect("Kutsama", col, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y - 40), new Vector2(0, y));
                UiFactory.Sprite("Ikon", row, kv.Key == BoonId.Atilma ? UiIcons.Dash : cfg.BoonIcon(kv.Key), Color.white, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(6, -18), new Vector2(42, 18));
                UiFactory.Text("Ad", row, BoonInfo.Title(kv.Key), 18, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(52, 0), Vector2.zero, FontStyle.Bold);
                UiFactory.Text("Etki", row, BoonInfo.Format(kv.Key, kv.Value), 17, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-10, 0), FontStyle.Normal).color = new Color(0.85f, 0.7f, 1f);
                UiFactory.Image("Cizgi", row, Line, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 1));
                y -= 44f;
            }
            return y;
        }

        // ---------- envanter ve istatistikler ----------

        float BuildInventory(RectTransform col, RunManager run, RunConfig cfg)
        {
            Header(col, "ENVANTER", 0f);
            const int Cols = 5;
            const float S = 96f, Gap = 11f;
            var items = run.Items.Items;
            int slots = Mathf.Max(10, Mathf.CeilToInt(items.Count / (float)Cols) * Cols);
            for (int i = 0; i < slots; i++)
            {
                float x = (i % Cols) * (S + Gap), y = -56f - (i / Cols) * (S + Gap);
                var slot = UiFactory.Rect("Yuva", col, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y - S), new Vector2(x + S, y));
                var bg = UiFactory.Sprite("Zemin", slot, cfg.cardFill, Slot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
                if (i >= items.Count)
                {
                    UiFactory.Sprite("Kenar", slot, cfg.cardBorder, new Color(1f, 1f, 1f, 0.07f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
                    continue;
                }
                var id = items[i];
                var c = GameUI.RarityColor(ItemInfo.RarityOf(id));
                UiFactory.Sprite("Parilti", slot, cfg.circleSoft, new Color(c.r, c.g, c.b, 0.4f), Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
                UiFactory.Sprite("Ikon", slot, cfg.ItemIcon(id), Color.white, Vector2.zero, Vector2.one, new Vector2(10, 10), new Vector2(-10, -10));
                UiFactory.Sprite("Kenar", slot, cfg.cardBorder, c, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
                int n = run.Items.Count(id);
                if (n > 1) UiFactory.Title("Adet", slot, "x" + n, 20, TextAnchor.LowerRight, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-8, 4));
                bg.raycastTarget = true;
                var hover = slot.gameObject.AddComponent<CardHover>();
                hover.Changed = h => { if (h) EsyaTip(id, run); else TipGizle(); };
            }

            float sy = -56f - Mathf.CeilToInt(slots / (float)Cols) * (S + Gap) - 20f;
            Header(col, "İSTATİSTİKLER", sy);
            var s = run.Stats;
            var hp = run.PlayerHealth;
            string[] left =
            {
                $"Hasar  x{s.DamageMul:0.00}", $"Hareket hızı  {s.MoveSpeed:0.0}", $"Silah alanı  x{s.AreaMul:0.00}",
                $"Bekleme  x{s.CooldownMul:0.00}", $"Can  {Mathf.CeilToInt(hp.Current)} / {Mathf.RoundToInt(hp.Max)}", $"Toplama  {s.MagnetRadius:0.0} m",
            };
            string[] right =
            {
                $"Kritik  %{s.CritChance * 100f:0}", $"Zırh  %{s.Armor * 100f:0}", $"Tecrübe  x{s.XpMul:0.00}",
                $"Şans  %{s.Luck * 100f:0}", $"Yenilenme  {s.Regen:0.0}/sn", $"Ek mermi  +{s.ExtraProjectiles}",
            };
            for (int i = 0; i < left.Length; i++)
            {
                float y = sy - 54f - i * 30f;
                UiFactory.Text("Sol", col, left[i], 19, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(2, y - 28), new Vector2(0, y), FontStyle.Normal);
                UiFactory.Text("Sag", col, right[i], 19, TextAnchor.UpperLeft, new Vector2(0.5f, 1), new Vector2(1, 1), new Vector2(10, y - 28), new Vector2(0, y), FontStyle.Normal);
            }
            // Özel etkiler: eşya ve pasiflerden gelenler, satır başına en çok üç tane
            var extras = new System.Collections.Generic.List<string>();
            if (s.ShieldInterval > 0f) extras.Add($"Kalkan her {s.ShieldInterval:0} sn");
            if (s.LowHealthDamage > 0f) extras.Add($"Öfke +%{s.LowHealthDamage * 100f:0}");
            if (s.LifeSteal > 0f) extras.Add($"Can çalma %{s.LifeSteal * 100f:0}");
            if (s.BigGameDamage > 0f) extras.Add($"Dev avı +%{s.BigGameDamage * 100f:0}");
            if (s.PostDashDamage > 0f) extras.Add($"Atılma sonrası +%{s.PostDashDamage * 100f:0}");
            if (s.FrostHeartSlow > 0f) extras.Add($"Buz Kalbi {s.FrostHeartSlow:0.#} sn");
            if (s.BloodMoonDamage > 0f) extras.Add($"Kan Ayı'nda +%{s.BloodMoonDamage * 100f:0}");
            if (s.KillBlastChance > 0f) extras.Add($"Kor patlaması %{s.KillBlastChance * 100f:0}");
            if (s.RageGainMul > 1f || s.RageRadiusMul > 1f) extras.Add($"Öfke dolumu x{s.RageGainMul:0.00}" + (s.RageRadiusMul > 1f ? $" · alan x{s.RageRadiusMul:0.00}" : ""));
            if (s.AirJumps > 0) extras.Add($"Ek zıplama +{s.AirJumps}");
            for (int line = 0; line * 3 < extras.Count; line++)
            {
                string text = string.Join("   ·   ", extras.GetRange(line * 3, Mathf.Min(3, extras.Count - line * 3)));
                float y = sy - 54f - (left.Length + line) * 30f;
                UiFactory.Text("Ozel", col, text, 17, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(2, y - 28), new Vector2(0, y), FontStyle.Normal).color = Gold;
            }
            return sy - 54f - (left.Length + (extras.Count + 2) / 3) * 30f;
        }

        // ---------- ayrıntı kutusu ----------

        void SilahTip(SkillId id, RunManager run)
        {
            int lv = run.LevelOf(id);
            bool evo = run.Stats.IsEvolved(id);
            float dmg = run.DamageOf(id), total = 0f;
            foreach (var k in run.Skills.Keys) total += run.DamageOf(k);
            var k2 = run.Kayit;
            var rows = new List<(string, string)>
            {
                ("Seviye", $"{lv} / {SkillInfo.MaxLevel}"),
                ("Toplam hasar", Sayi(dmg)),
                ("Saniyelik hasar", Sayi(run.DpsOf(id))),
                ("Hasar payı", total > 0f ? $"%{dmg / total * 100f:0}" : "%0"),
                ("Öldürme", Sayi(k2.KillsOf(id))),
                ("Alınma", $"{Mathf.Max(1, k2.Alinma(id))} kez"),
                ("İlk alınış", Format(Mathf.Max(0f, k2.Since(id)))),
                ("Evrim", evo ? "Evrimleşti" : lv >= SkillInfo.MaxLevel ? "Hazır, tüccarı bul" : "En üst seviyede açılır"),
            };
            string desc = evo ? EvolutionInfo.Description(id) : $"Evrimi {EvolutionInfo.Title(id)}: {EvolutionInfo.Description(id)}";
            TipGoster(run.SkillName(id), evo ? Evo : Gold, desc, evo ? Evo : Muted, rows);
        }

        void PasifTip(PassiveId id, RunManager run)
        {
            var s = run.Stats;
            int lv = s.Levels.TryGetValue(id, out var l) ? l : 0;
            bool evo = s.IsEvolved(id);
            bool evrimli = PlayerStats.Havuzda(id);
            float etki = s.PassiveTotals.TryGetValue(id, out var t) ? t : 0f;
            var k = run.Kayit;
            var rows = new List<(string, string)>
            {
                ("Seviye", $"{lv} / {PlayerStats.PassiveMaxLevel}"),
                ("Toplam etki", UpgradeOption.FormatPassive(id, etki)),
                ("Alınma", $"{k.Alinma(id)} kez"),
                ("İlk alınış", k.Since(id) >= 0f ? Format(k.Since(id)) : "-"),
            };
            if (evrimli) rows.Add(("Evrim", evo ? "Evrimleşti" : lv >= PlayerStats.PassiveMaxLevel ? "Hazır, tüccarı bul" : "En üst seviyede açılır"));
            string desc = !evrimli ? "" : evo ? PasifEvrimInfo.Description(id) : $"Evrimi {PasifEvrimInfo.Title(id)}: {PasifEvrimInfo.Description(id)}";
            TipGoster(evo ? PasifEvrimInfo.Title(id) : UpgradeOption.PassiveTitle(id), evo ? Evo : new Color(0.45f, 0.75f, 1f), desc, evo ? Evo : Muted, rows);
        }

        void EsyaTip(ItemId id, RunManager run)
        {
            var r = ItemInfo.RarityOf(id);
            float ilk = run.Kayit.Since(id);
            var rows = new List<(string, string)>
            {
                ("Nadirlik", RarityInfo.Name(r)),
                ("Adet", $"{run.Items.Count(id)}"),
                ("İlk alınış", ilk >= 0f ? Format(ilk) : "-"),
            };
            TipGoster(ItemInfo.Title(id), GameUI.RarityColor(r), ItemInfo.Description(id), new Color(0.9f, 0.92f, 0.96f), rows);
        }

        void TipGoster(string baslik, Color renk, string aciklama, Color aciklamaRenk, List<(string sol, string sag)> rows)
        {
            TipGizle();
            var c = new Vector2(0.5f, 0.5f);
            tip = UiFactory.Rect("Ayrinti", content, c, c, Vector2.zero, Vector2.zero);
            tip.pivot = new Vector2(0f, 1f);
            tip.sizeDelta = new Vector2(TipW, 200f);
            UiFactory.Image("Zemin", tip, new Color(0.035f, 0.04f, 0.06f, 0.97f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UiFactory.Image("Serit", tip, renk, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -3), Vector2.zero);
            float y = -14f;
            UiFactory.Title("Ad", tip, baslik, 26, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, y - 34), new Vector2(-18, y)).color = renk;
            y -= 40f;
            if (!string.IsNullOrEmpty(aciklama))
            {
                var d = UiFactory.Text("Aciklama", tip, aciklama, 18, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, y - 60), new Vector2(-18, y), FontStyle.Normal);
                d.color = aciklamaRenk;
                float h = Mathf.Ceil(d.preferredHeight) + 4f;
                d.rectTransform.offsetMin = new Vector2(18, y - h);
                y -= h + 8f;
            }
            UiFactory.Image("Cizgi", tip, Line, new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, y - 1), new Vector2(-18, y));
            y -= 8f;
            foreach (var (sol, sag) in rows)
            {
                UiFactory.Text("Sol", tip, sol, 19, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, y - 28), new Vector2(-18, y), FontStyle.Normal).color = Muted;
                UiFactory.Text("Sag", tip, sag, 19, TextAnchor.MiddleRight, new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, y - 28), new Vector2(-18, y));
                y -= 29f;
            }
            tip.sizeDelta = new Vector2(TipW, -y + 12f);
            tip.SetAsLastSibling();
            TipKonumla();
        }

        void TipGizle()
        {
            if (tip != null) Object.Destroy(tip.gameObject);
            tip = null;
        }

        /// <summary>Kutu farenin sağ altında durur; ekrandan taşacaksa sola / yukarı kayar.</summary>
        void TipKonumla()
        {
            if (tip == null || Mouse.current == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(content, Mouse.current.position.ReadValue(), null, out var m)) return;
            var r = content.rect;
            var size = tip.sizeDelta;
            float x = m.x + 26f, y = m.y - 18f;
            if (x + size.x > r.xMax - 10f) x = m.x - 26f - size.x;
            if (y - size.y < r.yMin + 10f) y = r.yMin + 10f + size.y;
            x = Mathf.Clamp(x, r.xMin + 10f, r.xMax - 10f - size.x);
            y = Mathf.Min(y, r.yMax - 10f);
            tip.anchoredPosition = new Vector2(x, y);
        }

        /// <summary>Kısa sayı: 950, 12,3 bin, 1,25 milyon.</summary>
        static string Sayi(float v) => v >= 1e6f ? $"{v / 1e6f:0.00} milyon".Replace('.', ',')
            : v >= 1e4f ? $"{v / 1000f:0.0} bin".Replace('.', ',')
            : $"{v:0}";

        static string Format(float t) => $"{(int)t / 60}:{(int)t % 60:00}";
    }
}
