using System;

namespace KulSunagi
{
    /// <summary>Tecrübe ve seviye takibi. İlk seviye 5 tecrübe ister, sonraki her seviye öncekinin 1.22 katı + 3.</summary>
    public sealed class XpProgression
    {
        public const int FirstRequirement = 5;

        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public int XpToNext { get; private set; } = FirstRequirement;
        public float Fraction => (float)Xp / XpToNext;

        public static int NextRequirement(int current) =>
            (int)Math.Round(current * 1.22 + 3, MidpointRounding.AwayFromZero);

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
                XpToNext = NextRequirement(XpToNext);
            }
            return gained;
        }
    }
}
