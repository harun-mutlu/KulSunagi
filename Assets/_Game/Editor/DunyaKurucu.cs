using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>
    /// Küllü Orman'ı harita verisinden kurar (Faz 7): dağ halkası ve kenarda sık orman, içeride 8 m geçitli korular
    /// (yeşil çam, meşe, yanık ölü ağaç), kayalar, kütükler, eğreltiler; simge yapılar (Kül Ağacı, dikili taşlar,
    /// oduncu köyü, dere köprüleri), kor çatlakları ve sunaklar. Ağaç ve bitkiler Quaternius Stylized Nature MegaKit (CC0).
    /// </summary>
    public static partial class DunyaKurucu
    {
        public const string Env = "Assets/_Game/Art/Environment";
        const string Data = "Assets/_Game/Data";

        public static readonly string[] MaterialNames =
        {
            "Govde", "GovdeKoyu", "Yaprak1", "Yaprak2", "Yaprak3", "Cimen", "CicekSari", "CicekMor",
            "Kaya", "TasAcik", "TasMezar", "Yosun", "Kemik", "AlevCekirdek", "Alev", "Kristal",
            "KayaKoyu", "KulKristal", "RuhCelik", "Demir", "Balcik", "GozBeyaz", "GozSiyah", "GozKirmizi", "Yarasa", "Altin",
        };

        /// <summary>Kurulumu izlenebilir yapmak için sırayla açılacak nesneler.</summary>
        public static readonly List<GameObject> Placed = new List<GameObject>();

        public static void ModelleriAyarla()
        {
            foreach (var path in Directory.GetFiles(Env, "*.fbx").Select(p => p.Replace('\\', '/')))
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                imp.animationType = ModelImporterAnimationType.None;
                imp.importAnimation = false;
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
                imp.importCameras = false;
                imp.importLights = false;
                foreach (var name in MaterialNames)
                {
                    var mat = AssetDatabase.LoadAssetAtPath<Material>($"{Data}/Materials/{name}.mat");
                    if (mat != null) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), mat);
                }
                imp.SaveAndReimport();
            }
        }

        public static GameObject Model(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Env}/{name}.fbx");
        public static Mesh MeshOf(string name) => AssetDatabase.LoadAllAssetsAtPath($"{Env}/{name}.fbx").OfType<Mesh>().First();
        public static Material[] MaterialsOf(string name) => Model(name).GetComponentInChildren<MeshRenderer>().sharedMaterials;

        public static void Kur(Transform world, int seed)
        {
            rng = new System.Random(seed);
            dolu.Temizle();
            Placed.Clear();
            var H = Zemin.Harita;
            float R = RunConfig.ArenaRadius;

            // 0) Boş kalacak yerler: başlangıç meydanı, rampa koridorları, kuru dere yatağı
            dolu.Ekle(H.baslangic, H.baslangicYaricapi + 2f);
            for (int i = 0; i < H.platolar.Length; i++)
            {
                var t = H.platolar[i];
                foreach (float aci in t.rampalar)
                {
                    float a = aci * Mathf.Deg2Rad;
                    var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    float kenar = Zemin.KenarYaricapi(i, a);
                    for (float u = -6f; u <= t.RampaBoyu + 10f; u += 3f) dolu.Ekle(t.Merkez + d * (kenar + u), HaritaVerisi.RampaGen * 0.5f + 1.5f);
                }
            }
            foreach (var dere in H.dereler)
                for (int i = 1; i < dere.Length; i++)
                {
                    float boy = Vector2.Distance(dere[i - 1], dere[i]);
                    for (float u = 0f; u <= boy; u += 3f) dolu.Ekle(Vector2.Lerp(dere[i - 1], dere[i], u / boy), H.dereGen * 0.5f + 1f);
                }

            // 1) Simge yapılar ve sunaklar (alanları sonra boş kalır)
            foreach (var s in H.simgeler)
            {
                switch (s.tur)
                {
                    case HaritaVerisi.SimgeTuru.KulAgaci: KulAgaci(world, s); break;
                    case HaritaVerisi.SimgeTuru.DikiliTaslar: DikiliTaslar(world, s); break;
                    case HaritaVerisi.SimgeTuru.OduncuKoyu: OduncuKoyu(world, s); break;
                    default: YeniSimge(world, s); break;
                }
                dolu.Ekle(s.Merkez, s.r);
            }
            for (int i = 0; i < H.kopruler.Length; i++) Kopru(world, i);
            foreach (var s in H.sunaklar)
            {
                Sunak(world, s.Konum, s.tur);
                dolu.Ekle(s.Konum, 7f);   // sunak düzlüğü boş kalır
            }

            if (H.bolge != RegionId.KulluOrman)
            {
                if (H.bolge == RegionId.DonmusMezarlik) KurMezarlik(world, R); else KurLav(world, R);
                EngelleriKaydet();
                return;
            }

            // 2) Sınır: dağ halkası (Zemin) aşılmaz; eteğinde kayalık, yamaçlarda sık orman (yalnız görüntü)
            int cliffs = Mathf.CeilToInt(2f * Mathf.PI * (R + 4f) / 16f);
            for (int i = 0; i < cliffs; i++)
            {
                float a = i * Mathf.PI * 2f / cliffs + RR(-0.03f, 0.03f);
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (R + RR(3f, 9f));
                Koy(world, "Kayalik", p, RR(1.2f, 2.0f), 0f, force: true, yaw: -a * Mathf.Rad2Deg + 90f + RR(-25f, 25f));
            }
            for (int i = 0; i < 1000; i++)
            {
                float a = R01() * Mathf.PI * 2f, d = RR(R + 5f, R + 48f);
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                float k = R01();
                if (k < 0.55f) Koy(world, Sec(Camlar), p, RR(1.1f, 1.8f), 0f, force: true);
                else if (k < 0.8f) Koy(world, Sec(Meseler), p, RR(1.1f, 1.6f), 0f, force: true);
                else Koy(world, Sec(OluAgaclar), p, RR(0.7f, 1.0f), 0f, force: true);
            }

            // 3) Arenanın kenarında sık orman ve kaya bandı (iç tarafa doğru seyrelir)
            for (int i = 0; i < 1500; i++)
            {
                float a = R01() * Mathf.PI * 2f, d = Mathf.Lerp(R - 3f, R - 42f, Mathf.Pow(R01(), 1.6f));
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                float k = R01();
                if (k < 0.8f) Agac(world, p, Tur(k / 0.8f), 3.2f);
                else Kaya(world, p, RR(1.2f, 2.6f));
            }

            float inner = R - 40f;

            // 4) Büyük kaya kütleleri (çap 6–12 m): oyuncu ve düşman etrafından dolanır
            for (int i = 0; i < 16; i++)
            {
                var p = Rastgele(inner, 12f);
                var go = Koy(world, Sec(Kayalar), p, 1f, 10f, collider: true);
                if (go == null) continue;
                var rb = go.GetComponentInChildren<Renderer>().bounds;
                go.transform.localScale = Vector3.one * (RR(6f, 12f) / Mathf.Max(rb.size.x, rb.size.z, 0.01f));
                go.name = "KayaKutlesi";
            }

            // 5) İç bölgede korular: 3–6 ağaç, aralarında ve öbür korularla en az 8 m geçit
            int koru = 0;
            for (int deneme = 0; deneme < 1600 && koru < 175; deneme++)
            {
                var c = Daire(inner);
                if (!dolu.Bos(c, 6f + 8f) || !DekorKonur(c, 4f)) continue;
                float tur = R01();
                int n = rng.Next(4, 9);
                for (int i = 0; i < n; i++)
                {
                    var p = c + Daire(6f);
                    if (Agac(world, p, R01() < 0.75f ? tur : R01(), 1.6f) && R01() < 0.5f)
                        Kucuk(world, R01() < 0.5f ? "Q_Mushroom_Common" : "Q_Mushroom_Laetiporus", p + Daire(1.4f), RR(0.9f, 1.6f));
                }
                for (int i = 0; i < 3; i++) Kucuk(world, R01() < 0.6f ? "Q_Fern_1" : "Q_Bush_Common", c + Daire(6.5f), R01() < 0.6f ? RR(0.22f, 0.32f) : RR(0.7f, 1.1f));
                if (R01() < 0.35f) Kutuk(world, c + Daire(6f));
                dolu.Ekle(c, 7f);
                koru++;
            }

            // 6) Dağınık yalnız ağaçlar, kayalar, kütükler, eğreltiler, mantarlar
            for (int i = 0; i < 240; i++) Agac(world, Rastgele(inner, 3f), R01(), 3f);
            for (int i = 0; i < 110; i++) Kaya(world, Rastgele(inner, 2.5f), RR(0.5f, 1.4f));
            for (int i = 0; i < 40; i++) Kutuk(world, Rastgele(inner, 2.5f));
            for (int i = 0; i < 260; i++) Kucuk(world, "Q_Fern_1", Rastgele(inner, 1f), RR(0.18f, 0.3f));
            for (int i = 0; i < 140; i++) Kucuk(world, R01() < 0.5f ? "Q_Bush_Common" : R01() < 0.5f ? "Q_Plant_1" : "Q_Plant_7", Rastgele(inner, 0.8f), RR(0.7f, 1.2f));
            for (int i = 0; i < 90; i++) Kucuk(world, R01() < 0.6f ? "Q_Mushroom_Common" : "Q_Mushroom_Laetiporus", Rastgele(inner, 0.4f), RR(0.9f, 1.8f));

            // 7) Kor çatlakları: yanık toprakta parlayan yarıklar (bir kısmı ışıklı)
            int isikli = 0;
            for (int i = 0; i < 40; i++)
            {
                var p = Rastgele(inner, 3f);
                if (KorCatlak(world, p, RR(0.8f, 1.4f), isikli < 12)) isikli++;
            }

            // 8) Kuru dere yatağı: çakıllar ve dağınık taşlar
            var dere0 = H.dereler[0];
            for (int i = 1; i < dere0.Length; i++)
            {
                var a = dere0[i - 1]; var b = dere0[i];
                var n = Vector2.Perpendicular((b - a).normalized);
                float boy = Vector2.Distance(a, b);
                for (float u = 0f; u < boy; u += 2.2f)
                {
                    var p = Vector2.Lerp(a, b, u / boy) + n * RR(-H.dereGen * 0.32f, H.dereGen * 0.32f);
                    if (p.magnitude > R - 6f || KopruYakininda(p)) continue;
                    Koy(world, Sec(Cakillar), p, RR(1.5f, 4f), 0f, force: true, zeminKontrol: false);
                    if (R01() < 0.12f) Koy(world, Sec(Kayalar), p + n * RR(-3f, 3f), RR(0.35f, 0.7f), 0f, collider: true, force: true, zeminKontrol: false);
                }
            }

            EngelleriKaydet();
        }

        /// <summary>Çarpıştırıcılı her nesne düşmanlar için engel.</summary>
        static void EngelleriKaydet()
        {
            foreach (var go in Placed)
                if (go != null && go.GetComponentInChildren<Collider>() != null && go.GetComponentInChildren<EngelKaydi>() == null)
                    go.AddComponent<EngelKaydi>();
        }

        // ---------- model grupları ----------

        static readonly string[] Camlar = { "Q_Pine_1", "Q_Pine_2", "Q_Pine_3", "Q_Pine_4", "Q_Pine_5" };
        static readonly string[] Meseler = { "Q_CommonTree_1", "Q_CommonTree_2", "Q_CommonTree_3", "Q_CommonTree_4", "Q_CommonTree_5" };
        static readonly string[] OluAgaclar = { "Q_DeadTree_1", "Q_DeadTree_2", "Q_DeadTree_3", "Q_DeadTree_4", "Q_DeadTree_5" };
        static readonly string[] Kayalar = { "Q_Rock_Medium_1", "Q_Rock_Medium_2", "Q_Rock_Medium_3" };
        static readonly string[] Cakillar = { "Q_Pebble_Round_1", "Q_Pebble_Round_2", "Q_Pebble_Round_3" };

        static string Sec(string[] a) => a[rng.Next(a.Length)];

        /// <summary>0..1 → ağaç türü: yeşil çam, meşe, yanık ölü ağaç.</summary>
        static float Tur(float k) => k;

        // ---------- simge yapılar ----------

        /// <summary>Ortadaki dev yanık ağaç: gövdesinde kor damarları, dibinde parlayan çatlaklar.</summary>
        static void KulAgaci(Transform world, HaritaVerisi.Simge s)
        {
            var go = Koy(world, "KO_KulAgaci", s.Merkez, 1f, 0f, force: true, zeminKontrol: false, yaw: 20f);
            Govde(go, 2.9f, 14f);
            go.name = "KulAgaci";
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f + 0.4f;
                Isik(go.transform, new Vector3(Mathf.Cos(a) * 4.5f, 1.2f, Mathf.Sin(a) * 4.5f), new Color(1f, 0.45f, 0.12f), 12f, 3f, true);
            }
            Isik(go.transform, new Vector3(0f, 9f, 0f), new Color(1f, 0.4f, 0.1f), 16f, 2.2f, false);
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2f / 7f + RR(-0.2f, 0.2f);
                var p = s.Merkez + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * RR(6.5f, 11f);
                Koy(world, "KO_KorCatlak_" + (1 + i % 3), p, RR(1f, 1.4f), 0f, force: true, zeminKontrol: false, yaw: -a * Mathf.Rad2Deg);
            }
        }

        /// <summary>Dikili taş çemberi: 9 taş ortaya bakar, biri yıkılmış.</summary>
        static void DikiliTaslar(Transform world, HaritaVerisi.Simge s)
        {
            float r = s.r * 0.62f;
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI * 2f / 9f + 0.15f;
                var p = s.Merkez + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                string m = i == 5 ? "KO_DikiliTas_4" : "KO_DikiliTas_" + (1 + i % 3);
                var go = Koy(world, m, p, RR(1.4f, 1.7f), 0f, collider: true, force: true, zeminKontrol: false, yaw: YuzunuCevir(p, s.Merkez) + RR(-8f, 8f));
                go.name = "DikiliTas";
            }
            for (int i = 0; i < 2; i++)
            {
                float a = (i == 0 ? 0.15f : 0.15f + Mathf.PI) + Mathf.PI / 9f;
                Mesale(world, s.Merkez + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r + 4f));
            }
            for (int i = 0; i < 6; i++) Kucuk(world, "Q_Fern_1", s.Merkez + Daire(s.r + 4f), RR(0.18f, 0.26f), zorla: true);
        }

        /// <summary>Terk edilmiş oduncu köyü: kütük kulübeler (ikisi yıkık), odun yığınları, kesik kütükler, meşaleler.</summary>
        static void OduncuKoyu(Transform world, HaritaVerisi.Simge s)
        {
            var c = s.Merkez;
            float[] aci = { 200f, 320f, 80f };
            for (int i = 0; i < 3; i++)
            {
                float a = aci[i] * Mathf.Deg2Rad;
                var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 15f;
                var go = Koy(world, "KO_Kulube_" + (i + 1), p, 1f, 0f, collider: true, force: true, zeminKontrol: false, yaw: YuzunuCevir(p, c) + RR(-10f, 10f));
                go.name = "Kulube";
                Mesale(world, p + (c - p).normalized * 5f + Vector2.Perpendicular((c - p).normalized) * 3f);
            }
            for (int i = 0; i < 3; i++)
            {
                float a = (140f + i * 120f) * Mathf.Deg2Rad;
                var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * RR(8f, 11f);
                Koy(world, "KO_OdunYigini", p, RR(0.9f, 1.1f), 0f, collider: true, force: true, zeminKontrol: false, yaw: YuzunuCevir(p, c));
            }
            for (int i = 0; i < 6; i++) Koy(world, "KO_Kutuk_Kesik_" + (1 + i % 2), c + Daire(s.r - 4f), RR(0.9f, 1.2f), 0f, collider: true, force: true, zeminKontrol: false);
            for (int i = 0; i < 2; i++) Koy(world, "KO_Kutuk_Devrik_2", c + Daire(s.r - 6f), RR(0.9f, 1.1f), 0f, collider: true, force: true, zeminKontrol: false);
        }

        static void Kopru(Transform world, int i)
        {
            Zemin.Harita.Kopru(i, out var o, out var yon);
            var n = Vector2.Perpendicular(yon);   // köprü dereyi dik keser: modelin X ekseni n boyunca
            bool tas = Zemin.Harita.lav;
            var go = Koy(world, tas ? "LS_TasKopru" : "KO_Kopru", o, 1f, 0f, force: true, zeminKontrol: false, yaw: Mathf.Atan2(-n.y, n.x) * Mathf.Rad2Deg);
            go.transform.position = new Vector3(o.x, Zemin.Taban(o.x, o.y) - (tas ? 0.15f : 0.1f), o.y);
            go.name = "Kopru";
        }

        static bool KopruYakininda(Vector2 p)
        {
            for (int i = 0; i < Zemin.Harita.kopruler.Length; i++)
            {
                Zemin.Harita.Kopru(i, out var o, out _);
                if ((p - o).sqrMagnitude < 12f * 12f) return true;
            }
            return false;
        }

        /// <summary>Modelin ileri yüzü (+Z) hedefe baksın diye Y açısı (derece).</summary>
        static float YuzunuCevir(Vector2 p, Vector2 hedef) { var d = hedef - p; return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; }

        static void Isik(Transform parent, Vector3 local, Color c, float range, float intensity, bool titrek)
        {
            var l = new GameObject("Isik").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = local;
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            if (titrek) l.gameObject.AddComponent<Flicker>();
        }

        static bool KorCatlak(Transform world, Vector2 p, float s, bool isik)
        {
            var go = Koy(world, "KO_KorCatlak_" + rng.Next(1, 4), p, s, 2.5f);
            if (go == null) return false;
            if (isik) Isik(go.transform, new Vector3(0f, 0.8f, 0f), new Color(1f, 0.42f, 0.1f), 7f, 2.2f, true);
            return isik;
        }

        /// <summary>Zemindeki seyrek otlar (doğa paketi otları, solgun renkli).</summary>
        public static InstancedScatter.Kind[] OtTurleri() => new[]
        {
            new InstancedScatter.Kind { mesh = MeshOf("Q_Grass_Common_Short"), materials = MaterialsOf("Q_Grass_Common_Short"), count = 30000, minScale = 0.55f, maxScale = 1.0f },
            new InstancedScatter.Kind { mesh = MeshOf("Q_Grass_Wispy_Short"), materials = MaterialsOf("Q_Grass_Wispy_Short"), count = 9000, minScale = 0.5f, maxScale = 0.9f },
        };

        // ---------- yerleştirme ----------

        /// <summary>Dolu alanlar: 16 m'lik ızgarada daireler (binlerce nesnede hızlı boşluk sorgusu).</summary>
        sealed class Doluluk
        {
            const float Hucre = 16f;
            readonly Dictionary<long, List<(Vector2 p, float r)>> h = new Dictionary<long, List<(Vector2, float)>>();
            static long Anahtar(int x, int z) => ((long)x << 32) ^ (uint)z;
            public void Temizle() => h.Clear();
            public void Ekle(Vector2 p, float r)
            {
                int x0 = Mathf.FloorToInt((p.x - r) / Hucre), x1 = Mathf.FloorToInt((p.x + r) / Hucre);
                int z0 = Mathf.FloorToInt((p.y - r) / Hucre), z1 = Mathf.FloorToInt((p.y + r) / Hucre);
                for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                {
                    long k = Anahtar(x, z);
                    if (!h.TryGetValue(k, out var l)) h[k] = l = new List<(Vector2, float)>();
                    l.Add((p, r));
                }
            }
            public bool Bos(Vector2 p, float r)
            {
                int x0 = Mathf.FloorToInt((p.x - r) / Hucre), x1 = Mathf.FloorToInt((p.x + r) / Hucre);
                int z0 = Mathf.FloorToInt((p.y - r) / Hucre), z1 = Mathf.FloorToInt((p.y + r) / Hucre);
                for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                {
                    if (!h.TryGetValue(Anahtar(x, z), out var l)) continue;
                    foreach (var o in l)
                        if ((o.p - p).sqrMagnitude < (o.r + r) * (o.r + r)) return false;
                }
                return true;
            }
        }

        static readonly Doluluk dolu = new Doluluk();
        static System.Random rng;

        static float R01() => (float)rng.NextDouble();
        static float RR(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        static Vector2 Daire(float r)
        {
            float a = RR(0f, Mathf.PI * 2f), d = Mathf.Sqrt((float)rng.NextDouble()) * r;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
        }

        /// <summary>Daire içinde, diğer nesnelerden uzak rastgele nokta.</summary>
        static Vector2 Rastgele(float radius, float clearance)
        {
            for (int tries = 0; tries < 60; tries++)
            {
                var p = Daire(radius);
                if (dolu.Bos(p, clearance)) return p;
            }
            return Daire(radius);
        }

        /// <summary>
        /// Dekor konabilir mi: arena içinde uçurum yüzü, uçurum kenarı ve rampalar (eğim &gt; 16°) dışarıda kalır.
        /// Nesnenin kapladığı alan kadar geniş bir eğim ortalaması da bakılır.
        /// </summary>
        public static bool DekorKonur(Vector2 p, float clearance)
        {
            if (p.magnitude > RunConfig.ArenaRadius - 2f) return true;   // sınır kayalığı ve dağ ormanı
            if (Zemin.Egim(p.x, p.y) > 16f) return false;
            // Çevresi de aynı düzlükte olmalı: kenardan taşan kaya, uçurum dibine yaslanan ağaç olmaz
            float h0 = Zemin.Yukseklik(p.x, p.y), r = Mathf.Max(2.5f, clearance * 1.2f), tol = Mathf.Max(1.2f, r * 0.3f);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI * 0.25f;
                if (Mathf.Abs(Zemin.Yukseklik(p.x + Mathf.Cos(a) * r, p.y + Mathf.Sin(a) * r) - h0) > tol) return false;
            }
            return true;
        }

        /// <summary>Ağaç: tür 0..0,45 yeşil çam, ..0,72 meşe, kalan yanık ölü ağaç. Gövdesine kapsül çarpıştırıcı.</summary>
        static bool Agac(Transform world, Vector2 p, float tur, float clearance)
        {
            if (p.magnitude > RunConfig.ArenaRadius - 2f || !dolu.Bos(p, 1.4f)) return false;
            string kind; float s, govde;
            if (tur < 0.45f) { kind = Sec(Camlar); s = RR(0.9f, 1.4f); govde = 0.42f; }
            else if (tur < 0.72f) { kind = Sec(Meseler); s = RR(0.9f, 1.3f); govde = 0.45f; }
            else { kind = Sec(OluAgaclar); s = RR(0.5f, 0.8f); govde = 0.7f; }
            var go = Koy(world, kind, p, s, clearance, force: true);
            if (go == null) return false;
            Govde(go, govde, 6f);
            return true;
        }

        static void Kaya(Transform world, Vector2 p, float s)
        {
            if (p.magnitude > RunConfig.ArenaRadius - 2f) return;
            Koy(world, Sec(Kayalar), p, s, 1.6f * s, collider: true);
        }

        static void Kutuk(Transform world, Vector2 p)
        {
            if (p.magnitude > RunConfig.ArenaRadius - 3f) return;
            float k = R01();
            string m = k < 0.4f ? "KO_Kutuk_Devrik_1" : k < 0.6f ? "KO_Kutuk_Devrik_2" : "KO_Kutuk_Kesik_" + rng.Next(1, 3);
            Koy(world, m, p, RR(0.85f, 1.2f), 2.5f, collider: true);
        }

        static void Kucuk(Transform world, string kind, Vector2 p, float s, bool zorla = false)
        {
            if (p.magnitude > RunConfig.ArenaRadius - 2f || (!zorla && !dolu.Bos(p, 0.4f))) return;
            Koy(world, kind, p, s, 0.6f, force: true, zeminKontrol: !zorla);
        }

        static void Mesale(Transform world, Vector2 p)
        {
            if (p.magnitude > RunConfig.ArenaRadius - 2f) return;
            var go = Koy(world, "Mesale", p, 1.2f, 0.8f, force: true, yaw: 0f, zeminKontrol: false);
            if (go == null) return;
            Isik(go.transform, new Vector3(0f, 2.3f, 0f), new Color(1f, 0.55f, 0.25f), 9f, 3.5f, true);
        }

        static void Sunak(Transform world, Vector2 p, Altar.AltarType type)
        {
            var go = Koy(world, "Sunak", p, 1.1f, 6f, collider: false, force: true, zeminKontrol: false);
            go.name = "Sunak_" + type;
            var col = go.AddComponent<CapsuleCollider>();
            col.radius = 0.9f;
            col.height = 2f;
            col.center = new Vector3(0f, 1f, 0f);
            var crystal = (GameObject)PrefabUtility.InstantiatePrefab(Model("Sunak_Kristal"));
            crystal.transform.SetParent(go.transform, false);
            crystal.transform.localPosition = new Vector3(0f, 2.6f, 0f);
            var l = new GameObject("Isik").AddComponent<Light>();
            l.transform.SetParent(go.transform, false);
            l.transform.localPosition = new Vector3(0f, 3f, 0f);
            l.type = LightType.Point;
            l.color = SunakIsigi(type);
            l.range = 10f;
            l.intensity = 4f;
            l.shadows = LightShadows.None;
            var altar = go.AddComponent<Altar>();
            altar.type = type;
            altar.crystal = crystal.transform;
            altar.glow = l;
        }

        /// <summary>Dik kapsül çarpıştırıcı (modelin kök dönüşünden ve birim ölçeğinden bağımsız; dünya ölçeği = yerleştirme ölçeği).</summary>
        static CapsuleCollider Govde(GameObject go, float r, float h)
        {
            var t = new GameObject("Govde").transform;
            t.SetParent(go.transform, false);
            t.localScale = Vector3.one / Mathf.Max(Model(go.name).transform.localScale.x, 1e-4f);
            t.rotation = Quaternion.identity;
            var col = t.gameObject.AddComponent<CapsuleCollider>();
            col.radius = r;
            col.height = h;
            col.center = new Vector3(0f, h * 0.5f, 0f);
            return col;
        }

        /// <summary>Bütün alt modelleri saran kutu çarpıştırıcı (kök nesnenin yerel uzayında).</summary>
        static void KutuCarpistirici(GameObject go)
        {
            var inv = go.transform.worldToLocalMatrix;
            var b = new Bounds(); bool ilk = true;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                var m = inv * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var q = m.MultiplyPoint3x4(c);
                    if (ilk) { b = new Bounds(q, Vector3.zero); ilk = false; } else b.Encapsulate(q);
                }
            }
            var col = go.AddComponent<BoxCollider>();
            col.center = b.center;
            col.size = b.size;
        }

        public static Color SunakIsigi(Altar.AltarType type) => type switch
        {
            Altar.AltarType.Hazine => new Color(1f, 0.75f, 0.3f),
            Altar.AltarType.Miknatis => new Color(0.35f, 1f, 0.55f),
            Altar.AltarType.Silah => new Color(1f, 0.55f, 0.18f),
            Altar.AltarType.Sinav => new Color(1f, 0.3f, 0.25f),
            _ => new Color(0.75f, 0.4f, 1f),
        };

        static GameObject Koy(Transform world, string kind, Vector2 p, float s, float clearance, bool collider = false, float? yaw = null, float tilt = 0f, bool force = false, bool zeminKontrol = true)
        {
            if (!force && !dolu.Bos(p, clearance * 0.5f)) return null;
            if (zeminKontrol && !DekorKonur(p, clearance)) return null;
            if (clearance > 0f) dolu.Ekle(p, clearance);
            var prefab = Model(kind);
            if (prefab == null) throw new System.Exception("model yok: " + kind);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(world, false);
            // Araziye oturur: yer yüksekliği, hafif gömme; yüzey normaline en çok 6° yaslanır. Modelin kendi kök dönüşü korunur.
            var n = Vector3.Slerp(Vector3.up, Zemin.Normal(p.x, p.y), 0.5f);
            if (Vector3.Angle(Vector3.up, n) > 6f) n = Vector3.RotateTowards(Vector3.up, n, 6f * Mathf.Deg2Rad, 0f);
            var lean = Quaternion.FromToRotation(Vector3.up, n);
            go.transform.SetPositionAndRotation(new Vector3(p.x, Zemin.Yukseklik(p.x, p.y) - 0.04f * s, p.y),
                lean * Quaternion.Euler(tilt, yaw ?? RR(0f, 360f), 0f) * prefab.transform.localRotation);
            go.transform.localScale = prefab.transform.localScale * s;
            if (collider) KutuCarpistirici(go);
            foreach (var t in go.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            Placed.Add(go);
            return go;
        }
    }
}
