using System;
using System.Collections.Generic;

namespace KulSunagi
{
    public enum UpgradeKind { Skill, Passive, Heal, Item, Boon, Evolution }

    /// <summary>Kart nadirliği: etkiyi büyütür, kartın çerçevesini ve parıltısını belirler.</summary>
    public enum Rarity { Siradan, Nadir, Destansi, Efsanevi }

    public static class RarityInfo
    {
        public static float Multiplier(Rarity r) => r switch
        {
            Rarity.Nadir => 1.5f,
            Rarity.Destansi => 2f,
            Rarity.Efsanevi => 2.75f,
            _ => 1f,
        };

        /// <summary>Silah kartında, seviyeye ek olarak o silaha kalıcı eklenen hasar.</summary>
        public static float SkillDamageBonus(Rarity r) => r switch
        {
            Rarity.Nadir => 0.15f,
            Rarity.Destansi => 0.20f,
            Rarity.Efsanevi => 0.40f,
            _ => 0f,
        };

        /// <summary>Skill kartında kaç seviye kazanılır.</summary>
        public static int SkillLevels(Rarity r) => r >= Rarity.Destansi ? 2 : 1;

        public static string Name(Rarity r) => r switch
        {
            Rarity.Nadir => "NADİR",
            Rarity.Destansi => "DESTANSI",
            Rarity.Efsanevi => "EFSANEVİ",
            _ => "SIRADAN",
        };

        /// <summary>%60 sıradan, %28 nadir, %10 destansı, %2 efsanevi. Şans (örn. 0.2) zarı küçültür: yüksek nadirlik olasılığı artar.</summary>
        public static Rarity Roll(Random rng, float luck = 0f)
        {
            double r = rng.NextDouble() * 100.0 / (1.0 + Math.Max(0f, luck));
            if (r < 2.0) return Rarity.Efsanevi;
            if (r < 12.0) return Rarity.Destansi;
            if (r < 40.0) return Rarity.Nadir;
            return Rarity.Siradan;
        }
    }

