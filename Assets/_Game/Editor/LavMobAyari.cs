using System.IO;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>
    /// Lav Sunağı mob parlaklığı (Harun 2026-12-06): çok parlayanlar biraz kısılır, karanlıkta kaybolan
    /// akreplerin gövdesine Magma Devi'ndeki gibi ufak lav benekleri serpilir. Var olan malzemeleri yerinde ayarlar;
    /// tekrar çalıştırmak aynı sonucu verir (benekli doku her seferinde özgün ışıma dokusundan yeniden üretilir).
    /// </summary>
    public static class LavMobAyari
    {
        const string Mat = "Assets/_Game/Data/Materials";
        const string Dokular = "Assets/_Game/Art/Monsters/Dokular";

        // Kısılan ışımalar: malzeme yolu, yeni ışıma (eski değer yorumda)
        static readonly (string yol, Color isima)[] Kisilan =
        {
            ($"{Mat}/Canavar/MagmaDevi_MagmaDevi.mat", new Color(1f, 0.55f, 0.3f) * 1.9f),   // 2.6
            ($"{Mat}/Canavar/KorKralicesi_Body.mat", Color.white * 1.5f),                    // 2
            ($"{Mat}/Canavar/KorKralicesi_Legs.001.mat", Color.white * 1.5f),                // 2
            ($"{Mat}/Canavar/KorKralicesi_Eyes.mat", Color.white * 1.5f),                    // 2
            ($"{Mat}/Canavar/KorKralicesi_Teeth.mat", Color.white * 1.5f),                   // 2
            ($"{Mat}/KorRuhu_Govde.mat", new Color(1f, 0.32f, 0.04f) * 1.6f),                // 2.2
            ($"{Mat}/KorRuhu_Alev.mat", new Color(1f, 0.5f, 0.08f) * 2.2f),                  // 3
            ($"{Mat}/KorRuhu_Goz.mat", new Color(1f, 0.92f, 0.6f) * 3.5f),                   // 5
            ($"{Mat}/MagmaBalcik.mat", new Color(1f, 0.35f, 0.05f) * 1.6f),                  // 2
        };

        // Benek serpilen karanlık moblar: malzeme yolu, benekli dokunun kaydedileceği yer
        // Benek serpilen karanlık moblar: malzeme yolu, kaynak ışıma dokusu, benekli dokunun kaydedileceği yer
        const string AkrepIsima = Dokular + "/Akrep/scorpion_emisyon.png";
        // iri: küçük akrepte benek uzaktan seçilsin diye daha büyük
        static readonly (string yol, string kaynak, string doku, float iri, float isima)[] Beneklenen =
        {
            ($"{Mat}/Canavar/Akrep_scorpion.mat", AkrepIsima, $"{Dokular}/Akrep/Akrep_LavBenek.png", 1.8f, 1.8f),
            ($"{Mat}/Canavar/KorAkrebi.mat", AkrepIsima, $"{Dokular}/Akrep/KorAkrebi_LavBenek.png", 1f, 1.7f),
            ($"{Mat}/Canavar/ObsidyenGolem_GolemTas.mat", Dokular + "/ObsidyenGolem/Material_001_renk_isima.png", $"{Dokular}/ObsidyenGolem/Golem_LavBenek.png", 1f, 2.2f),
        };

        static readonly Color Lav = new Color(1f, 0.42f, 0.08f);

        public static string Uygula()
        {
            int k = 0, b = 0;
            foreach (var (yol, isima) in Kisilan)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
                if (m == null) continue;
                m.SetColor("_EmissionColor", isima);
                EditorUtility.SetDirty(m);
                k++;
            }
            foreach (var (yol, kaynak, doku, iri, isima) in Beneklenen)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
                if (m == null) continue;
                Benekle(m, kaynak, doku, iri, isima);
                b++;
            }
            int v = VatEsitle();
            AssetDatabase.SaveAssets();
            return $"Kısılan {k} malzeme, beneklenen {b} malzeme, VAT kopyası {v}.";
        }

        /// <summary>
        /// Sürü çizimi (VAT) malzemenin pişirme anındaki kopyasını kullanır ("Vat_" + ad): ışıma ayarı oraya da yazılır.
        /// </summary>
        static int VatEsitle()
        {
            var kaynaklar = new System.Collections.Generic.Dictionary<string, Material>();
            foreach (var (yol, _) in Kisilan) Ekle(yol);
            foreach (var t in Beneklenen) Ekle(t.yol);
            void Ekle(string yol) { var m = AssetDatabase.LoadAssetAtPath<Material>(yol); if (m) kaynaklar["Vat_" + m.name] = m; }

            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:VatVeri"))
            {
                var veri = AssetDatabase.LoadAssetAtPath<VatVeri>(AssetDatabase.GUIDToAssetPath(guid));
                if (veri == null || veri.malzemeler == null) continue;
                foreach (var vm in veri.malzemeler)
                {
                    if (vm == null || !kaynaklar.TryGetValue(vm.name, out var src)) continue;
                    vm.EnableKeyword("_EMISSION");
                    vm.SetTexture("_EmissionMap", src.GetTexture("_EmissionMap"));
                    vm.SetColor("_EmissionColor", src.GetColor("_EmissionColor"));
                    vm.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    EditorUtility.SetDirty(vm);
                    n++;
                }
                EditorUtility.SetDirty(veri);
            }
            return n;
        }

        /// <summary>Malzemenin kendi ışıma dokusunu kaynak alır, üstüne ufak lav benekleri serpip yeni dokuyu bağlar.</summary>
        static void Benekle(Material m, string kaynakYol, string hedef, float iri, float isima)
        {
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!File.Exists(kaynakYol) || !src.LoadImage(File.ReadAllBytes(kaynakYol)))
            {
                src.Reinitialize(256, 256);
                var siyah = new Color32[256 * 256];
                src.SetPixels32(siyah);
            }
            int w = src.width, h = src.height;
            var px = src.GetPixels32();
            var mask = BenekMaskesi(w, h, 7777, iri);
            for (int i = 0; i < px.Length; i++)
            {
                var c = (Color)px[i];
                float v = mask[i];
                // Kendi ışıması biraz kalır (eski kor tonu), benek yerinde lav rengi
                px[i] = (Color32)Color.Lerp(c * 0.8f, Lav, v);
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            File.WriteAllBytes(hedef, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(src);
            AssetDatabase.ImportAsset(hedef);
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(hedef));
            m.SetColor("_EmissionColor", Color.white * isima);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m);
        }

        /// <summary>Seyrek, yumuşak kenarlı küçük lav benekleri (0-1). Doku boyutuna göre ölçeklenir.</summary>
        public static float[] BenekMaskesi(int w, int h, int tohum, float iri = 1f)
        {
            var m = new float[w * h];
            var rng = new System.Random(tohum);
            float s = Mathf.Min(w, h) / 256f * iri;
            int adet = Mathf.RoundToInt(55f * (w * h) / (256f * 256f) / (s * s) * Mathf.Sqrt(iri));
            for (int n = 0; n < adet; n++)
            {
                float cx = (float)rng.NextDouble() * w, cy = (float)rng.NextDouble() * h;
                float r = (1.2f + (float)rng.NextDouble() * 2.3f) * s;
                int x0 = Mathf.FloorToInt(cx - r - 1), x1 = Mathf.CeilToInt(cx + r + 1);
                int y0 = Mathf.FloorToInt(cy - r - 1), y1 = Mathf.CeilToInt(cy + r + 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        int xx = ((x % w) + w) % w, yy = ((y % h) + h) % h;
                        float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / r;
                        float v = Mathf.Clamp01(1.25f - d);
                        int i = yy * w + xx;
                        if (v > m[i]) m[i] = v;
                    }
            }
            return m;
        }
    }
}
