using System;
using System.Collections.Generic;

namespace KulSunagi
{
    /// <summary>Sandıklardan ve hazine sunaklarından çıkan eşyalar. Aynı eşya tekrar gelirse yığılır (etkisi tekrar uygulanır).</summary>
    public enum ItemId
    {
        KeskinKilic, KristalKalp, BilgeKitabi, MiknatisTasi, RuzgarCizmesi,
        EjderKalkani, KumSaati, KadimAsa, DumanBombasi, YesilIksir, KanKupasi,
        AvciSadagi, Arbalet, SansAsasi,
        OfkeBaltasi, KoruyucuKalkan,
        KorTasi, KizilDis,
        KanatliCizme,
        KemikZirh, GezginFeneri, TitanKemeri, KorKalbi, FirtinaMuhru,
        KulMuskasi, GolgePelerini, BuzKalbi,
        KanTasi,
    }

    public static class ItemInfo
    {
        public static readonly ItemId[] All = (ItemId[])Enum.GetValues(typeof(ItemId));

        public static Rarity RarityOf(ItemId id) => id switch
        {
            ItemId.TitanKemeri or ItemId.EjderKalkani or ItemId.KumSaati or ItemId.KadimAsa or ItemId.DumanBombasi or ItemId.YesilIksir or ItemId.KanKupasi or ItemId.KorTasi or ItemId.GolgePelerini or ItemId.BuzKalbi or ItemId.KanTasi => Rarity.Nadir,
            ItemId.AvciSadagi or ItemId.Arbalet or ItemId.SansAsasi or ItemId.KizilDis or ItemId.KanatliCizme or ItemId.KorKalbi or ItemId.KulMuskasi => Rarity.Destansi,
            ItemId.OfkeBaltasi or ItemId.KoruyucuKalkan or ItemId.FirtinaMuhru => Rarity.Efsanevi,
            _ => Rarity.Siradan,
        };

        public static string Title(ItemId id) => id switch
        {
            ItemId.KeskinKilic => "Keskin Kılıç",
            ItemId.KristalKalp => "Kristal Kalp",
            ItemId.BilgeKitabi => "Bilge Kitabı",
            ItemId.MiknatisTasi => "Mıknatıs Taşı",
            ItemId.RuzgarCizmesi => "Rüzgâr Çizmesi",
            ItemId.EjderKalkani => "Ejder Kalkanı",
            ItemId.KumSaati => "Kadim Kum Saati",
            ItemId.KadimAsa => "Kadim Asa",
            ItemId.DumanBombasi => "Duman Bombası",
            ItemId.YesilIksir => "Yenilenme İksiri",
            ItemId.KanKupasi => "Kan Kupası",
            ItemId.AvciSadagi => "Avcı Sadağı",
            ItemId.Arbalet => "Nişancı Arbaleti",
            ItemId.SansAsasi => "Şans Asası",
            ItemId.OfkeBaltasi => "Öfke Baltası",
            ItemId.KorTasi => "Kor Taşı",
            ItemId.KizilDis => "Kızıl Diş",
            ItemId.KanatliCizme => "Kanatlı Çizme",
            ItemId.KemikZirh => "Kemik Zırh",
            ItemId.GezginFeneri => "Gezgin Feneri",
            ItemId.TitanKemeri => "Titan Kemeri",
            ItemId.KorKalbi => "Kor Kalbi",
            ItemId.FirtinaMuhru => "Fırtına Mührü",
            ItemId.KulMuskasi => "Kül Muskası",
            ItemId.GolgePelerini => "Gölge Pelerini",
            ItemId.BuzKalbi => "Buz Kalbi",
            ItemId.KanTasi => "Kan Taşı",
            _ => "Koruyucu Kalkan",
        };

