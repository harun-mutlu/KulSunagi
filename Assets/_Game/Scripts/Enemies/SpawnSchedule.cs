using System;

namespace KulSunagi
{
    public enum SpawnPhase { Normal, ElitesOnly, Boss, Done }

    /// <summary>
    /// Zamana göre düşman doğma hızı ve güçlenme. 15 dakikalık bölüme göre ayarlı; sonsuz modda aynı eğri durmadan sürer.
    /// Güç 30 saniyelik basamaklarla artar ve basamaklar giderek büyür (oyuncu da zamanla katlanarak güçlendiği için).
    /// </summary>
    public static class SpawnSchedule
    {
        /// <summary>Büyük harita (Faz 7): doğum hızı ve canlı sınırı eskisinin 1,6 katı.</summary>
        public const float Kalabalik = 1.6f;
        /// <summary>15. dakikaya kadar canlı sınırı (380 × 1,6).</summary>
        public const int MaxAlive = 608;
        /// <summary>Canlı sınırının en çok çıkabileceği değer (560 × 1,6).</summary>
        public const int EnCokCanli = 896;

        /// <summary>Güçlenme basamağı süresi.</summary>
        public const float StepLength = 30f;
        /// <summary>Boss gelmeden önceki, yalnız elitlerin geldiği süre.</summary>
        public const float EliteWindow = 60f;
        /// <summary>Elit döneminde elitler arası süre.</summary>
        public const float EliteWindowInterval = 12f;
        /// <summary>Normal dönemde elitler arası süre: ilk 10 dakika 60 sn, sonra kısalır (en az 30 sn).</summary>
        public static float EliteInterval(float t) => Math.Max(30f, 60f - Math.Max(0f, t - 600f) / 30f);

        /// <summary>
        /// Bölgeye ve zamana göre doğacak tür (r: 0-1 rastgele). Lav kendi havuzunu kullanır (balçık taban, eşikle açılan
        /// akrep, Kor Ruhu, Kor Hortlağı, golem); Orman ve Mezarlık başta yalnız iskelet, sonra çeşitlenir.
        /// </summary>
        public static EnemyKind PickKind(RegionId region, float t, float r)
        {
            if (region == RegionId.LavSunagi)
            {
                if (t > 60f && r < 0.15f) return EnemyKind.Scorpion;
                if (t > 100f && r >= 0.15f && r < 0.30f) return EnemyKind.EmberSpirit;
                if (t > 150f && r >= 0.30f && r < 0.43f) return EnemyKind.Exploder;
                if (t > 210f && r >= 0.43f && r < 0.55f) return EnemyKind.ObsidianGolem;
                return EnemyKind.MagmaSlime;
            }
            if (t > 100f && r < 0.07f) return EnemyKind.Mage;
            if (t > 270f && r < 0.13f) return EnemyKind.Archer;
            if (t > 210f && r < 0.33f) return EnemyKind.ShieldBearer;
            if (t > 70f && r < 0.43f) return EnemyKind.Bug;
            if (t > 45f && r < 0.54f) return EnemyKind.Spider;
            if (t > 20f && r < 0.66f) return EnemyKind.Rogue;
            if (t > EnemyRules.KnightFrom && r < 0.71f) return EnemyKind.Knight;
            return EnemyKind.Minion;
        }

        public static int Step(float t) => Math.Max(0, (int)(t / StepLength));

        /// <summary>Saniyedeki doğmanın üst sınırı.</summary>
        public const float MaxSpawnRate = 60f * Kalabalik;

        /// <summary>Saniyedeki doğma (1,6 kat): 0'da 2.4, 5. dk 22.4, 10. dk 42.4, 14. dk 57.6; sonra dakikada +2.4 (en fazla 96).</summary>
        public static float SpawnsPerSecond(float t)
        {
            float s = t <= 840f ? Math.Min(36f, 1.5f + t / 24f) : 36f + (t - 840f) / 40f;
            return Math.Min(MaxSpawnRate, s * Kalabalik);
        }

        /// <summary>Canlı düşman sınırı: 15. dakikaya kadar 608, sonra dakikada +13 (en fazla 896).</summary>
        public static int MaxAliveAt(float t) => t <= 900f ? MaxAlive : Math.Min(EnCokCanli, MaxAlive + (int)((t - 900f) / 60f) * 13);

