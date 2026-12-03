using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>
    /// Donmuş Mezarlık ve Lav Sunağı modelleri (D:/OyunGelistirme/Blender/harita_modelleri.py): malzemeleri kurar,
    /// FBX'leri proje malzemelerine eşler; doğa paketi modelleri için karlı ve kömürleşmiş malzeme kopyalarını üretir.
    /// </summary>
    public static class HaritaModelleri
    {
        public static readonly string[] Modeller =
        {
            "DM_Sapel", "DM_Kripta_1", "DM_Kripta_2", "DM_Kripta_3", "DM_MezarTasi_1", "DM_MezarTasi_2", "DM_MezarTasi_3",
            "DM_BuzKristal_1", "DM_BuzKristal_2", "DM_Fener", "DM_Heykel", "DM_KarYigini_1", "DM_KarYigini_2", "DM_Gol", "DM_Cit",
            "LS_Tapinak", "LS_Bazalt_1", "LS_Bazalt_2", "LS_Bazalt_3", "LS_Diken_1", "LS_Diken_2", "LS_Baca", "LS_TasKopru", "LS_Yanardag",
        };

        public static readonly string[] Malzemeler =
        {
            "SapelTas", "SapelCati", "KarBeyaz", "VitrayMavi", "MezarTas", "BuzKristal", "FenerIsik", "Buz", "BuzCatlak",
            "TapinakTas", "Bazalt", "BazaltUst", "Lav", "Obsidyen",
        };

        /// <summary>Paket modellerinin bölgeye göre yeniden renklendirilen malzemeleri: (yeni ad, kaynak, renk çarpanı).</summary>
        static readonly (string ad, string kaynak, Color renk)[] Kopyalar =
        {
            ("Q_YaprakCamKarli", "Q_YaprakCam", new Color(0.86f, 0.93f, 1f)),
            ("Q_KabukKarli", "Q_Kabuk", new Color(0.5f, 0.5f, 0.55f)),
            ("Q_KayaKarli", "Q_KayaYosun", new Color(0.62f, 0.7f, 0.8f)),
            ("Q_OtKiragi", "Q_Ot", new Color(0.72f, 0.82f, 0.9f)),
            ("Q_KabukKomur", "Q_KabukYanik", new Color(0.13f, 0.1f, 0.1f)),
            ("Q_KayaBazalt", "Q_KayaKul", new Color(0.2f, 0.16f, 0.15f)),
        };

        const string Mat = "Assets/_Game/Data/Materials";

        public static Material Malzeme(string ad) => AssetDatabase.LoadAssetAtPath<Material>($"{Mat}/{ad}.mat");

        /// <summary>Malzemenin ana dokusunu griye çekip kar beyazına karıştırır (alfa aynı), yeni PNG olarak bağlar.</summary>
        static void KarliDoku(string malzeme, string dokuAdi, float kar)
        {
            var m = Malzeme(malzeme);
            var src = m != null ? m.GetTexture("_BaseMap") as Texture2D : null;
            if (src == null) return;
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0); t.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels();
            var soguk = new Color(0.72f, 0.8f, 0.92f); var beyaz = new Color(0.93f, 0.96f, 1f);
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                var g = new Color(l * soguk.r, l * soguk.g, l * soguk.b) * 1.35f;
                var o = Color.Lerp(g, beyaz, kar * Mathf.Clamp01(0.4f + l * 1.5f));
                o.a = c.a;
                px[i] = o;
            }
            t.SetPixels(px); t.Apply();
            string yol = $"{DunyaKurucu.Env}/{dokuAdi}.png";
            System.IO.File.WriteAllBytes(yol, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(yol);
            var imp = (TextureImporter)AssetImporter.GetAtPath(yol);
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(yol));
            m.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(m);
        }

        public static string Al()
        {
            SahneKurucu.Malzeme("SapelTas", new Color(0.46f, 0.49f, 0.55f), smooth: 0.1f);
            SahneKurucu.Malzeme("SapelCati", new Color(0.15f, 0.18f, 0.23f), smooth: 0.2f);
            SahneKurucu.Malzeme("KarBeyaz", new Color(0.86f, 0.92f, 0.98f), smooth: 0.3f);
            SahneKurucu.Malzeme("VitrayMavi", new Color(0.3f, 0.55f, 1f), emission: new Color(0.3f, 0.6f, 1f) * 2.2f, smooth: 0.6f);
            SahneKurucu.Malzeme("MezarTas", new Color(0.5f, 0.54f, 0.6f), smooth: 0.08f);
            SahneKurucu.Malzeme("BuzKristal", new Color(0.55f, 0.85f, 1f), emission: new Color(0.35f, 0.75f, 1f) * 1.6f, smooth: 0.9f);
            SahneKurucu.Malzeme("FenerIsik", new Color(1f, 0.78f, 0.45f), emission: new Color(1f, 0.7f, 0.35f) * 3.5f, smooth: 0.5f);
            SahneKurucu.Malzeme("Buz", new Color(0.3f, 0.42f, 0.52f), smooth: 0.62f);
            SahneKurucu.Malzeme("BuzCatlak", new Color(0.85f, 0.95f, 1f), emission: new Color(0.45f, 0.7f, 0.9f) * 0.6f, smooth: 0.5f);
            SahneKurucu.Malzeme("TapinakTas", new Color(0.3f, 0.22f, 0.19f), smooth: 0.1f);
            SahneKurucu.Malzeme("Bazalt", new Color(0.12f, 0.105f, 0.105f), smooth: 0.18f);
            SahneKurucu.Malzeme("BazaltUst", new Color(0.2f, 0.15f, 0.13f), smooth: 0.1f);
            SahneKurucu.Malzeme("Lav", new Color(1f, 0.38f, 0.1f), emission: new Color(1f, 0.32f, 0.06f) * 4.5f, smooth: 0.4f);
            SahneKurucu.Malzeme("Obsidyen", new Color(0.04f, 0.03f, 0.05f), smooth: 0.92f);
            foreach (var (ad, kaynak, renk) in Kopyalar)
            {
                var src = Malzeme(kaynak);
                if (src == null) throw new System.Exception("kaynak malzeme yok: " + kaynak);
                var m = Malzeme(ad);
                if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, $"{Mat}/{ad}.mat"); }
                else m.CopyPropertiesFromMaterial(src);
                m.SetColor("_BaseColor", renk);
                EditorUtility.SetDirty(m);
            }
            // Renk çarpanı yeşili beyaza çeviremez: karlı yaprak ve kırağı otu için dokunun soluk, karlı kopyası
            KarliDoku("Q_YaprakCamKarli", "Leaf_Pine_Karli", 0.55f);
            KarliDoku("Q_OtKiragi", "Ot_Kiragi", 0.45f);
            AssetDatabase.SaveAssets();
            foreach (var mo in Modeller) DogaPaketi.Esle($"{DunyaKurucu.Env}/{mo}.fbx");
            return $"harita modelleri: {Modeller.Length}";
        }
    }
}