    /// <summary>Seviye atlayınca gösterilen tek bir kart.</summary>
    public readonly struct UpgradeOption
    {
        public readonly UpgradeKind Kind;
        public readonly SkillId Skill;
        public readonly PassiveId Passive;
        public readonly ItemId Item;
        public readonly BoonId Boon;
        public readonly int CurrentLevel;
        public readonly Rarity Rarity;

        UpgradeOption(UpgradeKind kind, SkillId skill, PassiveId passive, int currentLevel, Rarity rarity, ItemId item = default, BoonId boon = default)
        {
            Kind = kind;
            Skill = skill;
            Passive = passive;
            CurrentLevel = currentLevel;
            Rarity = rarity;
            Item = item;
            Boon = boon;
        }

        /// <summary>Eşya kartı; <paramref name="owned"/> elde zaten kaç tane olduğu.</summary>
        public static UpgradeOption ForItem(ItemId id, int owned) => new UpgradeOption(UpgradeKind.Item, default, default, owned, ItemInfo.RarityOf(id), item: id);
        public static UpgradeOption ForBoon(BoonId id, Rarity rarity) => new UpgradeOption(UpgradeKind.Boon, default, default, 0, rarity, boon: id);

        public static UpgradeOption ForSkill(SkillId id, int currentLevel, Rarity rarity = Rarity.Siradan) => new UpgradeOption(UpgradeKind.Skill, id, default, currentLevel, rarity);
        public static UpgradeOption ForPassive(PassiveId id, int currentLevel, Rarity rarity = Rarity.Siradan) => new UpgradeOption(UpgradeKind.Passive, default, id, currentLevel, rarity);
        /// <summary>Evrim kartı: en üst seviyedeki silah, eşi pasifle evrimleşir.</summary>
        public static UpgradeOption ForEvolution(SkillId id) => new UpgradeOption(UpgradeKind.Evolution, id, default, SkillInfo.MaxLevel, Rarity.Efsanevi);
        public static UpgradeOption Heal() => new UpgradeOption(UpgradeKind.Heal, default, default, 0, Rarity.Siradan);

        public float Multiplier => RarityInfo.Multiplier(Rarity);

        /// <summary>Eleme anahtarı: tür + kimlik (nadirlik ve seviyeden bağımsız).</summary>
        public string Key => Kind switch
        {
            UpgradeKind.Skill => "S:" + Skill,
            UpgradeKind.Evolution => "E:" + Skill,
            UpgradeKind.Passive => "P:" + Passive,
            UpgradeKind.Item => "I:" + Item,
            UpgradeKind.Boon => "B:" + Boon,
            _ => "H",
        };

        /// <summary>Bu kart alınınca skill kaç seviyeye çıkar (en üst seviyeyi aşmaz).</summary>
        public int TargetLevel => Math.Min(SkillInfo.MaxLevel, CurrentLevel + RarityInfo.SkillLevels(Rarity));

        public static string PassiveTitle(PassiveId id) => id switch
        {
            PassiveId.Guc => "Güç",
            PassiveId.Ceviklik => "Çeviklik",
            PassiveId.Genislik => "Genişlik",
            PassiveId.SeriEl => "Seri El",
            PassiveId.Dayaniklilik => "Dayanıklılık",
            PassiveId.Keskinlik => "Keskinlik",
            PassiveId.Zirh => "Zırh",
            PassiveId.Yenilenme => "Yenilenme",
            PassiveId.Bilgelik => "Bilgelik",
            PassiveId.Talih => "Talih",
            PassiveId.Atilganlik => "Atılganlık",
            PassiveId.KanEmici => "Kan Emici",
            PassiveId.DevAvcisi => "Dev Katili",
            PassiveId.Yaylanma => "Yaylanma",
            PassiveId.UzunAtlayis => "Uzun Atlayış",
            PassiveId.OfkeAtesi => "Öfke Ateşi",
            _ => "Mıknatıs",
        };

        public string Title => Kind switch
        {
            UpgradeKind.Skill => SkillInfo.Title(Skill),
            UpgradeKind.Evolution => EvolutionInfo.Title(Skill),
            UpgradeKind.Heal => "Can İksiri",
            UpgradeKind.Item => ItemInfo.Title(Item),
            UpgradeKind.Boon => BoonInfo.Title(Boon),
            _ => PassiveTitle(Passive),
        };

        public string Description
        {
            get
            {
                if (Kind == UpgradeKind.Skill) return SkillCardText;
                if (Kind == UpgradeKind.Evolution) return EvolutionInfo.Description(Skill);
                if (Kind == UpgradeKind.Heal) return "+40 can";
                if (Kind == UpgradeKind.Item) return ItemInfo.Description(Item);
                if (Kind == UpgradeKind.Boon) return BoonInfo.Format(Boon, BoonInfo.BaseAmount(Boon) * (Boon == BoonId.Atilma ? 1f : Multiplier));
                float a = PlayerStats.BaseAmount(Passive) * Multiplier;
                return FormatPassive(Passive, a) + (Passive == PassiveId.Dayaniklilik ? ", canı doldurur" : "");
            }
        }

        /// <summary>Silah kartı metni: yeni silahta tanım, sahip olunanda somut değişim; nadirlik bonusu ayrı satırda.</summary>
        public string SkillCardText
        {
            get
            {
                string main = CurrentLevel == 0 ? SkillInfo.Description(Skill) : SkillInfo.UpgradeLine(Skill, CurrentLevel, TargetLevel);
                float b = RarityInfo.SkillDamageBonus(Rarity);
                if (b > 0f) main += $"\n+%{(int)Math.Round(b * 100f)} kalıcı silah hasarı";
                return main;
            }
        }

        /// <summary>Pasif miktarını yazıya çevirir (kart ve karakter paneli).</summary>
        public static string FormatPassive(PassiveId id, float a)
        {
            int pct = (int)Math.Round(a * 100f);
            return id switch
            {
                PassiveId.Guc => $"+%{pct} hasar",
                PassiveId.Ceviklik => $"+%{pct} hareket hızı",
                PassiveId.Genislik => $"+%{pct} silah alanı",
                PassiveId.SeriEl => $"-%{pct} bekleme süresi",
                PassiveId.Dayaniklilik => $"+{(int)Math.Round(a)} maks can",
                PassiveId.Keskinlik => $"+%{pct} kritik şansı",
                PassiveId.Zirh => $"+%{pct} zırh (alınan hasar azalır)",
                PassiveId.Yenilenme => $"+{a:0.0} can/sn yenilenme",
                PassiveId.Bilgelik => $"+%{pct} tecrübe",
                PassiveId.Talih => $"+%{pct} şans (nadir kart/eşya)",
                PassiveId.Atilganlik => $"-%{pct} atılma bekleme süresi",
                PassiveId.KanEmici => $"Verdiğin hasarın %{a * 100f:0.#}'i can olur",
                PassiveId.DevAvcisi => $"+%{pct} elit ve boss hasarı",
                PassiveId.Yaylanma => $"+%{pct} zıplama yüksekliği",
                PassiveId.UzunAtlayis => $"+%{pct} havada hız (daha uzağa zıplarsın)",
                PassiveId.OfkeAtesi => $"Kül Öfkesi %{pct} daha hızlı dolar",
                _ => $"+%{pct} kristal toplama mesafesi",
            };
        }

        public string LevelText => Kind switch
        {
            UpgradeKind.Heal => "Tek kullanımlık",
            UpgradeKind.Evolution => "Silah evrimi",
            UpgradeKind.Skill => CurrentLevel == 0 ? (TargetLevel > 1 ? $"Yeni silah, seviye {TargetLevel}" : "Yeni silah") : $"Silah, seviye {CurrentLevel} → {TargetLevel}",
            _ => CurrentLevel == 0 ? "Yeni pasif" : $"Pasif, seviye {CurrentLevel} → {CurrentLevel + 1}",
        };
    }

