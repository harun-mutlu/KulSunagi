using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>Lav Sunağı mobları ve eliteleri: prefabları kurar, RunConfig'e bağlar. Sahneyi yeniden kurmaz.</summary>
    public static class SahneKurucuLav
    {
        const string Data = "Assets/_Game/Data";
        const string Dokular = "Assets/_Game/Art/Monsters/Dokular";

        static RunConfig Ayarlar() => AssetDatabase.LoadAssetAtPath<RunConfig>(Data + "/KosuAyarlari.asset");

        /// <summary>Magma Balçığı ve küçüğü: Balçık modeli, koyu kaya gövde, parlayan lav çatlakları, kodla zıplama.</summary>
        public static string BalcikKur()
        {
            var catlak = CatlakDokusu(Dokular + "/MagmaBalcik_Catlak.png");
            var mat = SahneKurucu.Malzeme("MagmaBalcik", new Color(0.12f, 0.08f, 0.07f), emission: new Color(1f, 0.35f, 0.05f) * 2f, smooth: 0.35f);
            mat.SetTexture("_EmissionMap", catlak);
            EditorUtility.SetDirty(mat);
            var mesh = KureselUvMesh(DunyaKurucu.MeshOf("Balcik"), Data + "/Meshes/MagmaBalcik.asset");
            var cfg = Ayarlar();
            cfg.magmaSlimePrefab = SahneKurucu.BalcikPrefabi("MagmaBalcik", 1f, EnemyKind.MagmaSlime, mat, mesh);
            cfg.magmaSlimeSmallPrefab = SahneKurucu.BalcikPrefabi("MagmaBalcikKucuk", 0.55f, EnemyKind.MagmaSlimeSmall, mat, mesh);
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            return $"Prefablar: {cfg.magmaSlimePrefab.name}, {cfg.magmaSlimeSmallPrefab.name} (kodla zıplama, VAT yok), doku {catlak.width}px" + " | " + LavMobAyari.Uygula();
        }

        /// <summary>
        /// Kor Akrebi elitesi: Akrep prefabının kopyası, 1,6 kat büyük, kor tonlu malzeme. VAT kapalı (elite Animator'la oynar,
        /// VAT kendi malzemesiyle çizip tonu silerdi). Akrebin kendi animatörüne ve prefabına dokunmaz.
        /// </summary>
        public static string KorAkrebiKur()
        {
            const string kaynak = Data + "/Prefabs/Akrep.prefab", hedef = Data + "/Prefabs/KorAkrebi.prefab";
            AssetDatabase.DeleteAsset(hedef);
            if (!AssetDatabase.CopyAsset(kaynak, hedef)) throw new System.Exception("Akrep prefabı kopyalanamadı");
            var kok = PrefabUtility.LoadPrefabContents(hedef);
            try
            {
                var e = kok.GetComponent<Enemy>();
                e.kind = EnemyKind.KorAkrebi;
                e.vat = null;
                foreach (Transform c in kok.transform) c.localScale *= 1.6f;
                var tonlar = new Dictionary<Material, Material>();
                foreach (var r in kok.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null) continue;
                        if (!tonlar.TryGetValue(mats[i], out var t)) tonlar[mats[i]] = t = TonluKopya(mats[i], "KorAkrebi", new Color(1.3f, 0.55f, 0.35f), new Color(0.55f, 0.14f, 0.02f));
                        mats[i] = t;
                    }
                    r.sharedMaterials = mats;
                    r.enabled = true;
                }
                PrefabUtility.SaveAsPrefabAsset(kok, hedef);
            }
            finally { PrefabUtility.UnloadPrefabContents(kok); }
            var cfg = Ayarlar();
            cfg.korAkrebiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(hedef);
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            return $"Prefab: KorAkrebi (Akrep kopyası x1.6, ton, VAT yok), malzeme {AssetDatabase.GetAssetPath(cfg.korAkrebiPrefab)}" + " | " + LavMobAyari.Uygula();
        }

        /// <summary>
        /// Kor Ruhu: Blender'da yapılan küçük model (çekirdek, 7 alev dili, iki göz). Gövde yerden ~1 m yukarıda süzülür,
        /// alev dilleri kodla titrer (ProceduralAnim.Float). Malzemeler parça adına göre ışıyan URP malzemeleriyle değişir.
        /// </summary>
        public static string KorRuhuKur()
        {
            const string fbx = "Assets/_Game/Art/Monsters/KorRuhu.fbx";
            var kaynak = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (kaynak == null) throw new System.Exception("KorRuhu.fbx yok");
            var govdeMat = SahneKurucu.Malzeme("KorRuhu_Govde", new Color(0.55f, 0.12f, 0.02f), emission: new Color(1f, 0.32f, 0.04f) * 2.2f, smooth: 0.3f);
            var alevMat = SahneKurucu.Malzeme("KorRuhu_Alev", new Color(1f, 0.55f, 0.1f), emission: new Color(1f, 0.5f, 0.08f) * 3f, smooth: 0.1f);
            var gozMat = SahneKurucu.Malzeme("KorRuhu_Goz", new Color(1f, 0.95f, 0.75f), emission: new Color(1f, 0.92f, 0.6f) * 5f, smooth: 0.1f);

            var root = new GameObject("KorRuhu");
            root.AddComponent<Enemy>().kind = EnemyKind.EmberSpirit;
            var ucus = new GameObject("Ucus").transform;
            ucus.SetParent(root.transform, false);
            ucus.localPosition = Vector3.up * 1.0f;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(kaynak);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.SetParent(ucus, false);
            model.transform.localScale = Vector3.one * 1.3f;
            var alevler = new List<Transform>();
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name;
                var m = n.StartsWith("Alev") ? alevMat : n.StartsWith("Goz") ? gozMat : govdeMat;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (n.StartsWith("Alev")) alevler.Add(r.transform);
            }
            var anim = root.AddComponent<ProceduralAnim>();
            anim.mode = ProceduralAnim.Mode.Float;
            anim.body = ucus;
            anim.flames = alevler.ToArray();
            var prefab = SahneKurucu.KaydetPrefab(root, "KorRuhu");
            var cfg = Ayarlar();
            cfg.emberSpiritPrefab = prefab;
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            return $"Prefab: KorRuhu, {alevler.Count} alev dili | " + SahneKurucu.IsimaAnahtarlari() + " | " + LavMobAyari.Uygula();
        }

        /// <summary>
        /// Obsidyen Golem: Rock Golem modeli (paletli doku). Mavi palet hücreleri turuncu-kırmızı kor ışımasına,
        /// geri kalan taş obsidyen siyahına çevrilir.
        /// </summary>
        public static string GolemKur()
        {
            var p = SahneKurucu.CanavarPrefabi("ObsidyenGolem", 2.8f, EnemyKind.ObsidianGolem, run: "Kos", attack: "Saldiri", death: "Olum", loops: new[] { "Kos" });
            p = SahneKurucuElite.GercekBoyut(p, 2.8f);
            bool Mavi(Color c) => c.b > c.r + 0.08f && c.b >= c.g;
            int n = SahneKurucuElite.Boya(p,
                (ad, c) => Mavi(c) ? new Color(0.35f, 0.08f, 0.02f) : DokuIsleme.Carp(DokuIsleme.Doygunluk(c, 0.1f), new Color(0.28f, 0.26f, 0.27f)),
                (ad, c) => Mavi(c) ? new Color(1f, 0.3f, 0.05f) * Mathf.Lerp(0.6f, 1f, DokuIsleme.Parlaklik(c)) : Color.black,
                Color.white * 2.5f);
            var cfg = Ayarlar(); cfg.golemPrefab = p; EditorUtility.SetDirty(cfg); AssetDatabase.SaveAssets();
            return $"Prefab: ObsidyenGolem, {n} malzeme | " + SahneKurucu.IsimaAnahtarlari() + " | " + LavMobAyari.Uygula();
        }

        /// <summary>Kor Kraliçesi: Fireborne Blight Queen; parlak kırmızı-turuncu bölgeler (kesecikler) kor gibi ışır.</summary>
        public static string KraliceKur()
        {
            var p = SahneKurucu.CanavarPrefabi("KorKralicesi", 3.4f, EnemyKind.BlightQueen, run: "Kos", attack: "Saldiri", death: null, loops: new[] { "Kos" });
            p = SahneKurucuElite.GercekBoyut(p, 3.4f);
            bool Sicak(Color c) => c.r > 0.55f && c.r > c.g * 1.8f && DokuIsleme.Parlaklik(c) > 0.3f;
            int n = SahneKurucuElite.Boya(p,
                (ad, c) => c,
                (ad, c) => !ad.Contains("Teeth") && Sicak(c) ? new Color(1f, 0.45f, 0.1f) * DokuIsleme.Parlaklik(c) : Color.black,
                Color.white * 2f);
            var cfg = Ayarlar(); cfg.queenPrefab = p; EditorUtility.SetDirty(cfg); AssetDatabase.SaveAssets();
            return $"Prefab: KorKralicesi, {n} malzeme | " + SahneKurucu.IsimaAnahtarlari() + " | " + LavMobAyari.Uygula();
        }

        /// <summary>Malzemenin tonlu kopyası (Data/Materials/Canavar/ad.mat): taban rengi çarpılır, hafif kor ışıması eklenir.</summary>
        static Material TonluKopya(Material m, string ad, Color ton, Color isima)
        {
            string yol = $"{Data}/Materials/Canavar/{ad}.mat";
            AssetDatabase.DeleteAsset(yol);
            var k = new Material(m) { name = ad };
            var c = k.HasProperty("_BaseColor") ? k.GetColor("_BaseColor") : Color.white;
            k.SetColor("_BaseColor", new Color(c.r * ton.r, c.g * ton.g, c.b * ton.b, c.a));
            k.EnableKeyword("_EMISSION");
            k.SetColor("_EmissionColor", isima);
            k.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            AssetDatabase.CreateAsset(k, yol);
            return k;
        }

        /// <summary>Magma Devi: dokuları 1024'e küçültür, Humanoid prefabı kurar, RunConfig'e bağlar.</summary>
        public static string MagmaDeviKur()
        {
            int kucuk = 0;
            foreach (var f in Directory.GetFiles(Dokular + "/MagmaDevi", "*.png"))
                if (DokuIsleme.Kucult(f.Replace(Path.DirectorySeparatorChar, '/'), 1024)) kucuk++;
            AssetDatabase.Refresh();
            var p = SahneKurucu.MagmaDeviPrefabi(out var rapor);
            var cfg = Ayarlar(); cfg.magmaGiantPrefab = p; EditorUtility.SetDirty(cfg); AssetDatabase.SaveAssets();
            return $"Prefab: MagmaDevi, {kucuk} doku küçüldü | {rapor} | " + SahneKurucu.IsimaAnahtarlari() + " | " + LavMobAyari.Uygula();
        }

        /// <summary>Lav prefablarının küçük resimleri (D:/OyunGelistirme/Proje/komut/lav_*.png), görünüş kontrolü için.</summary>
        public static string Resimler()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var ad in new[] { "MagmaBalcik", "KorRuhu", "ObsidyenGolem", "KorAkrebi", "KorKralicesi" })
            {
                string yol = $"{Data}/Prefabs/{ad}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(yol) == null) continue;
                sb.Append(Teshis.PrefabResmi(yol, $"D:/OyunGelistirme/Proje/komut/lav_{ad}.png", 150f)).AppendLine();
            }
            var mm = AssetDatabase.LoadAssetAtPath<Mesh>(Data + "/Meshes/MagmaBalcik.asset");
            if (mm != null) sb.Append($"MagmaBalcik mesh: {mm.vertexCount} köşe, uv {mm.uv.Length}, alt mesh {mm.subMeshCount}, boyut {mm.bounds.size}");
            return sb.ToString();
        }

        /// <summary>Balçık modelinde UV yok: kopyasına küresel UV (merkezden yön) yazar, çatlak dokusu yüzeye sarılsın.</summary>
        static Mesh KureselUvMesh(Mesh kaynak, string yol)
        {
            var m = Object.Instantiate(kaynak);
            m.name = "MagmaBalcik";
            var v = m.vertices;
            var c = m.bounds.center;
            var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                var d = (v[i] - c).normalized;
                uv[i] = new Vector2(Mathf.Atan2(d.x, d.z) / (2f * Mathf.PI) + 0.5f, d.y * 0.5f + 0.5f);
            }
            m.uv = uv;
            AssetDatabase.DeleteAsset(yol);
            AssetDatabase.CreateAsset(m, yol);
            return m;
        }

        /// <summary>Lav çatlağı dokusu: Voronoi hücre kenarları parlak, içleri karanlık (emission maskesi). Kodla üretilir.</summary>
        static Texture2D CatlakDokusu(string yol)
        {
            const int N = 256, Hucre = 4;
            var rng = new System.Random(4242);
            var noktalar = new List<Vector2>();
            for (int y = 0; y < Hucre; y++) for (int x = 0; x < Hucre; x++)
                noktalar.Add(new Vector2((x + (float)rng.NextDouble()) / Hucre, (y + (float)rng.NextDouble()) / Hucre));
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    var p = new Vector2((x + 0.5f) / N, (y + 0.5f) / N);
                    float d1 = 9f, d2 = 9f;
                    foreach (var q in noktalar)
                        for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++)
                        {
                            float d = (p - (q + new Vector2(ox, oy))).magnitude; // döşenebilir
                            if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
                        }
                    float kenar = Mathf.Clamp01(1f - (d2 - d1) * Hucre * 1.6f);
                    float v = Mathf.Pow(kenar, 2f);
                    byte b = (byte)(v * 255f);
                    px[y * N + x] = new Color32(b, b, b, 255);
                }
            tex.SetPixels32(px);
            File.WriteAllBytes(yol, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(yol);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
        }
    }
}
