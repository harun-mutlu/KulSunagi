using System;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// "Oyunu sıfırla": Kül, Kül geliştirmeleri, başarımlar, kahraman zaferleri ve Sonsuz rekoru silinir.
    /// Ayarlar (ses, grafik, tuşlar, zorluk seçimi) kalır.
    /// </summary>
    public static class IlerlemeSifirlama
    {
        /// <summary>Onay düğmesi pencere açıldıktan bu kadar saniye sonra tıklanabilir (yanlışlıkla tıklamaya karşı).</summary>
        public const float OnayBekleme = 3f;

        public static void Sifirla(IKulStore store)
        {
            store.SetInt("Kul.Bakiye", 0);
            foreach (var u in KulInfo.All) store.SetInt("Kul." + u, 0);
            foreach (var a in AchievementInfo.All) store.SetInt("Basarim." + a, 0);
            foreach (CharacterId c in Enum.GetValues(typeof(CharacterId))) store.SetInt("Basarim.Zafer." + c, 0);
            store.SetInt(AchievementBook.ToplamOldurmeKey, 0);
            // Zorluk kilidi de baştan: yalnız Kolay açık
            store.SetInt(AchievementBook.EskiKayitKey, 0);
            store.SetInt(AchievementBook.GecisKey, 1);
            store.Save();
        }

        /// <summary>Oyundaki kalıcı kayıtta sıfırlar.</summary>
        public static void OyundaSifirla()
        {
            Sifirla(new PlayerPrefsKulStore());
            PlayerPrefs.DeleteKey("SonsuzRekor");
            PlayerPrefs.Save();
        }

        /// <summary>Onay düğmesinin yazısı: bekleme sürerken geri sayar.</summary>
        public static string OnayYazisi(float gecen) => gecen >= OnayBekleme ? "Sıfırla" : $"Sıfırla ({Mathf.CeilToInt(OnayBekleme - gecen)})";
    }
}
