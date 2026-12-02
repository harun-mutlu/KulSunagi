using System;
using System.Collections.Generic;

namespace KulSunagi
{
    public enum AchievementId
    {
        IlkAdim, YuzOlu, Kiyim, Dayanikli, Kararli, AraBossAvcisi, Gezgin, LavYuruyucu,
        Evrim, UcEvrim, Zafer, SonsuzYirmi, LordAvcisi, DortKahraman,
        TamCephane, UstaSilahsor,
        SinavGalibi, RuhAvcisi, KanAyiniAtlat, UcDev,
        BolumKolay, BolumNormal, BolumZor, BolumKabus,
        SonsuzKolay, SonsuzNormal, SonsuzZor, SonsuzKabus,
        Oldurme500B, Oldurme1M, Oldurme2M, Oldurme5M,
    }

    /// <summary>Başarımlar panelindeki bölüm: genel, Bölüm moduna ya da Sonsuz moda özel.</summary>
    public enum BasarimGrubu { Genel, Bolum, Sonsuz }

    /// <summary>Bir koşunun sonunda başarımların baktığı özet.</summary>
    public struct RunSummary
    {
        public RunMode mode;
        public Zorluk difficulty;
        public CharacterId character;
        public bool won;
        public float seconds;
        public int kills, miniBosses, bosses, evolutions, portals;
        /// <summary>Koşu sonundaki silah sayısı ve en üst seviyedeki silah sayısı.</summary>
        public int weapons, maxedWeapons;
        /// <summary>Kazanılan Meydan Okuma, yakalanan Kayıp Ruh, sonuna kadar atlatılan Kan Ayı sayısı.</summary>
        public int trialsWon, spiritsCaught, bloodMoons;
    }

    public static class AchievementInfo
    {
        public static readonly AchievementId[] All = (AchievementId[])Enum.GetValues(typeof(AchievementId));
        public static readonly int CharacterCount = Enum.GetValues(typeof(CharacterId)).Length;

        public static string Title(AchievementId a) => a switch
        {
            AchievementId.IlkAdim => "İlk Adım",
            AchievementId.YuzOlu => "Kemik Yığını",
            AchievementId.Kiyim => "Kül Fırtınası",
            AchievementId.Dayanikli => "Dayanıklı",
            AchievementId.Kararli => "Sarsılmaz",
            AchievementId.AraBossAvcisi => "Dev Avcısı",
            AchievementId.Gezgin => "Ayaz Yolcusu",
            AchievementId.LavYuruyucu => "Lav Yürüyüşü",
            AchievementId.Evrim => "Dönüşüm",
            AchievementId.UcEvrim => "Üçlü Evrim",
            AchievementId.Zafer => "Lordun Düşüşü",
            AchievementId.SonsuzYirmi => "Sonsuzluğa Bakış",
            AchievementId.LordAvcisi => "Lord Avcısı",
            AchievementId.TamCephane => "Tam Cephane",
            AchievementId.UstaSilahsor => "Usta Silahşor",
            AchievementId.SinavGalibi => "Meydan Okuyan",
            AchievementId.RuhAvcisi => "Ruh Avcısı",
            AchievementId.KanAyiniAtlat => "Kızıl Gece",
            AchievementId.UcDev => "Devler Mezarlığı",
            AchievementId.BolumKolay => "Kül Çırağı",
            AchievementId.BolumNormal => "Kül Muhafızı",
            AchievementId.BolumZor => "Sunak Bekçisi",
            AchievementId.BolumKabus => "Kâbusun Efendisi",
            AchievementId.SonsuzKolay => "Uzun Gece",
            AchievementId.SonsuzNormal => "Bitmeyen Kor",
            AchievementId.SonsuzZor => "Demir İrade",
            AchievementId.SonsuzKabus => "Ölümsüz Kül",
            AchievementId.Oldurme500B => "Yarım Milyon",
            AchievementId.Oldurme1M => "Milyonluk Kıyım",
            AchievementId.Oldurme2M => "Kemik Dağı",
            AchievementId.Oldurme5M => "Kül Denizi",
            _ => "Dört Kahraman",
        };