        /// <summary>
        /// 15. dakikadan sonraki (yalnız Sonsuz) ek güçlenme: dakikada +%12 can (%5 ile orta beceri bot 20-25. dakikada 6 darbe alıyordu).
        /// Bot testi: eski eğriyle 17. dakikadan sonra kurulum düşmanları sahaya varmadan eritiyor, 18 dakikada 14 darbe alınıyordu.
        /// </summary>
        public static float EndlessSurge(float t) => t <= 900f ? 1f : 1f + 0.12f * (t - 900f) / 60f;

        /// <summary>Düşman canı: 5. dk ≈2.65x, 10. dk ≈5.0x, 15. dk ≈8.65x; sonsuz modda katlanarak ve ek dalgalanmayla sürer.
        /// (Bot testi: orta beceriyle bile düşmanlar oyuncuya varamadan ölüyordu; kare terimi 0.0035 → 0.0045.)</summary>
        public static float HealthMultiplier(float t) => BaseHealthMultiplier(t) * EndlessSurge(t);

        /// <summary>Ek dalgalanma olmadan can eğrisi (bossların ölçeği bunu kullanır; tek hedefte dalgalanma dövüşü uzatıyordu).</summary>
        public static float BaseHealthMultiplier(float t)
        {
            int s = Step(t);
            return 1f + 0.12f * s + 0.0045f * s * s;
        }

        /// <summary>Düşman hasarı: 5. dk 1.68x, 15. dk ≈3.5x; sonra dakikada +%5 ek.
        /// (0.07/0.001 denendi: orta beceri bot 5-6. dakikada ölüyordu.)</summary>
        public static float DamageMultiplier(float t)
        {
            int s = Step(t);
            float d = 1f + 0.06f * s + 0.0008f * s * s;
            return t <= 900f ? d : d * (1f + 0.05f * (t - 900f) / 60f);
        }

        /// <summary>Sonsuz modda boss sahadayken normal doğmanın bu kadarı sürer (bossla tek başına uzun, boş dövüşler olmasın).</summary>
        /// <summary>Normal doğum boss öncesi ve boss sahadayken de tam hızda sürer (harita boşalmasın); yalnız koşu bitince durur.</summary>
        public static bool NormalSpawnsIn(SpawnPhase p) => p != SpawnPhase.Done;


        /// <summary>
        /// Boss'a 1 dakika kala yalnız elitler; boss sahadayken hiç doğma yok; koşunun son bossu öldüyse hiç doğma yok.
        /// <paramref name="nextBoss"/> sıradaki bossun zamanı (yoksa sonsuz).
        /// </summary>
        public static SpawnPhase Phase(float t, float nextBoss, bool bossOnField, bool finished)
        {
            if (finished) return SpawnPhase.Done;
            if (bossOnField) return SpawnPhase.Boss;
            if (t >= nextBoss - EliteWindow) return SpawnPhase.ElitesOnly;
            return SpawnPhase.Normal;
        }
    }

    public enum SwarmShape { Arc, Ring }

    /// <summary>
    /// Sürü dalgaları: 1:15'ten başlayıp her 75 saniyede bir, 3 saniye uyarıyla tek türden kalabalık bir grup.
    /// İki dalga tek yönden yay halinde gelir, her üçüncüsü oyuncuyu çember gibi sarar.
    /// </summary>
    public static class SwarmSchedule
    {
        public const float First = 75f, Interval = 75f, Warning = 3f;
        public const int MaxCount = 120;
        /// <summary>Sürü canlı sınırının bu kadar üstüne çıkabilir.</summary>
        public const int Headroom = 150;
        /// <summary>Sürü düşmanlarının can ve hız çarpanı.</summary>
        public const float HealthMul = 0.7f, SpeedMul = 1.15f;

        public static float Time(int i) => First + Interval * i;
        public static int Count(int i) => Math.Min(MaxCount, 24 + 8 * Math.Max(0, i));
        public static SwarmShape Shape(int i) => i % 3 == 2 ? SwarmShape.Ring : SwarmShape.Arc;

        public static EnemyKind Kind(RegionId region, int i) => region == RegionId.LavSunagi
            ? (i % 4) switch { 1 => EnemyKind.Scorpion, 2 => EnemyKind.Exploder, _ => EnemyKind.MagmaSlime }
            : (i % 4) switch
        {
            0 => EnemyKind.Minion,
            1 => EnemyKind.Bug,
            2 => EnemyKind.Rogue,
            _ => EnemyKind.Spider,
        };

