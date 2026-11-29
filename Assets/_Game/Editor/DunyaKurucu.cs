using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>
    /// Blender modelleriyle küllü alacakaranlık ormanını kurar: dairesel arena, çevresinde kayalık duvar,
    /// dışında ağaçlar; içeride seyrek korular, kül kristalleri, mezarlıklar, yıkık duvarlar ve meşaleler.
    /// </summary>
    public static class DunyaKurucu
    {
        public const string Env = "Assets/_Game/Art/Environment";
        const string Data = "Assets/_Game/Data";

        public static readonly string[] MaterialNames =
        {
            "Govde", "GovdeKoyu", "Yaprak1", "Yaprak2", "Yaprak3", "Cimen", "CicekSari", "CicekMor",
            "Kaya", "TasAcik", "TasMezar", "Yosun", "Kemik", "AlevCekirdek", "Alev", "Kristal",
            "KayaKoyu", "KulKristal", "RuhCelik", "Demir", "Balcik", "GozBeyaz", "GozSiyah", "GozKirmizi", "Yarasa", "Altin",
        };

        static readonly List<(Vector2 p, float r)> occupied = new List<(Vector2, float)>();
        static System.Random rng;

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
            occupied.Clear();
            Placed.Clear();
            occupied.Add((Vector2.zero, 14f)); // başlangıç meydanı boş
            float R = RunConfig.ArenaRadius;
            // Harita 150 → 220 m: iç dekor alanla değil 1,6× çoğalır (fps)
            int N(int n) => Mathf.RoundToInt(n * Yogunluk);

            // 1) Sınır: dağ halkası (Zemin) aşılmaz; eteğinde seyrek kayalık kümeleri sınırı gösterir
            int cliffs = Mathf.CeilToInt(2f * Mathf.PI * (R + 4f) / 16f);
            for (int i = 0; i < cliffs; i++)
            {
                float a = i * Mathf.PI * 2f / cliffs + RR(-0.03f, 0.03f);
                float d = R + RR(3f, 9f);
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                Koy(world, "Kayalik", p, RR(1.2f, 2.0f), 0f, force: true, yaw: -a * Mathf.Rad2Deg + 90f + RR(-25f, 25f));
            }

            // 2) Dağ yamaçlarındaki orman (sadece görüntü; oyuncu buraya giremez)
            for (int i = 0; i < 900; i++)
            {
                float a = R01() * Mathf.PI * 2f, d = RR(R + 6f, R + 42f);
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                string kind = R01() < 0.6 ? "Agac_Cam" : R01() < 0.6 ? "Agac_Olu2" : "Agac_Olu";
                Koy(world, kind, p, RR(1.3f, 2.4f), 0f, force: true);
            }

            float inner = R - 8f;

            // 2b) Sunaklar: 9 güç + 3 hazine, iki kuşakta eşit dilimlere yayılmış (Zemin.SunakYerleri)
            var sunaklar = Zemin.SunakYerleri(seed);
            for (int i = 0; i < sunaklar.Length; i++)
            {
                Sunak(world, sunaklar[i], i % 4 == 3 ? Altar.AltarType.Hazine : Altar.AltarType.Guc);
                occupied.Add((sunaklar[i], 7f));   // sunak düzlüğü boş kalır
            }
            // 2b') Mıknatıs sunakları: düz zeminde, dolunca bütün kristalleri çeker
            foreach (var p in Zemin.MiknatisYerleri())
            {
                Sunak(world, p, Altar.AltarType.Miknatis);
                occupied.Add((p, 7f));
            }

            // 2c) Büyük kaya kütleleri (çap 6–14 m, merkezden ≥ 30 m): oyuncu ve düşman etrafından dolanır
            for (int i = 0; i < N(12); i++)
            {
                Vector2 p = Vector2.zero;
                for (int t = 0; t < 60; t++)
                {
                    p = Rastgele(inner - 8f, 9f);
                    if (p.magnitude >= 30f) break;
                }
                if (p.magnitude < 30f) continue;
                var go = Koy(world, "Kaya_Kume", p, 1f, 9f, collider: true, force: true);
                if (go == null) continue;
                var rb = go.GetComponentInChildren<Renderer>().bounds;
                float span = Mathf.Max(rb.size.x, rb.size.z, 0.01f);
                go.transform.localScale = Vector3.one * (RR(6f, 14f) / span);
                go.name = "KayaKutlesi";
            }

            // 3) Seyrek korular (çam + ölü ağaç), arada geçit bırakarak
            for (int g = 0; g < N(40); g++)
            {
                var c = Rastgele(inner, 9f);
                int n = rng.Next(2, 5);
                for (int i = 0; i < n; i++)
                    Agac(world, c + Daire(4.5f), RR(1.0f, 1.5f), R01() < 0.6 ? "Agac_Cam" : "Agac_Olu2");
                for (int i = 0; i < 2; i++) Kucuk(world, "Cali", c + Daire(5.5f), RR(0.8f, 1.2f));
            }

            // 4) Kaya kümeleri ve kül kristalleri (parlayan, karanlıkta yön gösteren)
            for (int i = 0; i < N(66); i++) Koy(world, "Kaya_Kume", Rastgele(inner, 2.5f), RR(0.9f, 1.8f), 2.2f, collider: true);
            for (int i = 0; i < N(140); i++)
            {
                var p = Rastgele(inner, 1.2f);
                Koy(world, "Kul_Kristali", p, RR(0.8f, 1.6f), 1.2f, collider: false);
            }

            // 5) Mezarlıklar: mezar sıraları, sütunlar, kemikler, ölü ağaç, meşaleler
            for (int g = 0; g < N(18); g++)
            {
                var c = Rastgele(inner - 6f, 10f);
                float rot = RR(0f, 360f);
                var q = Quaternion.Euler(0f, rot, 0f);
                for (int row = 0; row < 3; row++)
                    for (int col = 0; col < 4; col++)
                    {
                        if (R01() < 0.2) continue;
                        var off = q * new Vector3((col - 1.5f) * 2.2f + RR(-0.3f, 0.3f), 0f, row * 2.6f + RR(-0.3f, 0.3f));
                        Koy(world, "Mezar", c + new Vector2(off.x, off.z), RR(0.9f, 1.25f), 0.6f, collider: true, yaw: rot + RR(-12f, 12f), tilt: RR(-7f, 7f), force: true);
                    }
                for (int i = 0; i < 2; i++)
                {
                    var off = q * new Vector3(i == 0 ? -5.5f : 5.5f, 0f, 2.6f);
                    Mesale(world, c + new Vector2(off.x, off.z));
                }
                Koy(world, "Harabe_Duvar", c + (Vector2)(q * new Vector3(0f, 0f, -3.2f)).XZ(), RR(1f, 1.3f), 1f, collider: true, yaw: rot, force: true);
                for (int i = 0; i < 2; i++) Koy(world, "Sutun_Kirik", c + Daire(8f), RR(0.9f, 1.3f), 1.2f, collider: true);
                for (int i = 0; i < 4; i++) Kucuk(world, "Kemik_Yigini", c + Daire(7f), RR(0.9f, 1.4f));
                Agac(world, c + Daire(7f), RR(1.1f, 1.5f), "Agac_Olu2");
            }

            // 6) Dağınık yıkıntılar ve ayrıntılar
            for (int i = 0; i < N(30); i++)
            {
                var p = Rastgele(inner, 3f);
                Koy(world, "Harabe_Duvar", p, RR(0.9f, 1.3f), 3f, collider: true);
                if (R01() < 0.35) Mesale(world, p + Daire(3f));
            }
            for (int i = 0; i < N(30); i++) Agac(world, Rastgele(inner, 2f), RR(1f, 1.4f), "Agac_Olu");
            for (int i = 0; i < N(110); i++) Kucuk(world, "Cali", Rastgele(inner, 1.2f), RR(0.7f, 1.2f));
            for (int i = 0; i < N(90); i++) Kucuk(world, "Kemik_Yigini", Rastgele(inner, 0.6f), RR(0.9f, 1.4f));
            for (int i = 0; i < N(18); i++) Koy(world, "Sutun_Kirik", Rastgele(inner, 1.5f), RR(0.9f, 1.3f), 1.2f, collider: true);

            // Çarpıştırıcılı her nesne düşmanlar için engel
            foreach (var go in Placed)
                if (go != null && go.GetComponentInChildren<Collider>() != null && go.GetComponent<EngelKaydi>() == null)
                    go.AddComponent<EngelKaydi>();
        }

        /// <summary>Zemindeki seyrek kuru otlar ve küçük mor çiçekler (yeşil çimen bıçakları kaldırıldı).</summary>
        public static InstancedScatter.Kind[] OtTurleri() => new[]
        {
            new InstancedScatter.Kind { mesh = MeshOf("Cimen"), materials = new[] { AssetDatabase.LoadAssetAtPath<Material>($"{Data}/Materials/CimenKuru.mat") }, count = 26500, minScale = 0.45f, maxScale = 0.9f },
            new InstancedScatter.Kind { mesh = MeshOf("Cicek_Mor"), materials = MaterialsOf("Cicek_Mor"), count = 2960, minScale = 0.8f, maxScale = 1.3f },
        };

        // ---------- yerleştirme ----------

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
                if (Bos(p, clearance)) return p;
            }
            return Daire(radius);
        }

        static bool Bos(Vector2 p, float r) => occupied.All(o => (o.p - p).sqrMagnitude >= (o.r + r) * (o.r + r));

        /// <summary>İç dekor çarpanı (harita büyüdü).</summary>
        public const float Yogunluk = 1.6f;

        /// <summary>
        /// Dekor konabilir mi: arena içinde uçurum yüzü, uçurum kenarı ve tepe yolları (eğim &gt; 16°) dışarıda kalır.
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

        static void Agac(Transform world, Vector2 p, float s, string kind)
        {
            if (p.magnitude > RunConfig.ArenaRadius - 3f || !Bos(p, 1.2f)) return;
            var go = Koy(world, kind, p, s, 2.2f, force: true);
            if (go == null) return;
            var col = go.AddComponent<CapsuleCollider>();
            col.radius = 0.32f;
            col.height = 4f;
            col.center = new Vector3(0f, 2f, 0f);
        }

        static void Kucuk(Transform world, string kind, Vector2 p, float s)
        {
            if (p.magnitude > RunConfig.ArenaRadius - 2f || !Bos(p, 0.4f)) return;
            Koy(world, kind, p, s, 0.6f, force: true);
        }

        static void Mesale(Transform world, Vector2 p)
        {
            if (p.magnitude > RunConfig.ArenaRadius - 2f) return;
            var go = Koy(world, "Mesale", p, 1.2f, 0.8f, force: true, yaw: 0f);
            if (go == null) return;
            var l = new GameObject("Isik").AddComponent<Light>();
            l.transform.SetParent(go.transform, false);
            l.transform.localPosition = new Vector3(0f, 2.3f, 0f);
            l.type = LightType.Point;
            l.color = new Color(1f, 0.55f, 0.25f);
            l.range = 9f;
            l.intensity = 3.5f;
            l.shadows = LightShadows.None;
            go.AddComponent<Flicker>();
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
            l.color = type == Altar.AltarType.Hazine ? new Color(1f, 0.75f, 0.3f) : type == Altar.AltarType.Miknatis ? new Color(0.35f, 1f, 0.55f) : new Color(0.75f, 0.4f, 1f);
            l.range = 10f;
            l.intensity = 4f;
            l.shadows = LightShadows.None;
            var altar = go.AddComponent<Altar>();
            altar.type = type;
            altar.crystal = crystal.transform;
            altar.glow = l;
        }

        static GameObject Koy(Transform world, string kind, Vector2 p, float s, float clearance, bool collider = false, float? yaw = null, float tilt = 0f, bool force = false, bool zeminKontrol = true)
        {
            if (!force && !Bos(p, clearance * 0.5f)) return null;
            if (zeminKontrol && !DekorKonur(p, clearance)) return null;
            if (clearance > 0f) occupied.Add((p, clearance));
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Model(kind));
            go.transform.SetParent(world, false);
            // Araziye oturur: yer yüksekliği, hafif gömme; yüzey normaline en çok 6° yaslanır
            var n = Vector3.Slerp(Vector3.up, Zemin.Normal(p.x, p.y), 0.5f);
            if (Vector3.Angle(Vector3.up, n) > 6f) n = Vector3.RotateTowards(Vector3.up, n, 6f * Mathf.Deg2Rad, 0f);
            var lean = Quaternion.FromToRotation(Vector3.up, n);
            go.transform.SetPositionAndRotation(new Vector3(p.x, Zemin.Yukseklik(p.x, p.y) - 0.04f * s, p.y), lean * Quaternion.Euler(tilt, yaw ?? RR(0f, 360f), 0f));
            go.transform.localScale = Vector3.one * s;
            if (collider) go.AddComponent<BoxCollider>();
            foreach (var t in go.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            Placed.Add(go);
            return go;
        }

        static Vector2 XZ(this Vector3 v) => new Vector2(v.x, v.z);
    }
}
