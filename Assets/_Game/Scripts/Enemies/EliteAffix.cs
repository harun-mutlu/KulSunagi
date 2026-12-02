using UnityEngine;

namespace KulSunagi
{
    /// <summary>Elitlerin rastgele özelliği: her koşuda elit karşılaşmaları biraz farklı olsun. Renk ve nabız halkasından okunur.</summary>
    /// <summary>Bayraklı: zor/kâbus elitler birden çok özellik taşır.</summary>
    [System.Flags]
    public enum EliteAffix { None = 0, Cevik = 1, TasDeri = 2, KorDolu = 4, Cagirici = 8 }

    public static class EliteAffixRules
    {
        /// <summary>Bu dakikadan önce elitler sade gelir (oyuncu önce temel elitleri tanısın).</summary>
        public const float StartTime = 180f;

        public const float CevikSpeed = 1.6f;
        public const float TasDeriTaken = 0.55f;
        /// <summary>Kor Dolu: ölünce yerinde işaretli bir patlama bırakır.</summary>
        public const float KorDoluDelay = UyariKurallari.EnAz, KorDoluRadius = 4f, KorDoluDamageMul = 1.1f;
        /// <summary>Çağırıcı: aralıklarla yanına iskelet çağırır.</summary>
        public const float SummonInterval = 6f;
        public const int SummonCount = 3;
        public const float XpMul = 1.5f;
        public const float PulseInterval = 1.4f;

        /// <summary>Elitin özellik alma şansı: 3. dakikada %35, 10. dakikada %75'e çıkar.</summary>
        public static float Chance(float t) => t < StartTime ? 0f : Mathf.Lerp(0.35f, 0.75f, Mathf.InverseLerp(StartTime, 600f, t));

        /// <summary>roll: şans zarı, pick: hangi özellik (ikisi de 0..1).</summary>
        public static EliteAffix Pick(float t, float roll, float pick)
        {
            if (roll >= Chance(t)) return EliteAffix.None;
            int i = Mathf.Min(3, (int)(pick * 4f));
            return (EliteAffix)(1 << i);
        }

        /// <summary>
        /// Şans tutarsa bir özellik, üstüne zorluktan <paramref name="extra"/> ek özellik (şanstan bağımsız, hep farklı).
        /// <see cref="StartTime"/> öncesi her zorlukta sade.
        /// </summary>
        public static EliteAffix PickMany(float t, float roll, int extra, System.Random rng)
        {
            if (t < StartTime) return EliteAffix.None;
            int want = Mathf.Min(4, (roll < Chance(t) ? 1 : 0) + Mathf.Max(0, extra));
            var a = EliteAffix.None;
            while (want > 0)
            {
                var f = (EliteAffix)(1 << rng.Next(4));
                if ((a & f) != 0) continue;
                a |= f; want--;
            }
            return a;
        }

        public static bool Has(EliteAffix a, EliteAffix f) => (a & f) != 0;

        public static float DamageTakenMul(EliteAffix a) => Has(a, EliteAffix.TasDeri) ? TasDeriTaken : 1f;
        public static float SpeedMul(EliteAffix a) => Has(a, EliteAffix.Cevik) ? CevikSpeed : 1f;

        /// <summary>İlk (en küçük) bayrağın rengi.</summary>
        public static Color Tint(EliteAffix a) => Single(a & (EliteAffix)(-(int)a));

        static Color Single(EliteAffix a) => a switch
        {
            EliteAffix.Cevik => new Color(1f, 0.92f, 0.45f),
            EliteAffix.TasDeri => new Color(0.72f, 0.82f, 1f),
            EliteAffix.KorDolu => new Color(1f, 0.45f, 0.25f),
            EliteAffix.Cagirici => new Color(0.6f, 1f, 0.6f),
            _ => Color.white,
        };

        public static string Name(EliteAffix a)
        {
            var parts = new System.Collections.Generic.List<string>(4);
            for (int i = 0; i < 4; i++)
                if (Has(a, (EliteAffix)(1 << i))) parts.Add(SingleName((EliteAffix)(1 << i)));
            return string.Join(", ", parts);
        }

        static string SingleName(EliteAffix a) => a switch
        {

            EliteAffix.Cevik => "Çevik",
            EliteAffix.TasDeri => "Taş Deri",
            EliteAffix.KorDolu => "Kor Dolu",
            EliteAffix.Cagirici => "Çağırıcı",
            _ => "",
        };
    }
}
