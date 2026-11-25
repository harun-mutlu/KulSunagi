using System;

namespace KulSunagi
{
    /// <summary>Bölüm: 15 dakika, sonunda Kemik Lordu, yenince zafer. Sonsuz: süre yok, durmadan güçlenen dalgalar ve tekrarlayan bosslar.</summary>
    public enum RunMode { Bolum, Sonsuz }

    public enum BossKind { KemikLordu, KulEjderhasi }

    /// <summary>Modlara göre boss/ara boss zamanları ve güç ölçekleri (saf kurallar, test edilebilir).</summary>
    public static class ModeRules
    {
        /// <summary>Bölüm modunun süresi: final boss bu anda gelir.</summary>
        public const float StageLength = 900f;
        /// <summary>Bölüm modunda ara boss aralığı: 5:00 ve 10:00 (her biri bir bölgeyi kapatır).</summary>
        public const float StageMiniBoss = 300f;
        public const int StageMiniBossCount = 2;
        /// <summary>Sonsuz modda boss aralığı; ara bosslar bunların tam ortasında.</summary>
        public const float EndlessBossInterval = 600f;

        public static string Name(RunMode m) => m == RunMode.Sonsuz ? "Sonsuz Mod" : "Bölüm Modu";

        /// <summary>n'inci (0'dan) Kemik Lordu'nun geliş zamanı; yoksa sonsuz.</summary>
        public static float BossTime(RunMode m, int n) => m == RunMode.Sonsuz
            ? EndlessBossInterval * (n + 1)
            : n == 0 ? StageLength : float.PositiveInfinity;

        /// <summary>n'inci ara bossun zamanı; yoksa sonsuz.</summary>
        public static float MiniBossTime(RunMode m, int n) => m == RunMode.Sonsuz
            ? EndlessBossInterval * n + EndlessBossInterval * 0.5f
            : n < StageMiniBossCount ? StageMiniBoss * (n + 1) : float.PositiveInfinity;

        /// <summary>Sonsuz modda her yeni Kemik Lordu daha dayanıklı (zamanla gelen güçlenmeye ek olarak).</summary>
        /// <summary>Bot testi: 30. dakikadaki boss 2.5 dk sürüyordu; ek can artışı 0.6'dan 0.35'e indi.</summary>
        public static float BossHealthScale(int n) => 1f + 0.35f * n;

        /// <summary>Bölüm finalindeki bossların ek can çarpanı: 15. dakikada 6 silahlı tipik kurulum
        /// Kemik Lordu'nu 11 sn'de, ejderhayı 22 sn'de eritiyordu (hedef: ~30 sn ve ~45-60 sn).</summary>
        public static float StageBossHealthMul(RunMode m, BossKind k) => m != RunMode.Bolum ? 1f : k == BossKind.KulEjderhasi ? 2f : 2.2f;

        /// <summary>Ara boss: aynı anki elitin bu kadar katı can.</summary>
        public const float MiniBossHealth = 9f;
        public const float MiniBossScale = 1.55f;
        /// <summary>Ara bossun boyu türüne göre (küçük modeller daha çok büyür).</summary>
        public static float MiniBossScaleFor(EnemyKind k) => k switch
        {
            EnemyKind.Spider => 2.6f,
            EnemyKind.Scorpion => 2.1f,
            _ => MiniBossScale,
        };
        /// <summary>Örümcek Anası her bu kadar saniyede bu kadar yavru döker.</summary>
        public const float BroodInterval = 5.5f;
        public const int BroodCount = 4;
        /// <summary>Ara bossun temas hasarı, aynı anki elitin bu katı (eskiden 1.5: 5. dakikada iki vuruşta öldürüyordu).</summary>
        public const float MiniBossDamage = 1f;
        public const string MiniBossName = "Ruh Ayısı Devi";

        /// <summary>Bölüm finali: önce Kemik Lordu, o düşünce Kül Ejderhası.</summary>
        public const int StageBossCount = 2;
        /// <summary>Bölümde Kemik Lordu düştükten kaç saniye sonra ejderha uyanır (uyarı dahil).</summary>
        public const float FollowUpDelay = 9f;

        /// <summary>n'inci (0'dan) bossun türü. Sonsuzda sırayla.</summary>
        public static BossKind BossKindAt(RunMode m, int n) => m == RunMode.Bolum
            ? (n == 0 ? BossKind.KemikLordu : BossKind.KulEjderhasi)
            : (n % 2 == 0 ? BossKind.KemikLordu : BossKind.KulEjderhasi);

        public static string BossTitle(BossKind k) => k == BossKind.KulEjderhasi ? "Kül Ejderhası" : "Kemik Lordu";

        /// <summary>n'inci boss bölümün son bossu mu (ölünce zafer).</summary>
        public static bool IsFinalBoss(RunMode m, int n) => m == RunMode.Bolum && n == StageBossCount - 1;

        /// <summary>Toplam <paramref name="defeated"/> boss yenildiğinde koşu biter mi (bölüm modunda zafer).</summary>
        public static bool BossEndsRun(RunMode m, int defeated) => m == RunMode.Bolum && defeated >= StageBossCount;

        public static string FormatTime(float seconds)
        {
            int s = Math.Max(0, (int)seconds);
            return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
        }
    }
}
