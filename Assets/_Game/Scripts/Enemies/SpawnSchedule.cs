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
        public const int MaxAlive = 380;

        /// <summary>Güçlenme basamağı süresi.</summary>
        public const float StepLength = 30f;
        /// <summary>Boss gelmeden önceki, yalnız elitlerin geldiği süre.</summary>
        public const float EliteWindow = 60f;
        /// <summary>Elit döneminde elitler arası süre.</summary>
        public const float EliteWindowInterval = 12f;
        /// <summary>Normal dönemde elitler arası süre: ilk 10 dakika 60 sn, sonra kısalır (en az 30 sn).</summary>
        public static float EliteInterval(float t) => Math.Max(30f, 60f - Math.Max(0f, t - 600f) / 30f);

        /// <summary>Zamana göre doğacak tür (r: 0-1 rastgele). Başta yalnız iskelet, sonra çeşitlenir.</summary>
        public static EnemyKind PickKind(float t, float r)
        {
            if (t > 100f && r < 0.07f) return EnemyKind.Mage;
            if (t > 270f && r < 0.13f) return EnemyKind.Archer;
            if (t > 60f && r < 0.20f) return EnemyKind.Scorpion;
            if (t > 150f && r < 0.27f) return EnemyKind.Exploder;
            if (t > 210f && r < 0.33f) return EnemyKind.ShieldBearer;
            if (t > 70f && r < 0.43f) return EnemyKind.Bug;
            if (t > 45f && r < 0.54f) return EnemyKind.Spider;
            if (t > 20f && r < 0.66f) return EnemyKind.Rogue;
            if (t > EnemyRules.KnightFrom && r < 0.71f) return EnemyKind.Knight;
            return EnemyKind.Minion;
        }

        public static int Step(float t) => Math.Max(0, (int)(t / StepLength));

        /// <summary>Saniyedeki doğmanın üst sınırı.</summary>
        public const float MaxSpawnRate = 60f;

        /// <summary>Saniyedeki doğma: 0'da 1.5, 5. dk 14, 10. dk 26.5, 14. dk 36; sonra dakikada +1.5 (en fazla 60).</summary>
        public static float SpawnsPerSecond(float t)
        {
            if (t <= 840f) return Math.Min(36f, 1.5f + t / 24f);
            return Math.Min(MaxSpawnRate, 36f + (t - 840f) / 40f);
        }

        /// <summary>Canlı düşman sınırı: 15. dakikaya kadar 380, sonra dakikada +8 (en fazla 560).</summary>
        public static int MaxAliveAt(float t) => t <= 900f ? MaxAlive : Math.Min(560, MaxAlive + (int)((t - 900f) / 60f) * 8);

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
        public const float EndlessBossAdds = 0.25f;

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

        public static EnemyKind Kind(int i) => (i % 4) switch
        {
            0 => EnemyKind.Minion,
            1 => EnemyKind.Bug,
            2 => EnemyKind.Rogue,
            _ => EnemyKind.Spider,
        };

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

        /// <summary>Ağır vuranların iki temas vuruşu arası en az süre (sıradanlar yalnız oyuncu dokunulmazlığıyla sınırlı).</summary>
        public static float ContactCooldown(EnemyKind kind, bool champion) => champion && kind != EnemyKind.Elite ? 1.1f : kind switch
        {
            EnemyKind.Elite => champion ? 1.1f : 0.9f,
            EnemyKind.Boss => 1.1f,
            EnemyKind.Dragon => 1.2f,
            EnemyKind.Scorpion => 0.9f,
            EnemyKind.Knight => 0.8f,
            _ => 0f,
        };

        /// <summary>Kurt Şövalye: bu saniyeden sonra gelir; bu mesafede durup gerilir, sonra düz bir çizgide atılır.</summary>
        public const float KnightFrom = 360f;
        public const float KnightChargeRange = 9f, KnightWindup = 0.8f, KnightDashTime = 0.55f, KnightDashSpeed = 15f, KnightCooldown = 4.5f;
        /// <summary>Atılırken çarpan şövalyenin hasar katı.</summary>
        public const float KnightChargeDamage = 1.6f;
        public static bool KnightCanCharge(float distance, float attackTimer) => attackTimer <= 0f && distance < KnightChargeRange && distance > 2f;

        /// <summary>Akrep kuyruk vuruşunun menzil çarpanı (Kor Akrebi daha geniş vurur).</summary>
        public static float ScorpionReach(bool champion) => champion ? 2f : 1f;
        /// <summary>Akrep kuyruk vuruşu temas hasarının bu katı.</summary>
        public static float ScorpionSlamMul(bool champion) => champion ? 1f : 1.8f;

        /// <summary>Kemik Lordu ve Kül Ejderhası: zamanla ölçeklenmez, bölge çarpanı almaz, itilmez.</summary>
        public static bool IsBoss(EnemyKind kind) => kind == EnemyKind.Boss || kind == EnemyKind.Dragon;

        /// <summary>Kalkanlı iskelet önden gelen mermi hasarının bu kadarını alır.</summary>
        public const float ShieldBlock = 0.25f;

        /// <summary>Kalkan bu vuruşu keser mi: önden (facingDot = kalkanın yönü · vuruşun geldiği yön) ve alan/gök silahı değilse.</summary>
        public static bool ShieldBlocks(SkillId? source, float facingDot) =>
            source.HasValue && source.Value != SkillId.Halka && source.Value != SkillId.Yildirim && source.Value != SkillId.Alev && source.Value != SkillId.Meteor && facingDot > 0.35f;

        /// <summary>Buzla yavaşlayan düşmanın hız çarpanı: boss ve ara boss daha az yavaşlar.</summary>
        public static float SlowMul(EnemyKind kind, bool champion) => IsBoss(kind) ? 0.8f : champion ? 0.7f : 0.55f;

        /// <summary>Dev Avcısı'nın ek hasar verdiği hedefler: elit, ara boss, boss.</summary>
        public static bool IsBigGame(EnemyKind kind, bool champion) => champion || kind == EnemyKind.Elite || IsBoss(kind);

        /// <summary>Kor Hortlağı: bu mesafede fitil yanar, bu sürede patlar, bu yarıçapı vurur.</summary>
        public const float FuseRange = 2.3f, FuseTime = 0.9f, BlastRadius = 3.2f;

        /// <summary>Canın beşte birinden büyük vuruş: ekranda belirgin uyarı.</summary>
        public static bool IsHeavyHit(float amount, float maxHealth) => amount >= maxHealth * 0.2f;
    }

    /// <summary>Kesirli doğma hızını tam sayılı doğma adedine çevirir, canlı sınırını aşmaz.</summary>
    public sealed class SpawnAccumulator
    {
        float acc;

        public int Tick(float dt, float t, int alive)
        {
            acc += dt * SpawnSchedule.SpawnsPerSecond(t);
            int n = (int)acc;
            acc -= n;
            int room = Math.Max(0, SpawnSchedule.MaxAliveAt(t) - alive);
            return Math.Min(n, room);
        }
    }
}
