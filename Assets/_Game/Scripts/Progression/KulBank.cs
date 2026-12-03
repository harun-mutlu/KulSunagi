using System;
using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Kalıcı geliştirmeler: koşulardan kazanılan Kül ile Kül Sunağı'nda alınır, her koşunun başında uygulanır.</summary>
    public enum KulUpgrade { Guc, Can, Hiz, Miknatis, Bilgelik, Talih, Zirh, Yenilenme, YenidenDogus, YenidenSec, Ele }

    /// <summary>Kül ve geliştirme seviyelerinin saklandığı yer (oyunda PlayerPrefs, testte sözlük).</summary>
    public interface IKulStore
    {
        int GetInt(string key, int fallback);
        void SetInt(string key, int value);
        void Save();
    }

    public sealed class PlayerPrefsKulStore : IKulStore
    {
        public int GetInt(string key, int fallback) => PlayerPrefs.GetInt(key, fallback);
        public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
        public void Save() => PlayerPrefs.Save();
    }

    public sealed class MemoryKulStore : IKulStore
    {
        readonly Dictionary<string, int> data = new Dictionary<string, int>();
        public int GetInt(string key, int fallback) => data.TryGetValue(key, out var v) ? v : fallback;
        public void SetInt(string key, int value) => data[key] = value;
        public void Save() { }
    }

    public static class KulInfo
    {
        public static readonly KulUpgrade[] All = (KulUpgrade[])Enum.GetValues(typeof(KulUpgrade));

        public static string Title(KulUpgrade u) => u switch
        {
            KulUpgrade.Guc => "Kül Gücü",
            KulUpgrade.Can => "Kemik Zırhı",
            KulUpgrade.Hiz => "Rüzgâr Adımı",
            KulUpgrade.Miknatis => "Ruh Çekimi",
            KulUpgrade.Bilgelik => "Eski Bilgi",
            KulUpgrade.Talih => "Sunak Lütfu",
            KulUpgrade.Zirh => "Taş Deri",
            KulUpgrade.Yenilenme => "Közün Sıcaklığı",
            KulUpgrade.YenidenSec => "Yeniden Seç",
            KulUpgrade.Ele => "Ele",
            _ => "Yeniden Doğuş",
        };

        public static int MaxRank(KulUpgrade u) => u switch
        {
            KulUpgrade.Guc or KulUpgrade.Can or KulUpgrade.Bilgelik => 8,
            KulUpgrade.YenidenDogus => 2,
            KulUpgrade.YenidenSec or KulUpgrade.Ele => 3,
            _ => 5,
        };

        /// <summary>Seviye başına etki miktarı.</summary>
        public static float PerRank(KulUpgrade u) => u switch
        {
            KulUpgrade.Guc => 0.05f,
            KulUpgrade.Can => 10f,
            KulUpgrade.Hiz => 0.03f,
            KulUpgrade.Miknatis => 0.10f,
            KulUpgrade.Bilgelik => 0.05f,
            KulUpgrade.Talih => 0.05f,
            KulUpgrade.Zirh => 0.03f,
            KulUpgrade.Yenilenme => 0.2f,
            _ => 1f,
        };

        static int BaseCost(KulUpgrade u) => u switch
        {
            KulUpgrade.Can => 45,
            KulUpgrade.Miknatis => 40,
            KulUpgrade.Bilgelik => 50,
            KulUpgrade.Guc or KulUpgrade.Hiz => 60,
            KulUpgrade.Talih or KulUpgrade.Yenilenme => 75,
            KulUpgrade.Zirh => 90,
            KulUpgrade.YenidenSec or KulUpgrade.Ele => 150,
            _ => 600,
        };

        /// <summary>
        /// <paramref name="rank"/> seviyesinden bir sonrakine geçmenin bedeli (her seviye 1.35 kat).
        /// Yeniden Doğuş açık fiyatlı: 600, 1500. Hepsi ≈ 11 bin Kül = Normal'de 30-40 koşu.
        /// </summary>
        public static int Cost(KulUpgrade u, int rank) => u == KulUpgrade.YenidenDogus
            ? (rank <= 0 ? 600 : 1500)
            : (int)Math.Round(BaseCost(u) * Math.Pow(1.35, rank));

        /// <summary>Toplam etkiyi yazıya çevirir.</summary>
        public static string Effect(KulUpgrade u, int rank)
        {
            float a = PerRank(u) * rank;
            int pct = (int)Math.Round(a * 100f);
            return u switch
            {
                KulUpgrade.Guc => $"+%{pct} hasar",
                KulUpgrade.Can => $"+{(int)a} maks can",
                KulUpgrade.Hiz => $"+%{pct} hareket hızı",
                KulUpgrade.Miknatis => $"+%{pct} toplama mesafesi",
                KulUpgrade.Bilgelik => $"+%{pct} tecrübe",
                KulUpgrade.Talih => $"+%{pct} şans",
                KulUpgrade.Zirh => $"+%{pct} zırh",
                KulUpgrade.Yenilenme => $"+{a:0.0} can/sn",
                KulUpgrade.YenidenSec => rank > 0 ? $"Koşu başına {rank} yeniden seçme hakkı" : "Seviye kartlarını yeniden çekme hakkı",
                KulUpgrade.Ele => rank > 0 ? $"Koşu başına {rank} eleme hakkı" : "Bir kartı koşu boyunca eleme hakkı",
                _ => rank > 0 ? $"Ölünce {rank} kez yarı canla dirilirsin" : "Ölünce yarı canla dirilme",
            };
        }

        /// <summary>
        /// Koşu sonunda kazanılan Kül (zorluk çarpanından önce): her 400 düşman 1 (dolu haritada koşu ~30 bin öldürme),
        /// her tam dakika 5, ara boss 10, boss 40, zafer 60. Zaferli Normal koşu ≈ 310.
        /// </summary>
        public static int Earn(int kills, float seconds, int miniBosses, int bosses, bool won) =>
            // 2026-12-03: 3 harita ve kalabalık sürüyle zaferli Normal koşu ~30 dk, ~147 bin öldürme → ~310 Kül
            kills / 2000 + (int)(seconds / 24f) + miniBosses * 10 + bosses * 40 + (won ? 60 : 0);

    }

    /// <summary>Kül bakiyesi ve satın alınmış seviyeler.</summary>
    public sealed class KulBank
    {
        const string BalanceKey = "Kul.Bakiye";
        static KulBank shared;
        /// <summary>Oyunun kullandığı kalıcı banka (PlayerPrefs).</summary>
        public static KulBank Shared
        {
            get
            {
                if (shared == null) { shared = new KulBank(new PlayerPrefsKulStore()); shared.MigrateEconomy(); }
                return shared;
            }
        }

        const string EconomyKey = "Kul.Ekonomi";
        const int EconomyVersion = 2;

        /// <summary>
        /// Yeni ekonomiye bir kez geçiş: bakiye ve bütün geliştirme seviyeleri sıfırlanır.
        /// Başarım ve istatistik anahtarlarına dokunmaz.
        /// </summary>
        public void MigrateEconomy()
        {
            if (store.GetInt(EconomyKey, 0) == EconomyVersion) return;
            store.SetInt(BalanceKey, 0);
            foreach (var u in KulInfo.All) store.SetInt("Kul." + u, 0);
            store.SetInt(EconomyKey, EconomyVersion);
            store.Save();
        }


        readonly IKulStore store;

        public KulBank(IKulStore store) => this.store = store;

        public int Balance => store.GetInt(BalanceKey, 0);
        public int Rank(KulUpgrade u) => Math.Min(KulInfo.MaxRank(u), store.GetInt("Kul." + u, 0));
        public bool IsMaxed(KulUpgrade u) => Rank(u) >= KulInfo.MaxRank(u);
        public int NextCost(KulUpgrade u) => KulInfo.Cost(u, Rank(u));
        public bool CanBuy(KulUpgrade u) => !IsMaxed(u) && Balance >= NextCost(u);
        public int Revives => Rank(KulUpgrade.YenidenDogus);

        public void Add(int amount)
        {
            if (amount <= 0) return;
            store.SetInt(BalanceKey, Balance + amount);
            store.Save();
        }

        public bool TryBuy(KulUpgrade u)
        {
            if (!CanBuy(u)) return false;
            int cost = NextCost(u);
            store.SetInt(BalanceKey, Balance - cost);
            store.SetInt("Kul." + u, Rank(u) + 1);
            store.Save();
            return true;
        }

        /// <summary>Koşu başında istatistiklere uygular.</summary>
        public void ApplyTo(PlayerStats s)
        {
            float A(KulUpgrade u) => KulInfo.PerRank(u) * Rank(u);
            if (Rank(KulUpgrade.Guc) > 0) s.AddDamage(A(KulUpgrade.Guc));
            if (Rank(KulUpgrade.Can) > 0) s.AddMaxHealth(A(KulUpgrade.Can));
            if (Rank(KulUpgrade.Hiz) > 0) s.AddMoveSpeed(A(KulUpgrade.Hiz));
            if (Rank(KulUpgrade.Miknatis) > 0) s.AddMagnet(A(KulUpgrade.Miknatis));
            if (Rank(KulUpgrade.Bilgelik) > 0) s.AddXp(A(KulUpgrade.Bilgelik));
            if (Rank(KulUpgrade.Talih) > 0) s.AddLuck(A(KulUpgrade.Talih));
            if (Rank(KulUpgrade.Zirh) > 0) s.AddArmor(A(KulUpgrade.Zirh));
            if (Rank(KulUpgrade.Yenilenme) > 0) s.AddRegen(A(KulUpgrade.Yenilenme));
        }
    }
}
