using System;

namespace KulSunagi
{
    /// <summary>Bölüm: iki ara boss, Kemik Lordu ve Kül Ejderhası (sıra BossSirasi'nda), Ejderha ölünce zafer. Sonsuz: süre yok, durmadan güçlenen dalgalar ve tekrarlayan bosslar.</summary>
    public enum RunMode { Bolum, Sonsuz }

    public enum BossKind { KemikLordu, KulEjderhasi, MagmaDevi }

    /// <summary>Sıradaki karşılaşma: ara boss ya da büyük boss.</summary>
    public enum Karsilasma { Yok, AraBoss, KemikLordu, KulEjderhasi }

    /// <summary>
    /// Boss sırası: bosslar üst üste gelmez. İlk karşılaşma 5:00'te, her karşılaşma bittikten (boss öldükten) 5 dk sonra sıradaki gelir.
    /// Bölüm: ara boss, ara boss, Kemik Lordu, Kül Ejderhası. Sonsuz: ara boss ve büyük boss sırayla (Lord, Ejderha, Lord ...).
    /// </summary>
    public static class BossSirasi
    {
        public const float IlkGelis = 300f;
        public const float Aralik = 300f;
        public const int BolumKarsilasma = 4;

        public static Karsilasma At(RunMode m, int k)
        {
            if (k < 0) return Karsilasma.Yok;
            if (m == RunMode.Bolum)
                return k switch { 0 => Karsilasma.AraBoss, 1 => Karsilasma.AraBoss, 2 => Karsilasma.KemikLordu, 3 => Karsilasma.KulEjderhasi, _ => Karsilasma.Yok };
            if (k % 2 == 0) return Karsilasma.AraBoss;
            return (k / 2) % 2 == 0 ? Karsilasma.KemikLordu : Karsilasma.KulEjderhasi;
        }

        public static bool BuyukBoss(Karsilasma c) => c == Karsilasma.KemikLordu || c == Karsilasma.KulEjderhasi;

        /// <summary>Bir karşılaşma bittikten sonra sıradakinin zamanı.</summary>
        public static float Sonraki(float bitis) => bitis + Aralik;

        /// <summary>Her karşılaşma anında bitseydi k'ıncısının zamanı (en erken).</summary>
        public static float Planli(int k) => IlkGelis + Aralik * k;

        /// <summary>Kaçıncı karşılaşma n'inci (0'dan) ara boss / büyük boss; yoksa -1.</summary>
        public static int Sira(RunMode m, int n, bool buyuk)
        {
            int say = 0;
            int ust = m == RunMode.Bolum ? BolumKarsilasma : 2 * n + 4;
            for (int k = 0; k < ust; k++)
            {
                var c = At(m, k);
                if (BuyukBoss(c) != buyuk || c == Karsilasma.Yok) continue;
                if (say++ == n) return k;
            }
            return -1;
        }
    }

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
        public static float BossTime(RunMode m, int n) { int k = BossSirasi.Sira(m, n, true); return k < 0 ? float.PositiveInfinity : BossSirasi.Planli(k); }

        /// <summary>n'inci ara bossun zamanı; yoksa sonsuz.</summary>
        public static float MiniBossTime(RunMode m, int n) { int k = BossSirasi.Sira(m, n, false); return k < 0 ? float.PositiveInfinity : BossSirasi.Planli(k); }

        /// <summary>Sonsuz modda her yeni Kemik Lordu daha dayanıklı (zamanla gelen güçlenmeye ek olarak).</summary>
        /// <summary>Bot testi: 30. dakikadaki boss 2.5 dk sürüyordu; ek can artışı 0.6'dan 0.35'e indi.</summary>
        public static float BossHealthScale(int n) => 1f + 0.35f * n;

        /// <summary>Bölüm finalindeki bossların ek can çarpanı: 15. dakikada 6 silahlı tipik kurulum
        /// Kemik Lordu'nu 11 sn'de, ejderhayı 22 sn'de eritiyordu (hedef: ~30 sn ve ~45-60 sn).</summary>
        public static float StageBossHealthMul(RunMode m, BossKind k) => m != RunMode.Bolum ? 1f : k == BossKind.KulEjderhasi ? 2f : 2.2f;

