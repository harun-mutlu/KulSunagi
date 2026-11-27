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
    }

    /// <summary>Bir koşunun sonunda başarımların baktığı özet.</summary>
    public struct RunSummary
    {
        public RunMode mode;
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
            AchievementId.TamCephane => "Tek koşuda 6 silah yuvasını doldur",
            AchievementId.UstaSilahsor => "Tek koşuda 4 silahı en üst seviyeye çıkar",
            AchievementId.SinavGalibi => "Bir Meydan Okuma Sunağı sınavını kazan",
            AchievementId.RuhAvcisi => "Tek koşuda 3 Kayıp Ruh yakala",
            AchievementId.KanAyiniAtlat => "Bir Kan Ayı'nı sonuna kadar atlat",
            AchievementId.UcDev => "Tek koşuda 3 ara boss yen",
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
            _ => 300,
        };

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
            AchievementId.TamCephane => s.weapons >= SkillInfo.MaxWeapons,
            AchievementId.UstaSilahsor => s.maxedWeapons >= 4,
            AchievementId.SinavGalibi => s.trialsWon >= 1,
            AchievementId.RuhAvcisi => s.spiritsCaught >= 3,
            AchievementId.KanAyiniAtlat => s.bloodMoons >= 1,
            AchievementId.UcDev => s.miniBosses >= 3,
            _ => false,
        };
    }

    /// <summary>Açılmış başarımlar ve kahraman başına zaferler (kalıcı).</summary>
    public sealed class AchievementBook
    {
        static AchievementBook shared;
        public static AchievementBook Shared => shared ??= new AchievementBook(new PlayerPrefsKulStore());

        readonly IKulStore store;
        public AchievementBook(IKulStore store) => this.store = store;

        public bool IsUnlocked(AchievementId a) => store.GetInt("Basarim." + a, 0) > 0;
        public bool HasWon(CharacterId c) => store.GetInt("Basarim.Zafer." + c, 0) > 0;

        public int UnlockedCount
        {
            get { int n = 0; foreach (var a in AchievementInfo.All) if (IsUnlocked(a)) n++; return n; }
        }

        public int CharactersWon
        {
            get { int n = 0; foreach (CharacterId c in Enum.GetValues(typeof(CharacterId))) if (HasWon(c)) n++; return n; }
        }

        /// <summary>İlerleme yazısı (yalnız birikenler için, yoksa boş).</summary>
        public string Progress(AchievementId a) => a == AchievementId.DortKahraman && !IsUnlocked(a) ? $"{CharactersWon}/{AchievementInfo.CharacterCount}" : "";

        /// <summary>Koşu sonucunu işler; bu koşuda yeni açılanları döndürür.</summary>
        public List<AchievementId> Evaluate(in RunSummary s)
        {
            if (s.won && s.mode == RunMode.Bolum) store.SetInt("Basarim.Zafer." + s.character, 1);
            var fresh = new List<AchievementId>();
            foreach (var a in AchievementInfo.All)
            {
                if (IsUnlocked(a)) continue;
                bool met = a == AchievementId.DortKahraman ? CharactersWon >= AchievementInfo.CharacterCount : AchievementInfo.Met(a, s);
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