        /// <summary>Sürü uyarısı (yön yazılmaz).</summary>
        public const string Uyari = "SÜRÜ GELİYOR";

        /// <summary>Ekrana göre yön (x sağ, y yukarı).</summary>
        public static string DirectionName(float x, float y) => Math.Abs(x) > Math.Abs(y)
            ? (x > 0f ? "sağdan" : "soldan")
            : (y > 0f ? "yukarıdan" : "aşağıdan");
    }

    /// <summary>Düşman temas kuralları.</summary>
    public static class EnemyRules
    {
        /// <summary>Sıradan elitin n'inci (1'den) öldürülüşü sandık düşürür mü: ilki ve sonra her ikincisi.</summary>
        public static bool EliteDropsChest(int n) => n % 2 == 1;

        /// <summary>Ölünce kaç sandık düşer. Ara boss türü ne olursa olsun (ayı, örümcek, akrep) her zaman 2;
        /// sıradan elit her ikincide 1. eliteKillNo: sıradan elitin kaçıncı öldürülüşü (1'den), elit değilse yok sayılır.</summary>
        public static int ChestsOnDeath(EnemyKind kind, bool champion, int eliteKillNo)
        {
            if (champion) return 2;
            return IsElite(kind) && EliteDropsChest(eliteKillNo) ? 1 : 0;
        }

        /// <summary>Ağır vuranların iki temas vuruşu arası en az süre (sıradanlar yalnız oyuncu dokunulmazlığıyla sınırlı).</summary>
        public static float ContactCooldown(EnemyKind kind, bool champion) => champion && kind != EnemyKind.Elite ? 1.1f : kind switch
        {
            EnemyKind.Elite => champion ? 1.1f : 0.9f,
            EnemyKind.Boss => 1.1f,
            EnemyKind.Dragon => 1.2f,
            EnemyKind.Scorpion => 0.9f,
            EnemyKind.Knight => 0.8f,
            EnemyKind.Hound => 0.9f,
            EnemyKind.MagmaGiant => 1.1f,
            _ when IsElite(kind) => 0.9f,
            _ => 0f,
        };

        /// <summary>Elit sayılanlar: üç bölgenin üçer elitesi (sandık, Kül Öfkesi, Dev Avcısı, harita işareti).</summary>
        public static bool IsElite(EnemyKind kind) => kind switch
        {
            EnemyKind.Elite or EnemyKind.Hound or EnemyKind.KorAkrebi or EnemyKind.BlightQueen or EnemyKind.ForestTroll
                or EnemyKind.MushroomGiant or EnemyKind.FrostStalker or EnemyKind.FrozenKing or EnemyKind.ShroudWraith => true,
            _ => false,
        };

        /// <summary>Ekranın dışında kalan sürü bu kadar metrede en yüksek hıza çıkar.</summary>
        public const float CatchUpRamp = 20f, CatchUpMax = 3f;

        /// <summary>
        /// Yetişme hızı çarpanı: görünür alanda (oyuncuya <paramref name="visibleRadius"/> metreye kadar) 1,
        /// ekranın dışına çıktıkça yumuşakça <see cref="CatchUpMax"/>'a çıkar. Kaçan oyuncunun önü boş kalmasın.
        /// </summary>
        public static float CatchUp(float distance, float visibleRadius)
        {
            float k = UnityEngine.Mathf.Clamp01((distance - visibleRadius) / CatchUpRamp);
            return 1f + (CatchUpMax - 1f) * k * k * (3f - 2f * k);
        }

        /// <summary>Yalnız sürü hızlanır: boss, elit ve şampiyonlar kendi temposunda kalır.</summary>
        public static bool CatchUpApplies(EnemyKind kind, bool champion)
            => !champion && !IsElite(kind) && !IsBoss(kind);


