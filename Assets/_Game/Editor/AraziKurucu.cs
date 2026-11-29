using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>
    /// Unity Terrain'i <see cref="Zemin.Yukseklik"/> fonksiyonundan kurar (görüntü + çarpıştırıcı).
    /// Arazi verisi Assets/_Game/Data/Meshes/ZeminArazi.asset olarak kaydedilir.
    /// </summary>
    public static class AraziKurucu
    {
        const string DataPath = "Assets/_Game/Data/Meshes/ZeminArazi.asset";
        const string MaterialPath = "Assets/_Game/Data/Materials/Arazi.mat";
        /// <summary>2049 → 0,27 m/örnek: 3 m'lik uçurum kenarı keskin çıkar.</summary>
        public const int Cozunurluk = 2049;
        public const int KarisimCozunurlugu = 512;
        public const int KatmanSayisi = Zemin.KatmanSayisi;
        const string Indirilen = "D:/OyunGelistirme/Araclar/_indirilenler/ambientcg";
        const string Dokular = "Assets/_Game/Data/Textures";
        /// <summary>(ad, ambientCG kimliği, döşeme m) — sıra Zemin katman sırasıdır. Hepsi CC0 (ambientcg.com/license).</summary>
        static readonly (string ad, string id, float tile)[] Kaynaklar =
        {
            ("Toprak", "Ground103", 7f), ("Cakil", "Ground110", 9f), ("Kaya", "Rock051", 13f), ("Yosun", "Ground037", 8f),
        };

        public static Terrain Kur(Transform world, TerrainLayer[] layers)
        {
            float size = Zemin.HaritaYarisi * 2f;
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(DataPath);
            if (data == null)
            {
                data = new TerrainData();
                AssetDatabase.CreateAsset(data, DataPath);
            }
            data.heightmapResolution = Cozunurluk;
            data.size = new Vector3(size, Zemin.AzamiYukseklik, size);
            data.SetHeights(0, 0, Yukseklikler(Cozunurluk));
            data.terrainLayers = layers;
            data.alphamapResolution = KarisimCozunurlugu;
            data.baseMapResolution = 1024;
            data.SetAlphamaps(0, 0, Karisim(KarisimCozunurlugu));
            data.SetDetailResolution(0, 8);
            EditorUtility.SetDirty(data);

            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Zemin";
            go.transform.SetParent(world, false);
            go.transform.position = new Vector3(-Zemin.HaritaYarisi, 0f, -Zemin.HaritaYarisi);
            var t = go.GetComponent<Terrain>();
            t.materialTemplate = Malzeme();
            t.heightmapPixelError = 3f;
            t.basemapDistance = 120f;
            t.drawInstanced = true;
            t.drawTreesAndFoliage = false;
            t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            t.allowAutoConnect = false;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            return t;
        }

        /// <summary>Normalize yükseklikler, [z, x] sıralı.</summary>
        public static float[,] Yukseklikler(int res)
        {
            var h = new float[res, res];
            float size = Zemin.HaritaYarisi * 2f;
            for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                float wx = -Zemin.HaritaYarisi + x * size / (res - 1);
                float wz = -Zemin.HaritaYarisi + z * size / (res - 1);
                h[z, x] = Zemin.Yukseklik(wx, wz) / Zemin.AzamiYukseklik;
            }
            return h;
        }

        /// <summary>Katman ağırlıkları [z, x, katman]; her hücrede toplam 1.</summary>
        public static float[,,] Karisim(int res)
        {
            var a = new float[res, res, KatmanSayisi];
            var w = new float[KatmanSayisi];
            float size = Zemin.HaritaYarisi * 2f;
            for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                Zemin.Agirliklar(-Zemin.HaritaYarisi + (x + 0.5f) * size / res, -Zemin.HaritaYarisi + (z + 0.5f) * size / res, w);
                for (int k = 0; k < KatmanSayisi; k++) a[z, x, k] = w[k];
            }
            return a;
        }

        static Material Malzeme()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));
                AssetDatabase.CreateAsset(m, MaterialPath);
            }
            return m;
        }

        /// <summary>
        /// İndirilen ambientCG dokularından katmanları kurar: renk ve normal (GL) kopyalanır,
        /// maske (R metal 0, G AO, B 0, A pürüzsüzlük = 1 - pürüzlülük) üretilir.
        /// </summary>
        public static TerrainLayer[] Katmanlar()
        {
            var list = new TerrainLayer[Kaynaklar.Length];
            for (int i = 0; i < Kaynaklar.Length; i++)
            {
                var (ad, id, tile) = Kaynaklar[i];
                string src = $"{Indirilen}/{id}/{id}_2K-JPG";
                string renk = $"{Dokular}/Zemin_{ad}_Renk.jpg", normal = $"{Dokular}/Zemin_{ad}_Normal.jpg", maske = $"{Dokular}/Zemin_{ad}_Maske.png";
                if (!System.IO.File.Exists(renk)) System.IO.File.Copy(src + "_Color.jpg", renk);
                if (!System.IO.File.Exists(normal)) System.IO.File.Copy(src + "_NormalGL.jpg", normal);
                if (!System.IO.File.Exists(maske)) MaskeYaz(src + "_AmbientOcclusion.jpg", src + "_Roughness.jpg", maske);
                AssetDatabase.ImportAsset(renk); AssetDatabase.ImportAsset(normal); AssetDatabase.ImportAsset(maske);
                Ayarla(renk, TextureImporterType.Default, true);
                Ayarla(normal, TextureImporterType.NormalMap, false);
                Ayarla(maske, TextureImporterType.Default, false);

                string path = $"Assets/_Game/Data/Materials/ZeminKatman_{ad}.terrainlayer";
                var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
                if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, path); }
                l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(renk);
                l.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(normal);
                l.maskMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(maske);
                l.normalScale = 1f;
                l.tileSize = Vector2.one * tile;
                l.tileOffset = new Vector2(i * 1.37f, i * 2.11f);
                l.metallic = 0f;
                l.smoothness = 1f;
                l.diffuseRemapMin = Vector4.zero;
                l.diffuseRemapMax = Vector4.one;
                l.maskMapRemapMin = Vector4.zero;
                l.maskMapRemapMax = Vector4.one;
                EditorUtility.SetDirty(l);
                list[i] = l;
            }
            AssetDatabase.SaveAssets();
            return list;
        }

        static void MaskeYaz(string aoPath, string roughPath, string outPath)
        {
            var ao = new Texture2D(2, 2); ao.LoadImage(System.IO.File.ReadAllBytes(aoPath));
            var ro = new Texture2D(2, 2); ro.LoadImage(System.IO.File.ReadAllBytes(roughPath));
            int w = ao.width, h = ao.height;
            if (ro.width != w || ro.height != h) throw new System.Exception("AO/pürüzlülük boyutu farklı: " + aoPath);
            var a = ao.GetPixels32(); var r = ro.GetPixels32();
            var o = new Color32[a.Length];
            for (int i = 0; i < a.Length; i++) o[i] = new Color32(0, a[i].r, 0, (byte)(255 - r[i].r));
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            t.SetPixels32(o); t.Apply();
            System.IO.File.WriteAllBytes(outPath, t.EncodeToPNG());
            Object.DestroyImmediate(ao); Object.DestroyImmediate(ro); Object.DestroyImmediate(t);
        }

        static void Ayarla(string path, TextureImporterType type, bool srgb)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = type;
            imp.sRGBTexture = srgb;
            imp.mipmapEnabled = true;
            imp.maxTextureSize = 2048;
            imp.anisoLevel = 8;
            imp.filterMode = FilterMode.Trilinear;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.SaveAndReimport();
        }

        /// <summary>Geçici tek katman: haritayı bir kez kaplayan renk dokusu (tekrar etmez).</summary>
        public static TerrainLayer[] GeciciKatman(Texture2D macro)
        {
            const string path = "Assets/_Game/Data/Materials/ZeminKatman_Gecici.terrainlayer";
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, path); }
            l.diffuseTexture = macro;
            l.tileSize = Vector2.one * Zemin.HaritaYarisi * 2f;
            l.tileOffset = Vector2.zero;
            l.smoothness = 0.05f;
            l.metallic = 0f;
            EditorUtility.SetDirty(l);
            return new[] { l };
        }
    }
}
