using System;
using System.Collections.Generic;

namespace KulSunagi
{
    public enum PassiveId { Guc, Ceviklik, Genislik, SeriEl, Dayaniklilik, Miknatis, Keskinlik, Zirh, Yenilenme, Bilgelik, Talih, Atilganlik, KanEmici, DevAvcisi, Yaylanma, UzunAtlayis, OfkeAtesi }

    /// <summary>Oyuncunun pasifler, eşyalar, sunak kutsamaları ve kahraman bonusuyla değişen istatistikleri.</summary>
    public sealed class PlayerStats
    {
        public const int PassiveMaxLevel = 5;
        public const float MaxArmor = 0.6f;
        public const float ShieldBaseInterval = 12f;
        /// <summary>Kan emmeyle saniyede en çok bu kadar can dolar (biriken havuz da bununla sınırlı).</summary>
        public const float LeechCap = 4f;

        readonly Dictionary<PassiveId, int> levels = new Dictionary<PassiveId, int>();
        readonly Dictionary<BoonId, float> boonTotals = new Dictionary<BoonId, float>();
        readonly Dictionary<PassiveId, float> passiveTotals = new Dictionary<PassiveId, float>();
        readonly Dictionary<SkillId, float> skillDamage = new Dictionary<SkillId, float>();
        readonly HashSet<SkillId> evolved = new HashSet<SkillId>();

        public float DamageMul { get; private set; } = 1f;
        public float AreaMul { get; private set; } = 1f;
        public float CooldownMul { get; private set; } = 1f;
        public float MoveSpeed { get; private set; } = 7f;
        public float MaxHealth { get; private set; } = 100f;
        public float MagnetRadius { get; private set; } = 3.2f;
        /// <summary>Kritik vuruş şansı (0-1); kritik 2 kat hasar.</summary>
        public float CritChance { get; private set; }
        /// <summary>Alınan hasar azaltma oranı (0-<see cref="MaxArmor"/>).</summary>
        public float Armor { get; private set; }
        public float XpMul { get; private set; } = 1f;
        /// <summary>Nadirlik çekişlerini iyileştirir.</summary>
        public float Luck { get; private set; }
        /// <summary>Saniyedeki can yenilenmesi.</summary>
        public float Regen { get; private set; }
        public float DashCooldownMul { get; private set; } = 1f;
        public int ExtraProjectiles { get; private set; }
        /// <summary>Can yarının altındayken eklenen hasar oranı.</summary>
        public float LowHealthDamage { get; private set; }
        public float KillHealChance { get; private set; }
        /// <summary>Koruyucu kalkanın yenilenme süresi; 0 ise kalkan yok.</summary>
        public float ShieldInterval { get; private set; }
        /// <summary>Verilen hasarın cana dönen oranı.</summary>
        public float LifeSteal { get; private set; }
        /// <summary>Elit, ara boss ve bosslara eklenen hasar oranı.</summary>
        public float BigGameDamage { get; private set; }
        /// <summary>Süreli etkilerin (alev izi, buz yavaşlatması) süre çarpanı.</summary>
        public float DurationMul { get; private set; } = 1f;
        /// <summary>Zıplama yüksekliği çarpanı (Yaylanma). Zıplama hızı bunun kareköküyle büyür.</summary>
        public float JumpHeightMul { get; private set; } = 1f;
        /// <summary>Havadayken yatay hız çarpanı (Uzun Atlayış): aynı zıplamada daha uzağa gidilir.</summary>
        public float AirSpeedMul { get; private set; } = 1f;
        /// <summary>Kül Öfkesi dolma hızı çarpanı (Öfke Ateşi).</summary>
        public float RageGainMul { get; private set; } = 1f;
        /// <summary>Havadayken yapılabilen ek zıplama sayısı (Kanatlı Çizme).</summary>
        public int AirJumps { get; private set; }
        /// <summary>Öldürülen düşmanın patlama şansı (Kor Kalbi).</summary>
        public float KillBlastChance { get; private set; }
        public const float KillBlastRadius = 2.8f, KillBlastDamage = 30f;
        /// <summary>Kül Öfkesi patlama yarıçapı çarpanı (Kül Muskası).</summary>
        public float RageRadiusMul { get; private set; } = 1f;
        /// <summary>Atılmadan hemen sonra eklenen hasar oranı (Gölge Pelerini).</summary>
        public float PostDashDamage { get; private set; }
        public const float PostDashWindow = 1.5f;
        /// <summary>Hasar alınca yakındaki düşmanları yavaşlatma süresi (Buz Kalbi); 0 ise yok.</summary>
        public float FrostHeartSlow { get; private set; }
        /// <summary>Kan Taşı: Kan Ayı sürerken hasar artışı (0 = yok).</summary>
        public float BloodMoonDamage { get; private set; }
        public const float BloodMoonKillHeal = 1f;
        public const float FrostHeartRadius = 6f, FrostHeartCooldown = 4f;
        public const int MaxAirJumps = 2;
        /// <summary>Zıplama hızı çarpanı: yükseklik v² ile orantılı olduğundan karekök.</summary>
        public float JumpSpeedMul => (float)Math.Sqrt(JumpHeightMul);

