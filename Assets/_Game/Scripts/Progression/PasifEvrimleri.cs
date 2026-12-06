using System.Collections.Generic;

namespace KulSunagi
{
    /// <summary>
    /// Evrim hakları ve tüccar kuralları: evrimler seviye kartlarında çıkmaz, gezen tüccardan yapılır.
    /// İlk hak 10.000 öldürmede gelir, sonraki her hak bir öncekinden 2.500 öldürme pahalıdır: toplamda 10.000, 22.500,
    /// 37.500 ... (Harun 2026-12-06). Ruh ya da öldürme harcanmaz; en üst seviyedeki silah ya da pasife kullanılır.
    /// </summary>
    public static class EvrimKurallari
    {
        public const int IlkHakBedeli = 10000, BedelArtisi = 2500;

        /// <summary>n. hakkın açıldığı toplam öldürme (n >= 1).</summary>
        public static int HakEsigi(int n) => n <= 0 ? 0 : IlkHakBedeli * n + BedelArtisi * n * (n - 1) / 2;

        public static int Kazanilan(int kills)
        {
            int n = 0;
            while (kills >= HakEsigi(n + 1)) n++;
            return n;
        }

        /// <summary>Sıradaki hakka kalan öldürme.</summary>
        public static int SonrakineKalan(int kills) => HakEsigi(Kazanilan(kills) + 1) - (kills < 0 ? 0 : kills);

        /// <summary>Evrime hazır silahlar: en üst seviye ve henüz evrimleşmemiş.</summary>
        public static List<SkillId> HazirSilahlar(IReadOnlyDictionary<SkillId, int> skills, PlayerStats s)
        {
            var list = new List<SkillId>();
            foreach (var kv in skills) if (EvolutionInfo.CanEvolve(kv.Value, s.IsEvolved(kv.Key))) list.Add(kv.Key);
            list.Sort();
            return list;
        }

        /// <summary>Evrime hazır pasifler: en üst seviye (5) ve henüz evrimleşmemiş.</summary>
        public static List<PassiveId> HazirPasifler(PlayerStats s)
        {
            var list = new List<PassiveId>();
            foreach (var kv in s.Levels)
                if (PlayerStats.Havuzda(kv.Key) && kv.Value >= PlayerStats.PassiveMaxLevel && !s.IsEvolved(kv.Key)) list.Add(kv.Key);
            list.Sort();
            return list;
        }
    }

    /// <summary>Gezen evrim tüccarı: ilk kez 3:00'te, sonra her 3 dakikada bir gelir ve 90 sn kalır.</summary>
    public static class TuccarKurallari
    {
        public const float IlkGelis = 180f, Aralik = 180f, Kalma = 90f;
        /// <summary>Bu mesafede pencere açılabilir.</summary>
        public const float EtkilesimYaricapi = 4f;
        /// <summary>Oyuncudan bu kadar uzakta, düz bir yerde belirir.</summary>
        public const float UzaklikMin = 40f, UzaklikMax = 85f;

        /// <summary>Kaçıncı geliş (0'dan); henüz gelmediyse -1.</summary>
        public static int Gelis(float t) => t < IlkGelis ? -1 : (int)((t - IlkGelis) / Aralik);
        public static float GelisZamani(int n) => IlkGelis + n * Aralik;
        public static bool Burada(float t) => t >= IlkGelis && (t - IlkGelis) % Aralik < Kalma;
        public static float KalanSure(float t) => Burada(t) ? Kalma - (t - IlkGelis) % Aralik : 0f;
    }

    /// <summary>Pasif evrimleri: en üst seviyedeki pasif tüccarda evrimleşir ve kendine özgü bir güç kazanır.</summary>
    public static class PasifEvrimInfo
    {
        public const float YikimHasar = 0.20f, YikimCiftVurus = 0.10f;
        public const float RuzgarHiz = 0.15f, RuzgarHareketHasari = 0.9f;
        public const float DevasaAlan = 0.20f, DevasaSure = 0.25f;
        public const float ZamanBukucuBekleme = 0.10f, ZamanBukucuAralik = 12f;
        public const float DevYurekCan = 50f, DevYurekKalan = 0.3f;
        public const float OlumculKritik = 3f;
        public const float DikenZirh = 0.08f, DikenKat = 5f;
        public const float AnkaCarpan = 2f, AnkaDusukCarpan = 4f, AnkaEsik = 0.3f;
        public const float BilgeTecrube = 0.25f, BilgeCiftKristal = 0.15f;
        public const float TalihSans = 0.25f;
        public const float VampirCarpan = 2f, VampirKalkanEnFazla = 30f;
        public const float TitanHasar = 0.40f;
        public const float SicrayisYaricap = 5f, SicrayisEnAzHava = 0.35f;
        public const float SuzulmeYercekimi = 0.25f, SuzulmeHavaHasari = 0.25f, SuzulmeYukseklik = 0.4f;
        public const float CehennemAlan = 0.5f;

