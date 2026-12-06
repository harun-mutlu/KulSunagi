using System.Collections.Generic;

namespace KulSunagi
{
    /// <summary>
    /// Sol alttaki simge şeridinin düzeni (Harun 2026-12-06): üstte silahlar, altında pasifler, en altta eşyalar.
    /// Simgeler eskisinden (silah 70 px) biraz küçük.
    /// </summary>
    public readonly struct SeritDuzeni
    {
        public readonly float Silah, Pasif, Esya, Ara;
        public readonly float SilahY, PasifY, EsyaY;

        public SeritDuzeni(float silah, float pasif, float esya, float ara)
        {
            Silah = silah; Pasif = pasif; Esya = esya; Ara = ara;
            EsyaY = 0f;
            PasifY = esya + ara;
            SilahY = PasifY + pasif + ara;
        }

        public float Yukseklik => SilahY + Silah;

        public static readonly SeritDuzeni Varsayilan = new SeritDuzeni(60f, 44f, 38f, 6f);

        /// <summary>Yuvanın köşesindeki yazı: evrimleşmişse "EVR", değilse seviye.</summary>
        public static string Rozet(int seviye, bool evrimli) => evrimli ? "EVR" : seviye.ToString();

        /// <summary>
        /// Şeridin içeriğini özetleyen anahtar: silah seviyesi, evrim, pasif ya da eşya değişince değişir.
        /// Şerit bu anahtar değişince yeniden kurulur (kart dışı yollar da dahil: tüccar evrimi gibi).
        /// </summary>
        public static long Anahtar(IEnumerable<KeyValuePair<SkillId, int>> silahlar, System.Func<SkillId, bool> silahEvrimli,
            IEnumerable<KeyValuePair<PassiveId, int>> pasifler, System.Func<PassiveId, bool> pasifEvrimli, int esyaToplam, int esyaTuru)
        {
            unchecked
            {
                long h = 17;
                foreach (var kv in silahlar) h = h * 31 + ((int)kv.Key + 1) * 100 + kv.Value * 2 + (silahEvrimli(kv.Key) ? 1 : 0);
                h = h * 31 + 7;
                foreach (var kv in pasifler) h = h * 31 + ((int)kv.Key + 1) * 100 + kv.Value * 2 + (pasifEvrimli(kv.Key) ? 1 : 0);
                h = h * 31 + esyaToplam * 1000 + esyaTuru;
                return h;
            }
        }
    }
}