        /// <summary>Büyük bossların her modda ek canı: Kemik Lordu 2 kat (hedef 60-90 sn), Kül Ejderhası 3 kat (son boss).</summary>
        public static float BossHealthBuff(BossKind k) => k == BossKind.KulEjderhasi ? 3f : 2f;
        /// <summary>Büyük bossların boyu: Lord %35 büyük, Ejderha bugünün 1,8 katı.</summary>
        public static float BossSize(BossKind k) => k == BossKind.KulEjderhasi ? 1.8f : BossSizeUp;

        /// <summary>Ara boss: aynı anki elitin bu kadar katı can.</summary>
        /// <summary>Eskiden 9: ara boss bir elit kadar çabuk eriyordu (hedef 40-60 sn).</summary>
        public const float MiniBossHealth = 22f;
        /// <summary>Bosslar kalabalıkta kaybolmasın diye %35 büyüdü.</summary>
        public const float BossSizeUp = 1.35f;
        public const float MiniBossScale = 1.55f * BossSizeUp;
        /// <summary>Ara bossun boyu türüne göre (küçük modeller daha çok büyür).</summary>
        public static float MiniBossScaleFor(EnemyKind k) => k switch
        {
            EnemyKind.Spider => 2.6f * BossSizeUp,
            EnemyKind.Scorpion => 2.1f * BossSizeUp,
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

        /// <summary>
        /// n'inci (0'dan) bossun türü. Bölüm'de önce Magma Devi, sonra Kül Ejderhası (bölgeye bakmaz).
        /// Sonsuzda sırayla Lord ve Ejderha; Lord sırası Lav'a denk gelirse Magma Devi.
        /// </summary>
        public static BossKind BossKindAt(RunMode m, int n, RegionId region)
        {
            if (m == RunMode.Bolum) return n == 0 ? BossKind.MagmaDevi : BossKind.KulEjderhasi;
            if (n % 2 == 1) return BossKind.KulEjderhasi;
            return region == RegionId.LavSunagi ? BossKind.MagmaDevi : BossKind.KemikLordu;
        }

        /// <summary>Boss türünün sahadaki düşman türü.</summary>
        public static EnemyKind EnemyKindOf(BossKind k) => k switch
        {
            BossKind.KulEjderhasi => EnemyKind.Dragon,
            BossKind.MagmaDevi => EnemyKind.MagmaGiant,
            _ => EnemyKind.Boss,
        };

        public static string BossTitle(BossKind k) => k switch
        {
            BossKind.KulEjderhasi => "Kül Ejderhası",
            BossKind.MagmaDevi => "Magma Devi",
            _ => "Kemik Lordu",
        };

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
    /// <summary>Ara bossların iki ek saldırısı: uyarı çizgili hücum (oyuncunun üstünden geçer) ve kaçışı kesen işaret halkası.</summary>
    public static class MiniAttackRules
    {
        public const float ChargeFirst = 4f, ChargeCooldown = 8f, ChargeWindup = 1f;
        public const float ChargeMinRange = 5f, ChargeMaxRange = 24f, ChargeOvershoot = 8f;
        public const float ChargeSpeed = 24f, ChargeWidth = 2.4f, ChargeDamage = 1.5f;
        public const float MarksFirst = 9f, MarksCooldown = 10f, MarksRange = 30f;
        public const int MarkCount = 8;
        public const float MarkRingRadius = 4.5f, MarkRadius = 1.9f, MarkWindup = 1.3f, MarkDamage = 1.2f;

        /// <summary>Hücum bu karede oyuncuya çarptı mı: oyuncu (başlangıca göre) yol şeridinin içinde ve boss onun hizasını geçti.</summary>
        public static bool ChargeHits(UnityEngine.Vector3 rel, UnityEngine.Vector3 dir, float prev, float now, float bossRadius)
        {
            float along = rel.x * dir.x + rel.z * dir.z;
            float side = System.Math.Abs(rel.x * dir.z - rel.z * dir.x);
            return side < ChargeWidth * 0.5f + bossRadius * 0.5f && along >= prev - bossRadius && along <= now + bossRadius;
        }
    }
}
