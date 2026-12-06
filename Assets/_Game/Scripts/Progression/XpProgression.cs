using System;

namespace KulSunagi
{
    /// <summary>Tecrübe ve seviye takibi. İstek eğrisi <see cref="DengeKurallari.Istek"/>.</summary>
    public sealed class XpProgression
    {
        public const int FirstRequirement = 5;

        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public int XpToNext { get; private set; } = FirstRequirement;
        public float Fraction => (float)Xp / XpToNext;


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
                XpToNext = DengeKurallari.Istek(Level);
            }
            return gained;
        }
    }
}
