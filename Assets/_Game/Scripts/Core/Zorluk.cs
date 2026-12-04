using System;

namespace KulSunagi
{
    /// <summary>Koşu zorluğu. Canavar hasarı hiçbir zorlukta değişmez.</summary>
    public enum Zorluk { Kolay, Normal, Zor, Kabus }

    /// <summary>Zorluk tablosu (tasarım 2026-11-27). Normal her yerde ×1.</summary>
    public static class ZorlukKurallari
    {
        // Can ve kalabalık 0. dakikadaki değerden 15. dakikadakine doğrusal tırmanır (Harun: Kâbus daha hızlı sertleşsin).
        static readonly float[] hp0 = { 0.7f, 1f, 1.2f, 1.5f };
        static readonly float[] hp15 = { 0.7f, 1f, 2f, 3.5f };
        static readonly float[] spawn0 = { 0.75f, 1f, 1.15f, 1.3f };
        static readonly float[] spawn15 = { 0.75f, 1f, 1.5f, 2f };
        /// <summary>Tırmanışın bittiği an (sn); sonrası sabit.</summary>
        public const float RampEnd = 900f;
        /// <summary>Zorluk ne derse desin aynı anda en fazla bu kadar canlı canavar (performans).</summary>
        public const int MaxAliveCap = SpawnSchedule.EnCokCanli;
        static readonly float[] elite = { 1.3f, 1f, 0.75f, 0.55f };
        static readonly int[] affix = { 0, 0, 1, 2 };
        static readonly float[] kul = { 0.6f, 1f, 1.5f, 2.2f };
        static readonly string[] ad = { "Kolay", "Normal", "Zor", "Kâbus" };

        static int I(Zorluk z) => Math.Max(0, Math.Min(3, (int)z));

        static float Ramp(float[] a, float[] b, Zorluk z, float t)
        {
            float k = Math.Max(0f, Math.Min(1f, t / RampEnd));
            return a[I(z)] + (b[I(z)] - a[I(z)]) * k;
        }

        public static float HpMul(Zorluk z, float t) => Ramp(hp0, hp15, z, t);

        /// <summary>Boss ve ara boss canı zorluğa göre (Harun 2026-12-04): Kâbus tam, aşağı doğru kademeli. Genel can çarpanını almazlar.</summary>
        static readonly float[] bossCan = { 0.40f, 0.55f, 0.75f, 1.00f };
        public static float BossCanMul(Zorluk z) => bossCan[I(z)];

        /// <summary>Doğan düşmana uygulanan genel zorluk canı; büyük bosslar almaz (onların çarpanı BossCanMul).</summary>
        public static float DusmanCanMul(EnemyKind k, Zorluk z, float t) => EnemyRules.IsBoss(k) ? 1f : HpMul(z, t);
        /// <summary>Doğum hızı ve canlı sınırı çarpanı.</summary>
        public static float SpawnMul(Zorluk z, float t) => Ramp(spawn0, spawn15, z, t);
        /// <summary>Elitler arası süre çarpanı (küçük = sık).</summary>
        public static float EliteIntervalMul(Zorluk z) => elite[I(z)];
        /// <summary>İlk elitin geldiği saniye (sonrakiler gibi zorlukla çarpılır).</summary>
        public static float IlkElit(Zorluk z) => (float)Math.Round(60f * elite[I(z)], 2);
        public static int ExtraAffixes(Zorluk z) => affix[I(z)];
        public static float KulMul(Zorluk z) => kul[I(z)];
        public static string Ad(Zorluk z) => ad[I(z)];

        public static int MaxAlive(float t, Zorluk z) => Math.Min(Math.Max(MaxAliveCap, SpawnSchedule.MaxAliveAt(t)), (int)(SpawnSchedule.MaxAliveAt(t) * SpawnMul(z, t)));

        /// <summary>Koşu Külü (başarım Külü hariç) zorlukla çarpılır.</summary>
        public static int Kul(int earned, Zorluk z) => (int)Math.Round(earned * KulMul(z));

        /// <summary>Zorluk kartındaki kısa açıklama (satır satır).</summary>
        public static string Aciklama(Zorluk z) => I(z) switch
        {
            0 => "Daha az canavar\nCanavarlar daha az dayanıklı\nElitler seyrek\nKül ×0,6",
            1 => "Dengeli deneyim\nÖnerilen\n\nKül ×1",
            2 => "Zamanla sertleşir\nCanavarlar daha kalabalık, daha dayanıklı\nElitler sık, 1 ek özellikli\nKül ×1,5",
            _ => "Zamanla çok hızlı sertleşir\n15. dakikada can ×3,5, kalabalık ×2\nElitler çok sık, 2 ek özellikli\nKül ×2,2",

        };

        /// <summary>Koşu içi HUD'da gösterilecek ad; Normal'de boş.</summary>
        public static string HudLabel(Zorluk z) => Ad(z);

        /// <summary>Kayıttaki sayı; bozuksa Normal.</summary>

        public static Zorluk FromSaved(int v) => v >= 0 && v <= 3 ? (Zorluk)v : Zorluk.Normal;
    }
}
