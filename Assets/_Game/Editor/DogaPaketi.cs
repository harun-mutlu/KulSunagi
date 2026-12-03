using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>
    /// Quaternius Stylized Nature MegaKit (CC0, quaternius.com) modellerini projeye alır: seçilen FBX'ler
    /// Art/Environment altına "Q_" önekiyle, dokular Data/Textures altına kopyalanır; malzemeler URP Lit olarak kurulur
    /// ve FBX içindeki malzeme adlarına eşlenir. Blender'da yapılan Küllü Orman modelleri de aynı malzemeleri kullanır.
    /// </summary>
    public static class DogaPaketi
    {
        const string Kaynak = "D:/OyunGelistirme/Araclar/_indirilenler/quaternius_nature";
        const string Env = DunyaKurucu.Env;
        const string Dokular = "Assets/_Game/Data/Textures";
        const string Malzemeler = "Assets/_Game/Data/Materials";

        /// <summary>Küllü Orman'da kullanılan paket modelleri.</summary>
        public static readonly string[] Modeller =
        {
            "Pine_1", "Pine_2", "Pine_3", "Pine_4", "Pine_5",
            "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5",
            "DeadTree_1", "DeadTree_2", "DeadTree_3", "DeadTree_4", "DeadTree_5",
            "Fern_1", "Mushroom_Common", "Mushroom_Laetiporus", "Bush_Common", "Plant_1", "Plant_7",
            "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3",
            "Pebble_Round_1", "Pebble_Round_2", "Pebble_Round_3",
            "Grass_Common_Short", "Grass_Wispy_Short",
        };

        /// <summary>(FBX'teki malzeme adı, proje malzemesi, renk dokusu, normal dokusu, yaprak mı (kesik alfa, çift yüz), renk çarpanı).</summary>
        static readonly (string fbx, string ad, string renk, string normal, bool yaprak, Color renkCarpani)[] Eslesme =
        {
            ("Bark_NormalTree", "Q_Kabuk", "Bark_NormalTree", "Bark_NormalTree_Normal", false, new Color(0.85f, 0.8f, 0.78f)),
            ("Bark_DeadTree", "Q_KabukYanik", "Bark_DeadTree", "Bark_DeadTree_Normal", false, new Color(0.38f, 0.34f, 0.33f)),
            ("Bark_TwistedTree", "Q_KabukEgri", "Bark_TwistedTree", "Bark_TwistedTree_Normal", false, Color.white),
            ("Leaves_Pine", "Q_YaprakCam", "Leaf_Pine_C", null, true, new Color(0.78f, 0.82f, 0.74f)),
            ("Leaves_NormalTree", "Q_YaprakMese", "Leaves_NormalTree_C", null, true, new Color(0.82f, 0.82f, 0.7f)),
            ("Leaves_TwistedTree", "Q_YaprakCali", "Leaves_TwistedTree_C", null, true, new Color(0.7f, 0.72f, 0.6f)),
            ("Leaves", "Q_Yapraklar", "Leaves", null, true, new Color(0.8f, 0.8f, 0.72f)),
            ("Material", "Q_CaliGovde", null, null, false, new Color(0.3f, 0.24f, 0.18f)),
            ("Mushrooms", "Q_Mantar", "Mushrooms", null, false, Color.white),
            ("Rocks", "Q_KayaYosun", "Rocks_Diffuse", null, false, new Color(0.85f, 0.85f, 0.85f)),
            ("PathRocks", "Q_Cakil", "PathRocks_Diffuse", null, false, new Color(0.7f, 0.68f, 0.66f)),
            ("Grass", "Q_Ot", "Grass", null, true, new Color(0.62f, 0.6f, 0.45f)),
        };

        public static string Yolu(string model) => $"{Env}/Q_{model}.fbx";

        /// <summary>Dokuları ve modelleri kopyalar (varsa dokunmaz), malzemeleri kurar, FBX'leri eşler.</summary>
        public static string Al()
        {
            int kopya = 0;
            foreach (var e in Eslesme)
            {
                foreach (var d in new[] { e.renk, e.normal })
                {
                    if (d == null) continue;
                    string hedef = $"{Dokular}/Q_{d}.png";
                    if (File.Exists(hedef)) continue;
                    File.Copy($"{Kaynak}/Textures/{d}.png", hedef);
                    kopya++;
                }
            }
            foreach (var m in Modeller)
            {
                string hedef = Yolu(m);
                if (File.Exists(hedef)) continue;
                File.Copy($"{Kaynak}/FBX (Unity)/{m}.fbx", hedef);
                kopya++;
            }
            AssetDatabase.Refresh();

            foreach (var e in Eslesme)
            {
                if (e.renk != null) DokuAyarla($"{Dokular}/Q_{e.renk}.png", false, e.yaprak);
                if (e.normal != null) DokuAyarla($"{Dokular}/Q_{e.normal}.png", true, false);
                Malzeme(e.ad, e.renk, e.normal, e.yaprak, e.renkCarpani);
            }
            Malzeme("Q_KayaKul", "Rocks_Diffuse", null, false, new Color(0.55f, 0.53f, 0.52f));
            AssetDatabase.SaveAssets();

            foreach (var m in Modeller) Esle(Yolu(m));
            return $"doğa paketi: {kopya} dosya kopyalandı, {Modeller.Length} model";
        }

        /// <summary>FBX'in malzemelerini proje malzemelerine bağlar (Blender modelleri için de kullanılır).</summary>
        public static void Esle(string yol)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(yol);
            if (imp == null) throw new System.Exception("model yok: " + yol);
            imp.animationType = ModelImporterAnimationType.None;
            imp.importAnimation = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
            foreach (var e in Eslesme) Bagla(imp, e.fbx, e.ad);
            foreach (var ad in new[] { "Q_Kabuk", "Q_KabukYanik", "Q_KayaYosun", "Q_KayaKul", "Q_Cakil", "Q_Yapraklar", "Q_YaprakCam", "Q_YaprakMese", "Q_Mantar" }) Bagla(imp, ad, ad);
            foreach (var ad in DunyaKurucu.MaterialNames) Bagla(imp, ad, ad);
            foreach (var ad in KulluOrmanModelleri.EkMalzemeler) Bagla(imp, ad, ad);
            foreach (var ad in HaritaModelleri.Malzemeler) Bagla(imp, ad, ad);
            imp.SaveAndReimport();
        }

        static void Bagla(ModelImporter imp, string kaynakAd, string projeAd)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{Malzemeler}/{projeAd}.mat");
            if (mat != null) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kaynakAd), mat);
        }

        static void DokuAyarla(string yol, bool normal, bool alfa)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(yol);
            bool degisti = false;
            var tur = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType != tur) { imp.textureType = tur; degisti = true; }
            if (imp.maxTextureSize > 1024) { imp.maxTextureSize = 1024; degisti = true; }
            if (imp.alphaIsTransparency != alfa) { imp.alphaIsTransparency = alfa; degisti = true; }
            if (alfa && !imp.mipMapsPreserveCoverage) { imp.mipMapsPreserveCoverage = true; imp.alphaTestReferenceValue = 0.5f; degisti = true; }
            if (degisti) imp.SaveAndReimport();
        }

        static Material Malzeme(string ad, string renk, string normal, bool yaprak, Color carpan)
        {
            string yol = $"{Malzemeler}/{ad}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, yol); }
            m.shader = shader;
            m.SetTexture("_BaseMap", renk != null ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dokular}/Q_{renk}.png") : null);
            m.SetColor("_BaseColor", carpan);
            if (normal != null)
            {
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dokular}/Q_{normal}.png"));
                m.EnableKeyword("_NORMALMAP");
            }
            m.SetFloat("_Smoothness", 0.08f);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_AlphaClip", yaprak ? 1f : 0f);
            m.SetFloat("_Cutoff", 0.5f);
            m.SetFloat("_Cull", yaprak ? 0f : 2f);
            if (yaprak) m.EnableKeyword("_ALPHATEST_ON"); else m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = yaprak ? (int)UnityEngine.Rendering.RenderQueue.AlphaTest : -1;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Teşhis: modellerin boyutları (m).</summary>
        public static string Boyutlar() => string.Join(" | ", Modeller.Select(m =>
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(Yolu(m));
            if (go == null) return m + ": yok";
            var b = new Bounds(); bool ilk = true;
            foreach (var r in go.GetComponentsInChildren<MeshFilter>())
            {
                var mb = r.sharedMesh.bounds;
                var w = new Bounds(r.transform.TransformPoint(mb.center), Vector3.Scale(mb.size, r.transform.lossyScale));
                if (ilk) { b = w; ilk = false; } else b.Encapsulate(w);
            }
            return $"{m}: {b.size.x:0.0}x{b.size.y:0.0}x{b.size.z:0.0}";
        }));
    }
}