        public static string Description(AchievementId a) => a switch
        {
            AchievementId.IlkAdim => "Bir koşuyu bitir",
            AchievementId.YuzOlu => "Tek koşuda 300 düşman öldür",
            AchievementId.Kiyim => "Tek koşuda 1500 düşman öldür",
            AchievementId.Dayanikli => "5 dakika hayatta kal",
            AchievementId.Kararli => "10 dakika hayatta kal",
            AchievementId.AraBossAvcisi => "Bir ara bossu yen",
            AchievementId.Gezgin => "Donmuş Mezarlık'a ulaş",
            AchievementId.LavYuruyucu => "Lav Sunağı'na ulaş",
            AchievementId.Evrim => "Bir silahı evrimleştir",
            AchievementId.UcEvrim => "Tek koşuda 3 silahı evrimleştir",
            AchievementId.Zafer => "Bölüm modunu kazan",
            AchievementId.SonsuzYirmi => "Sonsuz modda 20 dakika dayan",
            AchievementId.LordAvcisi => "Sonsuz modda 2 boss yen",
            AchievementId.TamCephane => "Tek koşuda 4 silah yuvasını doldur",
            AchievementId.UstaSilahsor => "Tek koşuda 4 silahı en üst seviyeye çıkar",
            AchievementId.SinavGalibi => "Bir Meydan Okuma Sunağı sınavını kazan",
            AchievementId.RuhAvcisi => "Tek koşuda 3 Kayıp Ruh yakala",
            AchievementId.KanAyiniAtlat => "Bir Kan Ayı'nı sonuna kadar atlat",
            AchievementId.UcDev => "Tek koşuda 3 ara boss yen",
            AchievementId.BolumKolay or AchievementId.BolumNormal or AchievementId.BolumZor or AchievementId.BolumKabus
                => $"Bölüm modunu {ZorlukKurallari.Ad(ZorlukOf(a))} zorlukta bitir",
            AchievementId.SonsuzKolay or AchievementId.SonsuzNormal or AchievementId.SonsuzZor or AchievementId.SonsuzKabus
                => $"Sonsuz modda {ZorlukKurallari.Ad(ZorlukOf(a))} zorlukta 30 dakika dayan",
            AchievementId.Oldurme500B or AchievementId.Oldurme1M or AchievementId.Oldurme2M or AchievementId.Oldurme5M
                => $"Tüm koşularda {Sayi(OldurmeEsigi(a))} düşman öldür",
            _ => "Her kahramanla Bölüm modunu kazan",
        };

        public static int Reward(AchievementId a) => a switch
        {
            AchievementId.IlkAdim => 20,
            AchievementId.YuzOlu or AchievementId.Dayanikli => 30,
            AchievementId.AraBossAvcisi or AchievementId.Gezgin => 40,
            AchievementId.Evrim or AchievementId.KanAyiniAtlat => 50,
            AchievementId.SinavGalibi or AchievementId.RuhAvcisi => 60,
            AchievementId.UcDev => 100,
            AchievementId.Kararli or AchievementId.TamCephane => 60,
            AchievementId.UstaSilahsor => 100,
            AchievementId.LavYuruyucu => 70,
            AchievementId.Kiyim => 80,
            AchievementId.UcEvrim => 120,
            AchievementId.Zafer or AchievementId.SonsuzYirmi => 150,
            AchievementId.LordAvcisi => 200,
            AchievementId.BolumKolay or AchievementId.SonsuzKolay => 60,
            AchievementId.BolumNormal or AchievementId.SonsuzNormal => 100,
            AchievementId.BolumZor or AchievementId.SonsuzZor => 150,
            AchievementId.BolumKabus or AchievementId.SonsuzKabus => 250,
            AchievementId.Oldurme500B => 100,
            AchievementId.Oldurme1M => 150,
            AchievementId.Oldurme2M => 250,
            AchievementId.Oldurme5M => 400,
            _ => 300,
        };

        /// <summary>Sonsuz modda her zorluk başarımı için dayanılacak süre (sn).</summary>
        public const float SonsuzZorlukSuresi = 1800f;

        public static BasarimGrubu Grup(AchievementId a) => a switch
        {
            AchievementId.Zafer or AchievementId.DortKahraman or AchievementId.BolumKolay or AchievementId.BolumNormal
                or AchievementId.BolumZor or AchievementId.BolumKabus => BasarimGrubu.Bolum,
            AchievementId.SonsuzYirmi or AchievementId.LordAvcisi or AchievementId.SonsuzKolay or AchievementId.SonsuzNormal
                or AchievementId.SonsuzZor or AchievementId.SonsuzKabus => BasarimGrubu.Sonsuz,
            _ => BasarimGrubu.Genel,
        };