        public static string Description(ItemId id) => id switch
        {
            ItemId.KeskinKilic => "+%10 hasar",
            ItemId.KristalKalp => "+25 maks can",
            ItemId.BilgeKitabi => "+%15 tecrübe",
            ItemId.MiknatisTasi => "+%25 kristal toplama mesafesi",
            ItemId.RuzgarCizmesi => "+%8 hareket hızı",
            ItemId.EjderKalkani => "Alınan hasar -%8",
            ItemId.KumSaati => "-%7 bekleme süresi",
            ItemId.KadimAsa => "+%10 silah alanı",
            ItemId.DumanBombasi => "Atılma bekleme süresi -%20",
            ItemId.YesilIksir => "Saniyede +0.6 can yenilenir",
            ItemId.KanKupasi => "Öldürdüğün düşmanların %8'i 2 can verir",
            ItemId.AvciSadagi => "Ok, balta ve hançer silahları +1 mermi atar",
            ItemId.Arbalet => "+%8 kritik vuruş şansı (2 kat hasar)",
            ItemId.SansAsasi => "+%20 şans: nadir kartlar daha sık çıkar",
            ItemId.OfkeBaltasi => "Canın yarının altındayken +%35 hasar",
            ItemId.KorTasi => "Alev izleri ve buz yavaşlatması %30 uzun sürer",
            ItemId.KizilDis => "Verdiğin hasarın %3'ü can olur",
            ItemId.KanatliCizme => "Havadayken bir kez daha zıplarsın (en çok 2 ek zıplama)",
            ItemId.KemikZirh => "+15 maks can · alınan hasar -%3",
            ItemId.GezginFeneri => "+%20 kristal toplama mesafesi · +%6 tecrübe",
            ItemId.TitanKemeri => "+%8 hasar · +10 maks can",
            ItemId.KorKalbi => "Öldürdüğün düşmanların %10'u patlayıp çevresine hasar verir",
            ItemId.FirtinaMuhru => "-%10 bekleme süresi · +%10 silah alanı",
            ItemId.KulMuskasi => "Kül Öfkesi %15 hızlı dolar · patlaması %25 geniş",
            ItemId.GolgePelerini => "Atıldıktan sonraki 1,5 sn +%25 hasar",
            ItemId.BuzKalbi => "Hasar alınca yakındaki düşmanlar 2,5 sn yavaşlar (4 sn'de bir)",
            ItemId.KanTasi => "Kan Ayı sürerken +%30 hasar ve her öldürme 1 can verir; Kan Ayı'nı 30 sn öne çeker",
            _ => "Her 12 saniyede bir gelen hasarı tamamen engeller",
        };

        /// <summary>Bir eşyadan en çok bu kadar taşınır (bot testi: sınırsız birikim Sonsuz'un geç oyununu kolaylaştırıyordu).</summary>
        public const int MaxStack = 3;

        /// <summary>Nadirliği şansla çeker, o nadirlikteki eşyalardan birini seçer.</summary>
        public static ItemId Roll(Random rng, float luck = 0f) => Roll(rng, luck, null) ?? ItemId.KeskinKilic;

        /// <summary>
        /// Elde <see cref="MaxStack"/> tane olan eşyaları atlayarak çeker; o nadirlikte boş yer yoksa bir alt nadirliğe,
        /// en alttan da yukarı doğru bakar. Hiç eşya kalmadıysa null.
        /// </summary>
        public static ItemId? Roll(Random rng, float luck, Func<ItemId, int> owned)
        {
            var start = RarityInfo.Roll(rng, luck);
            var pool = new List<ItemId>();
            for (int step = 0; step <= (int)Rarity.Efsanevi * 2 && pool.Count == 0; step++)
            {
                // önce aşağı (start, start-1 ... Siradan), sonra yukarı (start+1 ...)
                int r = step <= (int)start ? (int)start - step : step;
                if (r > (int)Rarity.Efsanevi) break;
                foreach (var id in All)
                    if ((int)RarityOf(id) == r && (owned == null || owned(id) < MaxStack)) pool.Add(id);
            }
            return pool.Count == 0 ? (ItemId?)null : pool[rng.Next(pool.Count)];
        }
    }

    /// <summary>Toplanan eşyalar ve yığın sayıları (toplanma sırasıyla).</summary>
    public sealed class Inventory
    {
        readonly List<ItemId> order = new List<ItemId>();
        readonly Dictionary<ItemId, int> stacks = new Dictionary<ItemId, int>();

        public IReadOnlyList<ItemId> Items => order;
        public int Count(ItemId id) => stacks.TryGetValue(id, out var n) ? n : 0;
        public int Total { get; private set; }

        public void Add(ItemId id)
        {
            if (!stacks.ContainsKey(id)) { order.Add(id); stacks[id] = 0; }
            stacks[id]++;
            Total++;
        }
    }
}
