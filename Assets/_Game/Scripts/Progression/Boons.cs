using System;
using System.Collections.Generic;

namespace KulSunagi
{
    /// <summary>Güç sunaklarının verdiği kalıcı kutsamalar. Seviye sınırı yoktur; nadirlik miktarı büyütür.</summary>
    public enum BoonId { Hasar, Can, Hiz, Alan, Bekleme, Kritik, Tecrube, Yenilenme, Zirh, Sans, Miknatis, Atilma }

    public static class BoonInfo
    {
        public static readonly BoonId[] All = (BoonId[])Enum.GetValues(typeof(BoonId));

        /// <summary>Sıradan nadirlikteki miktar.</summary>
        public static float BaseAmount(BoonId id) => id switch
        {
            BoonId.Hasar => 0.08f,
            BoonId.Can => 15f,
            BoonId.Hiz => 0.05f,
            BoonId.Alan => 0.06f,
            BoonId.Bekleme => 0.04f,
            BoonId.Kritik => 0.04f,
            BoonId.Tecrube => 0.08f,
            BoonId.Yenilenme => 0.25f,
            BoonId.Zirh => 0.04f,
            BoonId.Sans => 0.10f,
            BoonId.Atilma => 1f,
            _ => 0.15f,
        };

        public static string Title(BoonId id) => id switch
        {
            BoonId.Hasar => "Savaş Kutsaması",
            BoonId.Can => "Can Kutsaması",
            BoonId.Hiz => "Rüzgâr Kutsaması",
            BoonId.Alan => "Genişlik Kutsaması",
            BoonId.Bekleme => "Zaman Kutsaması",
            BoonId.Kritik => "Keskin Göz",
            BoonId.Tecrube => "Bilgelik Kutsaması",
            BoonId.Yenilenme => "Yenilenme Kutsaması",
            BoonId.Zirh => "Taş Deri",
            BoonId.Sans => "Kader Kutsaması",
            BoonId.Atilma => "Atılma Kutsaması",
            _ => "Çekim Kutsaması",
        };

        /// <summary>Miktarı okunur yazıya çevirir (panelde toplamlar için de kullanılır).</summary>
        public static string Format(BoonId id, float a)
        {
            int pct = (int)Math.Round(a * 100f);
            return id switch
            {
                BoonId.Hasar => $"+%{pct} hasar",
                BoonId.Can => $"+{(int)Math.Round(a)} maks can",
                BoonId.Hiz => $"+%{pct} hareket hızı",
                BoonId.Alan => $"+%{pct} silah alanı",
                BoonId.Bekleme => $"-%{pct} bekleme süresi",
                BoonId.Kritik => $"+%{pct} kritik şansı",
                BoonId.Tecrube => $"+%{pct} tecrübe",
                BoonId.Yenilenme => $"Saniyede +{a:0.##} can",
                BoonId.Zirh => $"Alınan hasar -%{pct}",
                BoonId.Sans => $"+%{pct} şans",
                BoonId.Atilma => $"+{(int)Math.Round(a)} atılma hakkı",
                _ => $"+%{pct} toplama mesafesi",
            };
        }

        /// <summary>Birbirinden farklı <paramref name="count"/> kutsama, her birine nadirlik.</summary>
        /// <param name="atilma">Atılma hakkı eklenebilir mi (3 hakta Atılma Kutsaması çıkmaz).</param>
        public static List<UpgradeOption> Pick(Random rng, float luck = 0f, int count = 3, bool atilma = true)
        {
            var pool = new List<BoonId>(All);
            if (!atilma) pool.Remove(BoonId.Atilma);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            var result = new List<UpgradeOption>();
            for (int i = 0; i < count && i < pool.Count; i++) result.Add(UpgradeOption.ForBoon(pool[i], pool[i] == BoonId.Atilma ? Rarity.Siradan : RarityInfo.Roll(rng, luck)));
            return result;
        }
    }
}