    /// <summary>En üst seviyeye ulaşmamış seçeneklerden rastgele kart çeker; her karta nadirlik atar.</summary>
    public static class UpgradePicker
    {
        /// <summary>Ekrandakilerle ve elenenlerle çakışmayan tek kart (Ele sonrası boşalan yuvaya).</summary>
        public static UpgradeOption PickOne(IReadOnlyDictionary<SkillId, int> skills, PlayerStats stats, Random rng, ISet<string> exclude, float luck = 0f)
            => Pick(skills, stats, rng, 1, luck, exclude)[0];

        /// <summary>
        /// Silah sunağı kartları: yuva boşsa alınmamış silahlar, yuvalar doluysa (ya da yeni silah kalmadıysa) eldeki silahlara +1 seviye.
        /// Evrimleşmiş ya da en üst seviyedeki silah gelmez; boş liste dönebilir.
        /// </summary>
        public static List<UpgradeOption> PickWeapons(IReadOnlyDictionary<SkillId, int> skills, PlayerStats stats, Random rng, int count = 3, float luck = 0f, ISet<string> banned = null)
        {
            var yeni = new List<SkillId>();
            var eldeki = new List<SkillId>();
            foreach (SkillId id in Enum.GetValues(typeof(SkillId)))
            {
                if (banned != null && banned.Contains("S:" + id)) continue;
                int lv = skills.TryGetValue(id, out var l) ? l : 0;
                if (lv == 0) yeni.Add(id);
                else if (lv < SkillInfo.MaxLevel) eldeki.Add(id);
            }
            bool yuvaBos = skills.Count < YuvaKurallari.Silah(stats);
            var pool = yuvaBos && yeni.Count > 0 ? yeni : eldeki;
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            var sonuc = new List<UpgradeOption>();
            for (int i = 0; i < pool.Count && sonuc.Count < count; i++)
            {
                var id = pool[i];
                sonuc.Add(UpgradeOption.ForSkill(id, skills.TryGetValue(id, out var lv) ? lv : 0, RarityInfo.Roll(rng, luck)));
            }
            return sonuc;
        }

        /// <summary>Seviye ekranı en az bu kadar kart gösterir; eksik kalanı kutsama doldurur.</summary>
        public const int KutsamaYuvasi = 3;

        /// <param name="banned">Bu koşu elenen kart anahtarları (<see cref="UpgradeOption.Key"/>): hiç gelmez.</param>
        public static List<UpgradeOption> Pick(IReadOnlyDictionary<SkillId, int> skills, PlayerStats stats, Random rng, int count = 3, float luck = 0f, ISet<string> banned = null)
        {
            var pool = new List<UpgradeOption>();
            bool slotsFull = skills.Count >= YuvaKurallari.Silah(stats);
            bool passivesFull = stats.Levels.Count >= YuvaKurallari.Pasif(stats);
            foreach (SkillId id in Enum.GetValues(typeof(SkillId)))
            {
                int lv = skills.TryGetValue(id, out var l) ? l : 0;
                if (lv == 0 && slotsFull) continue; // yuvalar dolu: yeni silah gelmez
                if (lv < SkillInfo.MaxLevel && (banned == null || !banned.Contains("S:" + id))) pool.Add(UpgradeOption.ForSkill(id, lv));
            }
            foreach (PassiveId id in Enum.GetValues(typeof(PassiveId)))
            {
                int lv = stats.LevelOf(id);
                if (!PlayerStats.Havuzda(id) || (lv == 0 && passivesFull)) continue; // yuvalar dolu: yeni pasif gelmez
                if (lv < PlayerStats.PassiveMaxLevel && (banned == null || !banned.Contains("P:" + id))) pool.Add(UpgradeOption.ForPassive(id, lv));
            }

            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            // Evrimler seviye kartlarında çıkmaz; yalnız Evrim Tüccarı'ndan alınır
            if (pool.Count > count) pool.RemoveRange(count, pool.Count - count);

            for (int i = 0; i < pool.Count; i++)
            {
                var o = pool[i];
                var r = RarityInfo.Roll(rng, luck);
                pool[i] = o.Kind == UpgradeKind.Skill ? UpgradeOption.ForSkill(o.Skill, o.CurrentLevel, r) : UpgradeOption.ForPassive(o.Passive, o.CurrentLevel, r);
            }

            // Silah ve pasif yetmezse boş yuvalar kutsamayla dolar (Harun 2026-12-06: evrim yapamayan da güçlenmeye devam etsin)
            int eksik = Math.Min(count, KutsamaYuvasi) - pool.Count;
            if (eksik > 0)
            {
                var kutsamalar = BoonInfo.Pick(rng, luck, BoonInfo.All.Length, atilma: false);
                foreach (var b in kutsamalar)
                {
                    if (eksik <= 0) break;
                    if (banned != null && banned.Contains(b.Key)) continue;
                    pool.Add(b);
                    eksik--;
                }
            }
            if (pool.Count == 0) pool.Add(UpgradeOption.Heal());
            return pool;
        }
    }
}