        public static string GrupAdi(BasarimGrubu g) => g switch
        {
            BasarimGrubu.Bolum => "BÖLÜM",
            BasarimGrubu.Sonsuz => "SONSUZ",
            _ => "GENEL",
        };

        /// <summary>Zorluğu bitirme başarımı (Bölüm).</summary>
        public static AchievementId Bolum(Zorluk z) => AchievementId.BolumKolay + (int)z;
        /// <summary>Zorlukta 30 dk dayanma başarımı (Sonsuz).</summary>
        public static AchievementId Sonsuz(Zorluk z) => AchievementId.SonsuzKolay + (int)z;

        /// <summary>Zorluk başarımının zorluğu.</summary>
        public static Zorluk ZorlukOf(AchievementId a) =>
            a >= AchievementId.SonsuzKolay && a <= AchievementId.SonsuzKabus ? (Zorluk)(a - AchievementId.SonsuzKolay) : (Zorluk)(a - AchievementId.BolumKolay);

        /// <summary>Toplam öldürme başarımının eşiği; öldürme başarımı değilse 0.</summary>
        public static int OldurmeEsigi(AchievementId a) => a switch
        {
            AchievementId.Oldurme500B => 500_000,
            AchievementId.Oldurme1M => 1_000_000,
            AchievementId.Oldurme2M => 2_000_000,
            AchievementId.Oldurme5M => 5_000_000,
            _ => 0,
        };

        /// <summary>500000 → "500 bin", 2000000 → "2 milyon".</summary>
        public static string Sayi(int n) => n >= 1_000_000
            ? (n % 1_000_000 == 0 ? $"{n / 1_000_000} milyon" : $"{n / 1_000_000f:0.#} milyon")
            : n >= 1000 ? $"{n / 1000} bin" : n.ToString();

        /// <summary>Bu koşu başarımı sağlıyor mu (Dört Kahraman kayıttaki kazanılanlara bakar, burada değil).</summary>
        public static bool Met(AchievementId a, in RunSummary s) => a switch
        {
            AchievementId.IlkAdim => true,
            AchievementId.YuzOlu => s.kills >= 300,
            AchievementId.Kiyim => s.kills >= 1500,
            AchievementId.Dayanikli => s.seconds >= 300f,
            AchievementId.Kararli => s.seconds >= 600f,
            AchievementId.AraBossAvcisi => s.miniBosses >= 1,
            AchievementId.Gezgin => s.portals >= 1,
            AchievementId.LavYuruyucu => s.portals >= 2,
            AchievementId.Evrim => s.evolutions >= 1,
            AchievementId.UcEvrim => s.evolutions >= 3,
            AchievementId.Zafer => s.won && s.mode == RunMode.Bolum,
            AchievementId.SonsuzYirmi => s.mode == RunMode.Sonsuz && s.seconds >= 1200f,
            AchievementId.LordAvcisi => s.mode == RunMode.Sonsuz && s.bosses >= 2,
            AchievementId.TamCephane => s.weapons >= YuvaKurallari.Taban,
            AchievementId.UstaSilahsor => s.maxedWeapons >= 4,
            AchievementId.SinavGalibi => s.trialsWon >= 1,
            AchievementId.RuhAvcisi => s.spiritsCaught >= 3,
            AchievementId.KanAyiniAtlat => s.bloodMoons >= 1,
            AchievementId.UcDev => s.miniBosses >= 3,
            AchievementId.BolumKolay or AchievementId.BolumNormal or AchievementId.BolumZor or AchievementId.BolumKabus
                => s.won && s.mode == RunMode.Bolum && s.difficulty == ZorlukOf(a),
            AchievementId.SonsuzKolay or AchievementId.SonsuzNormal or AchievementId.SonsuzZor or AchievementId.SonsuzKabus
                => s.mode == RunMode.Sonsuz && s.seconds >= SonsuzZorlukSuresi && s.difficulty == ZorlukOf(a),
            _ => false,
        };
    }

    /// <summary>Açılmış başarımlar ve kahraman başına zaferler (kalıcı).</summary>
    public sealed class AchievementBook
    {
        static AchievementBook shared;
        public static AchievementBook Shared
        {
            get
            {
                if (shared == null) { shared = new AchievementBook(new PlayerPrefsKulStore()); shared.ZorlukGecisi(); }
                return shared;
            }
        }