        /// <summary>Göğe Sıçrayış şok dalgası hasarı: oyuncu seviyesiyle büyür.</summary>
        public static float SicrayisHasari(int seviye) => 12f + 2.5f * seviye;

        public static string Title(PassiveId id) => id switch
        {
            PassiveId.Guc => "Yıkım",
            PassiveId.Ceviklik => "Rüzgâr Adımı",
            PassiveId.Genislik => "Devasa",
            PassiveId.SeriEl => "Zaman Bükücü",
            PassiveId.Dayaniklilik => "Dev Yürek",
            PassiveId.Miknatis => "Kara Delik",
            PassiveId.Keskinlik => "Ölümcül Bakış",
            PassiveId.Zirh => "Diken Zırh",
            PassiveId.Yenilenme => "Anka Kanı",
            PassiveId.Bilgelik => "Bilge Ruh",
            PassiveId.Talih => "Talih Kuşu",
            PassiveId.KanEmici => "Vampir",
            PassiveId.DevAvcisi => "Titan Avcısı",
            PassiveId.Yaylanma => "Göğe Sıçrayış",
            PassiveId.UzunAtlayis => "Süzülme",
            PassiveId.OfkeAtesi => "Cehennem Öfkesi",
            _ => "",
        };

        public static string Description(PassiveId id) => id switch
        {
            PassiveId.Guc => "+%20 hasar, vuruşların %10'u çift hasar",
            PassiveId.Ceviklik => "+%15 hız, hareket ederken %10 daha az hasar alırsın",
            PassiveId.Genislik => "+%20 alan, alan etkileri %25 uzun sürer",
            PassiveId.SeriEl => "+%10 bekleme azalması, her 12 sn'de bütün silahlar anında yenilenir",
            PassiveId.Dayaniklilik => "+50 can, bölge başına bir kez ölümcül darbede %30 canla kalırsın",
            PassiveId.Miknatis => "Haritadaki bütün kristaller sürekli sana çekilir",
            PassiveId.Keskinlik => "Kritik hasarı 2 kattan 3 kata çıkar",
            PassiveId.Zirh => "+%8 zırh, sana vuran düşman aldığın hasarın 5 katını yer",
            PassiveId.Yenilenme => "Yenilenme 2 kat, can %30'un altındayken 4 kat",
            PassiveId.Bilgelik => "+%25 tecrübe, kristallerin %15'i çift değerde",
            PassiveId.Talih => "+%25 şans, her seviye ekranında 1 ücretsiz yeniden seçme",
            PassiveId.KanEmici => "Can çalma 2 kat, tam candayken fazlası kalkana döner (en fazla 30)",
            PassiveId.DevAvcisi => "Elit ve bosslara +%40 hasar",
            PassiveId.Yaylanma => "Yere inişte çevrene şok dalgası (hasar seviyenle büyür)",
            PassiveId.UzunAtlayis => "Düşerken süzülürsün, havada %50 uzun kalırsın, havadayken +%25 hasar",
            PassiveId.OfkeAtesi => "Kül Öfkesi %50 geniş patlar ve dolunca kendiliğinden patlar",
            _ => "",
        };
    }

    /// <summary>Zaman Bükücü: her yenilemede sürüm artar, silahlar sürüm değişince beklemelerini sıfırlar.</summary>
    public static class ZamanBukucu
    {
        public static int Surum { get; private set; }
        public static void Yenile() => Surum++;
        /// <summary>Silahın gördüğü sürüm eskiyse günceller ve true döner (bekleme sıfırlanmalı).</summary>
        public static bool Yeni(ref int gorulen)
        {
            if (gorulen == Surum) return false;
            gorulen = Surum;
            return true;
        }
    }
}
