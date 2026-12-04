using System;

namespace KulSunagi
{
    /// <summary>Tecrübe ve seviye takibi. İlk seviye 5 tecrübe ister, sonraki her seviye öncekinin 1.22 katı + 3 (15. seviyeden sonra 1.3 katı + 6).</summary>
    public sealed class XpProgression
    {
        public const int FirstRequirement = 5;

        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public int XpToNext { get; private set; } = FirstRequirement;
        public float Fraction => (float)Xp / XpToNext;

        public static int NextRequirement(int current, int level = 1) => DengeKurallari.SonrakiIstek(current, level);

        /// <summary>Tecrübe ekler, kaç seviye atlandığını döndürür.</summary>
        public int Add(int amount)
        {
            if (amount <= 0) return 0;
            Xp += amount;
            int gained = 0;
            while (Xp >= XpToNext)
            {
                Xp -= XpToNext;
                Level++;
                gained++;
                XpToNext = NextRequirement(XpToNext, Level);
            }
            return gained;
        }
    }
}
