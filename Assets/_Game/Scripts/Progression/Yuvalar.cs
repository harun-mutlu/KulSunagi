using System;
using System.Linq;

namespace KulSunagi
{
    /// <summary>
    /// Silah ve pasif yuvaları: her zorlukta 4 + 4. Açık yuvaların hepsi evrimleşince bir yuva daha açılır.
    /// Yuvalar doluyken yeni silah ya da pasif kartı gelmez, yalnız eldekiler yükselir.
    /// </summary>
    public static class YuvaKurallari
    {
        public const int Taban = 4;

        static readonly int SilahTuru = Enum.GetValues(typeof(SkillId)).Length;
        static readonly int PasifTuru = Enum.GetValues(typeof(PassiveId)).Cast<PassiveId>().Count(PlayerStats.Havuzda);

        /// <summary>Evrimleşen sayısı tabana ulaşınca her evrim bir yuva daha açar; tür sayısını aşmaz.</summary>
        public static int Acik(int evrimlesen, int turSayisi) => Math.Min(turSayisi, evrimlesen >= Taban ? evrimlesen + 1 : Taban);

        public static int Silah(PlayerStats s) => Acik(s.EvolvedCount, SilahTuru);
        public static int Pasif(PlayerStats s) => Acik(s.EvolvedPassiveCount, PasifTuru);
    }
}
