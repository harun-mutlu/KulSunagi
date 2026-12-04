using System;
using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Biten bir koşunun geçmişteki satırı.</summary>
    [Serializable]
    public struct GecmisKaydi
    {
        /// <summary>Bitiş anı (yerel saat, DateTime.Ticks).</summary>
        public long zaman;
        public CharacterId kahraman;
        public RunMode mod;
        public Zorluk zorluk;
        public bool kazandi;
        public float sure;
        public int seviye, oldurme, kul;

        public DateTime Tarih => new DateTime(Math.Max(0L, Math.Min(DateTime.MaxValue.Ticks, zaman)));
    }

    /// <summary>
    /// Son koşuların kaydı (Harun 2026-12-04): bitiş ekranında "Son oyunlar" penceresi, ana menüde "Geçmiş" sayfası.
    /// En yeni başta, en fazla 50 koşu. Bot koşuları yazılmaz.
    /// </summary>
    public static class KosuGecmisi
    {
        public const int EnFazla = 50;
        public const string Anahtar = "Gecmis.Kosular";

        [Serializable]
        sealed class Kutu { public List<GecmisKaydi> k = new List<GecmisKaydi>(); }

        public static string Yaz(List<GecmisKaydi> l) => JsonUtility.ToJson(new Kutu { k = l });

        public static List<GecmisKaydi> Oku(string json)
        {
            if (string.IsNullOrEmpty(json)) return new List<GecmisKaydi>();
            try { return JsonUtility.FromJson<Kutu>(json)?.k ?? new List<GecmisKaydi>(); }
            catch (Exception) { return new List<GecmisKaydi>(); }
        }

        public static void Ekle(List<GecmisKaydi> l, GecmisKaydi k)
        {
            l.Insert(0, k);
            if (l.Count > EnFazla) l.RemoveRange(EnFazla, l.Count - EnFazla);
        }

        /// <summary>a, b'den iyi mi: kazanan önce, sonra uzun süre, sonra yüksek seviye.</summary>
        public static bool DahaIyi(GecmisKaydi a, GecmisKaydi b)
        {
            if (a.kazandi != b.kazandi) return a.kazandi;
            if (Math.Abs(a.sure - b.sure) >= 1f) return a.sure > b.sure;
            return a.seviye > b.seviye;
        }

        /// <summary>Bu moddaki en iyi koşunun sırası; yoksa -1. Eşitlikte eski olan kalır.</summary>
        public static int EnIyi(List<GecmisKaydi> l, RunMode mod)
        {
            int best = -1;
            for (int i = l.Count - 1; i >= 0; i--)
                if (l[i].mod == mod && (best < 0 || DahaIyi(l[i], l[best]))) best = i;
            return best;
        }

        public static string GoreliGun(DateTime simdi, DateTime o)
        {
            int gun = (simdi.Date - o.Date).Days;
            if (gun <= 0) return "Bugün";
            if (gun == 1) return "Dün";
            if (gun < 7) return $"{gun} gün önce";
            return o.ToString("dd.MM.yyyy");
        }

        public static string Sure(float s) => $"{(int)s / 60}:{(int)s % 60:00}";

        public static string SureSeviye(GecmisKaydi k) => $"{Sure(k.sure)} · Sv {k.seviye}";

        public static string ModAdi(RunMode m) => m == RunMode.Sonsuz ? "Sonsuz" : "Bölüm";

        /// <summary>Geçmiş sayfasındaki tarih: "Dün 21:40" ya da "12.11.2026 21:40".</summary>
        public static string TarihSaat(DateTime simdi, DateTime o) => $"{GoreliGun(simdi, o)} {o:HH:mm}";

        // ---------- Kalıcı kayıt ----------

        public static List<GecmisKaydi> Yukle() => Oku(PlayerPrefs.GetString(Anahtar, ""));

        public static void Kaydet(GecmisKaydi k)
        {
            var l = Yukle();
            Ekle(l, k);
            PlayerPrefs.SetString(Anahtar, Yaz(l));
            PlayerPrefs.Save();
        }
    }
}