        /// <summary>
        /// Kül Tazısı: lavdan doğmuş elit tazı. Uzaktan gerilip oyuncunun yerine sıçrar, indiği yeri kor patlamasıyla vurur.
        /// İşaretli halka sıçrayıştan önce belirir; atılmayla ya da kenara koşarak kaçılır.
        /// </summary>
        public static class HoundLeap
        {
            public const float MinRange = 3.5f, MaxRange = 11f, Windup = 0.5f, Flight = 0.5f, Cooldown = 4.5f, FirstDelay = 2f;
            public const float Radius = 2.6f, Height = 1.8f;
            /// <summary>İnişte oyuncunun bu kadar önünde durur (üstüne çıkmasın).</summary>
            public const float Stop = 1.1f;
            /// <summary>Kovalarken oyuncuyla arasında bıraktığı boşluk (yarıçapına ek).</summary>
            public const float BiteGap = 0.3f;

            /// <summary>Kovalama hızı çarpanı: dibine gelince durur, ısırma menzilinde bekler.</summary>
            public static float Approach(float distance, float radius) => distance > radius + BiteGap ? 1f : 0f;
            /// <summary>İniş patlaması temas hasarının bu katı.</summary>
            public const float DamageMul = 1.3f;

            public static bool CanStart(float distance, float timer) => timer <= 0f && distance > MinRange && distance < MaxRange;

            /// <summary>Uçuşun k (0..1) anındaki yüksekliği: kalkış ve inişte sıfır, ortada <see cref="Height"/>.</summary>
            public static float Arc(float k) => 4f * k * (1f - k) * Height;

            /// <summary>İniş noktası: oyuncunun <see cref="Stop"/> kadar önü, ama en fazla <see cref="MaxRange"/> uzağa.</summary>
            public static UnityEngine.Vector3 Landing(UnityEngine.Vector3 from, UnityEngine.Vector3 player)
            {
                var d = player - from; d.y = 0f;
                float m = d.magnitude;
                if (m < 0.0001f) return from;
                return from + d / m * UnityEngine.Mathf.Clamp(m - Stop, 0f, MaxRange);
            }
        }

        static readonly EnemyKind[] OrmanEliteleri = { EnemyKind.Elite, EnemyKind.ForestTroll, EnemyKind.MushroomGiant };
        static readonly EnemyKind[] MezarlikEliteleri = { EnemyKind.FrostStalker, EnemyKind.FrozenKing, EnemyKind.ShroudWraith };
        static readonly EnemyKind[] LavEliteleri = { EnemyKind.Hound, EnemyKind.KorAkrebi, EnemyKind.BlightQueen };

        /// <summary>Bölgenin üç elitesi (eşit şansla gelir). Dönen dizi değiştirilmemeli.</summary>
        public static EnemyKind[] ElitesOf(RegionId region) => region switch
        {
            RegionId.LavSunagi => LavEliteleri,
            RegionId.DonmusMezarlik => MezarlikEliteleri,
            _ => OrmanEliteleri,
        };

        public static EnemyKind PickElite(RegionId region, float roll) => ElitesOf(region)[Math.Min(2, Math.Max(0, (int)(roll * 3f)))];

        /// <summary>Kurt Şövalye: bu saniyeden sonra gelir; bu mesafede durup gerilir, sonra düz bir çizgide atılır.</summary>
        public const float KnightFrom = 360f;
        public const float KnightChargeRange = 9f, KnightWindup = 0.8f, KnightDashTime = 0.55f, KnightDashSpeed = 15f, KnightCooldown = 4.5f;
        /// <summary>Atılırken çarpan şövalyenin hasar katı.</summary>
        public const float KnightChargeDamage = 1.6f;

        /// <summary>Temas hasarı çarpanı: yalnız hücumdaki şövalye fazla vurur.</summary>
        public static float ContactMul(EnemyKind kind, float charge) => kind == EnemyKind.Knight && charge > 0f ? KnightChargeDamage : 1f;

        /// <summary>Havadaki tazı ısıramaz; vuruşunu inişte yapar.</summary>
        public static bool ContactHits(EnemyKind kind, bool airborne) => !(kind == EnemyKind.Hound && airborne);

        public static bool KnightCanCharge(float distance, float attackTimer) => attackTimer <= 0f && distance < KnightChargeRange && distance > 2f;

        /// <summary>Ruh Ayısı Devi'nin Yer Sarsıntısı: yakına gelince doğrulup yere vurur, dışa zıplanarak geçilen bir şok dalgası yayar.</summary>
        public static class BearSlam
        {
            public const float Range = 6f, Radius = 3.5f, Windup = 0.9f, Cooldown = 6.5f, FirstDelay = 2.5f;
            /// <summary>Vuruş hasarı temas hasarının bu katı; dalga bunun <see cref="ShockwaveRules.DamageMul"/> katı.</summary>
            public const float DamageMul = 1.2f;