        public const string ToplamOldurmeKey = "Basarim.ToplamOldurme";
        public const string GecisKey = "Zorluk.Gecis", EskiKayitKey = "Zorluk.EskiKayit";

        readonly IKulStore store;
        public AchievementBook(IKulStore store) => this.store = store;

        public bool IsUnlocked(AchievementId a) => store.GetInt("Basarim." + a, 0) > 0;
        public bool HasWon(CharacterId c) => store.GetInt("Basarim.Zafer." + c, 0) > 0;

        /// <summary>Bütün koşular boyunca öldürülen düşman.</summary>
        public int ToplamOldurme => store.GetInt(ToplamOldurmeKey, 0);

        /// <summary>
        /// Zorluk kilidine bir kez geçiş: kayıt hangi zorlukta kazanıldığını tutmadığından,
        /// daha önce oynamış oyuncuda Normal'e kadar açık başlar; yeni oyuncuda yalnız Kolay açık.
        /// </summary>
        public void ZorlukGecisi()
        {
            if (store.GetInt(GecisKey, 0) > 0) return;
            store.SetInt(EskiKayitKey, UnlockedCount > 0 ? 1 : 0);
            store.SetInt(GecisKey, 1);
            store.Save();
        }

        /// <summary>Kolay hep açık; sonraki zorluk, bir öncekinde Bölüm bitirilince açılır.</summary>
        public bool ZorlukAcik(Zorluk z) => z switch
        {
            Zorluk.Kolay => true,
            Zorluk.Normal => store.GetInt(EskiKayitKey, 0) > 0 || IsUnlocked(AchievementId.BolumKolay),
            _ => IsUnlocked(AchievementInfo.Bolum(z - 1)),
        };

        /// <summary>Açık olan en zor zorluk.</summary>
        public Zorluk EnZorAcik
        {
            get { var z = Zorluk.Kolay; for (var k = Zorluk.Normal; k <= Zorluk.Kabus; k++) if (ZorlukAcik(k)) z = k; return z; }
        }

        /// <summary>Kayıtlı zorluk kilitliyse açık olan en zorunu verir.</summary>
        public Zorluk AcikOlan(Zorluk z) => ZorlukAcik(z) ? z : EnZorAcik;

        public int UnlockedCount
        {
            get { int n = 0; foreach (var a in AchievementInfo.All) if (IsUnlocked(a)) n++; return n; }
        }

        public int CharactersWon
        {
            get { int n = 0; foreach (CharacterId c in Enum.GetValues(typeof(CharacterId))) if (HasWon(c)) n++; return n; }
        }

        /// <summary>İlerleme yazısı (yalnız birikenler için, yoksa boş).</summary>
        public string Progress(AchievementId a)
        {
            if (IsUnlocked(a)) return "";
            if (a == AchievementId.DortKahraman) return $"{CharactersWon}/{AchievementInfo.CharacterCount}";
            int esik = AchievementInfo.OldurmeEsigi(a);
            return esik > 0 ? $"{AchievementInfo.Sayi(Math.Min(ToplamOldurme, esik))}/{AchievementInfo.Sayi(esik)}" : "";
        }

        /// <summary>Koşu sonucunu işler; bu koşuda yeni açılanları döndürür.</summary>
        public List<AchievementId> Evaluate(in RunSummary s)
        {
            if (s.won && s.mode == RunMode.Bolum) store.SetInt("Basarim.Zafer." + s.character, 1);
            if (s.kills > 0) store.SetInt(ToplamOldurmeKey, (int)Math.Min(int.MaxValue, (long)ToplamOldurme + s.kills));
            var fresh = new List<AchievementId>();
            foreach (var a in AchievementInfo.All)
            {
                if (IsUnlocked(a)) continue;
                int esik = AchievementInfo.OldurmeEsigi(a);
                bool met = a == AchievementId.DortKahraman ? CharactersWon >= AchievementInfo.CharacterCount
                    : esik > 0 ? ToplamOldurme >= esik
                    : AchievementInfo.Met(a, s);
                if (!met) continue;
                store.SetInt("Basarim." + a, 1);
                fresh.Add(a);
            }
            store.Save();
            return fresh;
        }

        public static int TotalReward(List<AchievementId> list)
        {
            int n = 0;
            foreach (var a in list) n += AchievementInfo.Reward(a);
            return n;
        }
    }
}