        /// <summary>Kan emme havuzu: verilen hasarın payı eklenir, havuz <see cref="LeechCap"/> ile sınırlı.</summary>
        public static float LeechPool(float pool, float dealt, float steal) => Math.Min(LeechCap, pool + Math.Max(0f, dealt) * steal);

        public IReadOnlyDictionary<PassiveId, int> Levels => levels;
        public IReadOnlyDictionary<BoonId, float> BoonTotals => boonTotals;
        /// <summary>Her pasiften toplam kazanılan miktar (nadirlik dahil).</summary>
        public IReadOnlyDictionary<PassiveId, float> PassiveTotals => passiveTotals;

        public int LevelOf(PassiveId id) => levels.TryGetValue(id, out var l) ? l : 0;

        /// <summary>Nadir silah kartlarından biriken, yalnız o silaha özel ek hasar (0.15 = +%15).</summary>
        public float SkillBonus(SkillId id) => skillDamage.TryGetValue(id, out var b) ? b : 0f;
        /// <summary>Silahın toplam hasar çarpanı: genel hasar × silaha özel bonus.</summary>
        public float SkillDamageMul(SkillId id) => (1f + SkillBonus(id)) * (IsEvolved(id) ? EvolutionInfo.DamageMul : 1f);

        public bool IsEvolved(SkillId id) => evolved.Contains(id);
        public void Evolve(SkillId id) => evolved.Add(id);
        public int EvolvedCount => evolved.Count;

        readonly HashSet<PassiveId> evolvedPassives = new HashSet<PassiveId>();
        public bool IsEvolved(PassiveId id) => evolvedPassives.Contains(id);
        /// <summary>Pasifi evrimleştirir ve evrimin kalıcı istatistiklerini uygular (zaten evrimliyse false).</summary>
        public bool Evolve(PassiveId id)
        {
            if (!Havuzda(id) || !evolvedPassives.Add(id)) return false;
            switch (id)
            {
                case PassiveId.Guc: AddDamage(PasifEvrimInfo.YikimHasar); break;
                case PassiveId.Ceviklik: AddMoveSpeed(PasifEvrimInfo.RuzgarHiz); break;
                case PassiveId.Genislik: AddArea(PasifEvrimInfo.DevasaAlan); DurationMul += PasifEvrimInfo.DevasaSure; break;
                case PassiveId.SeriEl: AddCooldown(PasifEvrimInfo.ZamanBukucuBekleme); break;
                case PassiveId.Dayaniklilik: AddMaxHealth(PasifEvrimInfo.DevYurekCan); break;
                case PassiveId.Zirh: AddArmor(PasifEvrimInfo.DikenZirh); break;
                case PassiveId.Bilgelik: AddXp(PasifEvrimInfo.BilgeTecrube); break;
                case PassiveId.Talih: AddLuck(PasifEvrimInfo.TalihSans); break;
                case PassiveId.DevAvcisi: BigGameDamage += PasifEvrimInfo.TitanHasar; break;
                case PassiveId.OfkeAtesi: RageRadiusMul *= 1f + PasifEvrimInfo.CehennemAlan; break;
            }
            return true;
        }

        /// <summary>Vuruşun çift hasar şansı (Yıkım).</summary>
        public float DoubleHitChance => IsEvolved(PassiveId.Guc) ? PasifEvrimInfo.YikimCiftVurus : 0f;
        /// <summary>Kritik çarpanı: 2, Ölümcül Bakış'la 3.</summary>
        public float CritMul => IsEvolved(PassiveId.Keskinlik) ? PasifEvrimInfo.OlumculKritik : 2f;
        /// <summary>Can çalma çarpanı (Vampir).</summary>
        public float LifeStealMul => IsEvolved(PassiveId.KanEmici) ? PasifEvrimInfo.VampirCarpan : 1f;
        /// <summary>Kristalin çift değerde olma şansı (Bilge Ruh).</summary>
        public float GemDoubleChance => IsEvolved(PassiveId.Bilgelik) ? PasifEvrimInfo.BilgeCiftKristal : 0f;
        /// <summary>Düşüş yerçekimi çarpanı (Süzülme).</summary>
        public float FallGravityMul => IsEvolved(PassiveId.UzunAtlayis) ? PasifEvrimInfo.SuzulmeYercekimi : 1f;
        /// <summary>Havadayken eklenen hasar (Süzülme).</summary>
        public float AirDamage => IsEvolved(PassiveId.UzunAtlayis) ? PasifEvrimInfo.SuzulmeHavaHasari : 0f;