            public static bool CanStart(float distance, float timer) => timer <= 0f && distance < Range;
        }

        /// <summary>Kor Akrebi'nin uzak saldırısı: oyuncunun yerine ve çevresine işaretli kor patlamaları yağdırır.</summary>
        public static class KorYagmuru
        {
            public const float FirstDelay = 3f, Interval = 7f, Range = 20f;
            public const int Count = 5;
            public const float Radius = 2.4f, Delay = UyariKurallari.EnAz, Stagger = 0.15f, Spread = 3.6f, DamageMul = 0.8f;

            /// <summary>k'inci patlamanın oyuncuya göre konumu: ilki tam üstünde, gerisi çevresinde halka.</summary>
            public static UnityEngine.Vector3 Offset(int k, float angle)
            {
                if (k <= 0) return UnityEngine.Vector3.zero;
                float a = angle + (k - 1) / (float)(Count - 1) * UnityEngine.Mathf.PI * 2f;
                return new UnityEngine.Vector3(UnityEngine.Mathf.Cos(a), 0f, UnityEngine.Mathf.Sin(a)) * Spread;
            }

            public static float DelayOf(int k) => Delay + k * Stagger;
        }

        /// <summary>Akrep kuyruk vuruşunun menzil çarpanı (Kor Akrebi daha geniş vurur).</summary>
        public static float ScorpionReach(bool champion) => champion ? 2f : 1f;
        /// <summary>Akrep kuyruk vuruşu temas hasarının bu katı.</summary>
        public static float ScorpionSlamMul(bool champion) => champion ? 1f : 1.8f;

        /// <summary>Kemik Lordu, Kül Ejderhası ve Magma Devi: zamanla ölçeklenmez, bölge çarpanı almaz, itilmez.</summary>
        public static bool IsBoss(EnemyKind kind) => kind == EnemyKind.Boss || kind == EnemyKind.Dragon || kind == EnemyKind.MagmaGiant;

        /// <summary>Kalkanlı iskelet önden gelen mermi hasarının bu kadarını alır.</summary>
        public const float ShieldBlock = 0.25f;

        /// <summary>Kalkan bu vuruşu keser mi: önden (facingDot = kalkanın yönü · vuruşun geldiği yön) ve alan/gök silahı değilse.</summary>
        public static bool ShieldBlocks(SkillId? source, float facingDot) =>
            source.HasValue && source.Value != SkillId.Halka && source.Value != SkillId.Yildirim && source.Value != SkillId.Alev && source.Value != SkillId.Meteor && source.Value != SkillId.Kasirga && source.Value != SkillId.Zincir && facingDot > 0.35f;

        /// <summary>Buzla yavaşlayan düşmanın hız çarpanı: boss ve ara boss daha az yavaşlar.</summary>
        public static float SlowMul(EnemyKind kind, bool champion) => IsBoss(kind) ? 0.8f : champion ? 0.7f : 0.55f;

        /// <summary>Dev Avcısı'nın ek hasar verdiği hedefler: elit, ara boss, boss.</summary>
        public static bool IsBigGame(EnemyKind kind, bool champion) => champion || IsElite(kind) || IsBoss(kind);


        /// <summary>Kor Hortlağı: bu mesafede fitil yanar, bu sürede patlar, bu yarıçapı vurur.</summary>
        public const float FuseRange = 2.3f, FuseTime = 0.9f, BlastRadius = 3.2f;

        /// <summary>Canın beşte birinden büyük vuruş: ekranda belirgin uyarı.</summary>
        public static bool IsHeavyHit(float amount, float maxHealth) => amount >= maxHealth * 0.2f;
    }

    /// <summary>Kesirli doğma hızını tam sayılı doğma adedine çevirir, canlı sınırını aşmaz.</summary>
    public sealed class SpawnAccumulator
    {
        float acc;

        public int Tick(float dt, float t, int alive, int maxAlive = -1)
        {
            acc += dt * SpawnSchedule.SpawnsPerSecond(t);
            int n = (int)acc;
            acc -= n;
            int room = Math.Max(0, (maxAlive >= 0 ? maxAlive : SpawnSchedule.MaxAliveAt(t)) - alive);

            return Math.Min(n, room);
        }
    }
}
