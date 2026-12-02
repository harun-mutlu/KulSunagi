using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>
    /// Blender'da yapılan Küllü Orman modelleri (D:/OyunGelistirme/Blender/kullu_orman_modelleri.py): malzemeleri kurar,
    /// FBX'leri proje malzemelerine eşler.
    /// </summary>
    public static class KulluOrmanModelleri
    {
        public static readonly string[] Modeller =
        {
            "KO_KulAgaci", "KO_DikiliTas_1", "KO_DikiliTas_2", "KO_DikiliTas_3", "KO_DikiliTas_4", "KO_Kopru",
            "KO_Kulube_1", "KO_Kulube_2", "KO_Kulube_3", "KO_OdunYigini",
            "KO_Kutuk_Devrik_1", "KO_Kutuk_Devrik_2", "KO_Kutuk_Kesik_1", "KO_Kutuk_Kesik_2",
            "KO_KorCatlak_1", "KO_KorCatlak_2", "KO_KorCatlak_3",
        };

        public static readonly string[] EkMalzemeler = { "KorDamar", "Kor", "KulIz", "Ahsap", "AhsapKoyu", "AhsapKesik" };

        public static string Al()
        {
            SahneKurucu.Malzeme("KorDamar", new Color(1f, 0.42f, 0.12f), emission: new Color(1f, 0.38f, 0.08f) * 3.2f, smooth: 0.3f);
            SahneKurucu.Malzeme("Kor", new Color(1f, 0.45f, 0.12f), emission: new Color(1f, 0.35f, 0.06f) * 2.4f, smooth: 0.2f);
            SahneKurucu.Malzeme("KulIz", new Color(0.05f, 0.045f, 0.045f), smooth: 0.02f);
            SahneKurucu.Malzeme("Ahsap", new Color(0.36f, 0.26f, 0.17f), smooth: 0.08f);
            SahneKurucu.Malzeme("AhsapKoyu", new Color(0.18f, 0.13f, 0.1f), smooth: 0.05f);
            SahneKurucu.Malzeme("AhsapKesik", new Color(0.62f, 0.48f, 0.32f), smooth: 0.1f);
            AssetDatabase.SaveAssets();
            foreach (var m in Modeller) DogaPaketi.Esle($"{DunyaKurucu.Env}/{m}.fbx");
            return $"Küllü Orman modelleri: {Modeller.Length}";
        }

        /// <summary>Paket ve Blender modellerini birlikte alır.</summary>
        public static string HepsiniAl()
        {
            string a = DogaPaketi.Al();
            return a + " | " + Al();
        }
    }
}