        /// <summary>Yenilenme çarpanı: Anka Kanı'yla 2 kat, can eşiğin altındayken 4 kat.</summary>
        public float RegenMul(float healthFraction) => !IsEvolved(PassiveId.Yenilenme) ? 1f
            : healthFraction < PasifEvrimInfo.AnkaEsik ? PasifEvrimInfo.AnkaDusukCarpan : PasifEvrimInfo.AnkaCarpan;

        /// <summary>Alınan hasar çarpanı: Rüzgâr Adımı hareket ederken azaltır.</summary>
        public float IncomingMul(bool moving) => moving && IsEvolved(PassiveId.Ceviklik) ? PasifEvrimInfo.RuzgarHareketHasari : 1f;
        public int EvolvedPassiveCount => evolvedPassives.Count;

        /// <summary>Kart havuzundaki pasifler (Atılganlık kaldırıldı: atılma artık haklarla sınırlı).</summary>
        public static bool Havuzda(PassiveId id) => id != PassiveId.Atilganlik;
        /// <summary>Evrimin eklediği mermi sayısı (evrimleşmemişse 0).</summary>
        public int EvoCount(SkillId id) => IsEvolved(id) ? EvolutionInfo.CountBonus(id) : 0;
        public int EvoPierce(SkillId id) => IsEvolved(id) ? EvolutionInfo.PierceBonus(id) : 0;
        public float EvoCooldown(SkillId id) => IsEvolved(id) ? EvolutionInfo.CooldownMul(id) : 1f;
        public float EvoArea(SkillId id) => IsEvolved(id) ? EvolutionInfo.AreaMul(id) : 1f;
        public void AddSkillDamage(SkillId id, float a) { if (a > 0f) skillDamage[id] = SkillBonus(id) + a; }

        // ---------- temel ekleyiciler ----------
        public void AddDamage(float a) => DamageMul += a;
        public void AddArea(float a) => AreaMul += a;
        public void AddCooldown(float a) => CooldownMul *= 1f - a;
        public void AddMoveSpeed(float a) => MoveSpeed *= 1f + a;
        public void AddMaxHealth(float a) => MaxHealth += a;
        public void AddMagnet(float a) => MagnetRadius *= 1f + a;
        public void AddCrit(float a) => CritChance = Math.Min(1f, CritChance + a);
        /// <summary>Zırh çarpımsal birikir: iki %10 = %19; üst sınır <see cref="MaxArmor"/>.</summary>
        public void AddArmor(float a) => Armor = Math.Min(MaxArmor, 1f - (1f - Armor) * (1f - a));
        public void AddXp(float a) => XpMul += a;
        public void AddLuck(float a) => Luck += a;
        public void AddRegen(float a) => Regen += a;

        /// <summary>Pasifin temel (sıradan nadirlikteki) etkisi; kart nadirliği bununla çarpılır.</summary>
        public static float BaseAmount(PassiveId id) => id switch
        {
            PassiveId.Guc => 0.15f,
            PassiveId.Ceviklik => 0.10f,
            PassiveId.Genislik => 0.12f,
            PassiveId.SeriEl => 0.08f,
            PassiveId.Dayaniklilik => 20f,
            PassiveId.Keskinlik => 0.05f,
            PassiveId.Zirh => 0.06f,
            PassiveId.Yenilenme => 0.4f,
            PassiveId.Bilgelik => 0.12f,
            PassiveId.Talih => 0.12f,
            PassiveId.KanEmici => 0.012f,
            PassiveId.DevAvcisi => 0.12f,
            PassiveId.Yaylanma => 0.15f,
            PassiveId.UzunAtlayis => 0.15f,
            PassiveId.OfkeAtesi => 0.25f,
            _ => 0.30f,
        };

        /// <summary>Pasifi bir seviye yükseltir; etki <paramref name="multiplier"/> ile çarpılır (kart nadirliği). En üst seviyedeyse false.</summary>
        public bool Apply(PassiveId id, float multiplier = 1f)
        {
            int lv = LevelOf(id);
            if (lv >= PassiveMaxLevel || !Havuzda(id)) return false;
            levels[id] = lv + 1;
            float a = BaseAmount(id) * multiplier;
            passiveTotals[id] = (passiveTotals.TryGetValue(id, out var t) ? t : 0f) + a;
            switch (id)
            {
                case PassiveId.Guc: AddDamage(a); break;
                case PassiveId.Ceviklik: AddMoveSpeed(a); break;
                case PassiveId.Genislik: AddArea(a); break;
                case PassiveId.SeriEl: AddCooldown(a); break;
                case PassiveId.Dayaniklilik: AddMaxHealth(a); break;
                case PassiveId.Miknatis: AddMagnet(a); break;
                case PassiveId.Keskinlik: AddCrit(a); break;
                case PassiveId.Zirh: AddArmor(a); break;
                case PassiveId.Yenilenme: AddRegen(a); break;
                case PassiveId.Bilgelik: AddXp(a); break;
                case PassiveId.Talih: AddLuck(a); break;
                case PassiveId.KanEmici: LifeSteal += a; break;
                case PassiveId.DevAvcisi: BigGameDamage += a; break;
                case PassiveId.Yaylanma: JumpHeightMul += a; break;
                case PassiveId.UzunAtlayis: AirSpeedMul += a; break;
                case PassiveId.OfkeAtesi: RageGainMul += a; break;
            }
            return true;
        }

        /// <summary>Eşyanın bir yığınının etkisini uygular.</summary>
        public void ApplyItem(ItemId id)
        {
            switch (id)
            {
                case ItemId.KeskinKilic: AddDamage(0.10f); break;
                case ItemId.KristalKalp: AddMaxHealth(25f); break;
                case ItemId.BilgeKitabi: AddXp(0.15f); break;
                case ItemId.MiknatisTasi: AddMagnet(0.25f); break;
                case ItemId.RuzgarCizmesi: AddMoveSpeed(0.08f); break;
                case ItemId.EjderKalkani: AddArmor(0.08f); break;
                case ItemId.KumSaati: AddCooldown(0.07f); break;
                case ItemId.KadimAsa: AddArea(0.10f); break;
                case ItemId.DumanBombasi: DashCooldownMul *= 0.8f; break;
                case ItemId.YesilIksir: AddRegen(0.6f); break;
                case ItemId.KanKupasi: KillHealChance = Math.Min(1f, KillHealChance + 0.08f); break;
                case ItemId.AvciSadagi: ExtraProjectiles++; break;
                case ItemId.Arbalet: AddCrit(0.08f); break;
                case ItemId.SansAsasi: AddLuck(0.20f); break;
                case ItemId.OfkeBaltasi: LowHealthDamage += 0.35f; break;
                case ItemId.KorTasi: DurationMul += 0.3f; break;
                case ItemId.KizilDis: LifeSteal += 0.03f; break;
                case ItemId.KanatliCizme: AirJumps = Math.Min(MaxAirJumps, AirJumps + 1); break;
                case ItemId.KemikZirh: AddMaxHealth(15f); AddArmor(0.03f); break;
                case ItemId.GezginFeneri: AddMagnet(0.20f); AddXp(0.06f); break;
                case ItemId.TitanKemeri: AddDamage(0.08f); AddMaxHealth(10f); break;
                case ItemId.KorKalbi: KillBlastChance = Math.Min(0.3f, KillBlastChance + 0.10f); break;
                case ItemId.FirtinaMuhru: AddCooldown(0.10f); AddArea(0.10f); break;
                case ItemId.KulMuskasi: RageGainMul += 0.15f; RageRadiusMul = Math.Min(1.75f, RageRadiusMul + 0.25f); break;
                case ItemId.GolgePelerini: PostDashDamage += 0.25f; break;
                case ItemId.KanTasi: BloodMoonDamage += BloodMoonDamage <= 0f ? 0.3f : 0.15f; break;
                case ItemId.BuzKalbi: FrostHeartSlow = FrostHeartSlow <= 0f ? 2.5f : FrostHeartSlow + 0.75f; break;
                case ItemId.KoruyucuKalkan:
                    ShieldInterval = ShieldInterval <= 0f ? ShieldBaseInterval : Math.Max(6f, ShieldInterval - 2f);
                    break;
            }
        }

        /// <summary>Sunak kutsamasını uygular; miktar = temel × nadirlik çarpanı.</summary>
        public float ApplyBoon(BoonId id, float multiplier = 1f)
        {
            float a = BoonInfo.BaseAmount(id) * (id == BoonId.Atilma ? 1f : multiplier); // hak sayısı nadirlikle artmaz
            boonTotals[id] = (boonTotals.TryGetValue(id, out var t) ? t : 0f) + a;
            switch (id)
            {
                case BoonId.Hasar: AddDamage(a); break;
                case BoonId.Can: AddMaxHealth(a); break;
                case BoonId.Hiz: AddMoveSpeed(a); break;
                case BoonId.Alan: AddArea(a); break;
                case BoonId.Bekleme: AddCooldown(a); break;
                case BoonId.Kritik: AddCrit(a); break;
                case BoonId.Tecrube: AddXp(a); break;
                case BoonId.Yenilenme: AddRegen(a); break;
                case BoonId.Zirh: AddArmor(a); break;
                case BoonId.Sans: AddLuck(a); break;
                case BoonId.Miknatis: AddMagnet(a); break;
            }
            return a;
        }
    }
}
