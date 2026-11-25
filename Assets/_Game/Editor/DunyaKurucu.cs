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

            // 1) Sınır: arenanın hemen dışında kesintisiz kayalık halkası (çarpışmalı)
            int cliffs = Mathf.CeilToInt(2f * Mathf.PI * (R + 3f) / 6.5f);
            for (int i = 0; i < cliffs; i++)
            {
                float a = i * Mathf.PI * 2f / cliffs + R01() * 0.02f;
                float d = R + 3.5f + R01() * 1.5f;
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                float yaw = -a * Mathf.Rad2Deg + 90f + RR(-8f, 8f);
                var go = Koy(world, "Kayalik", p, RR(1.05f, 1.45f), 0f, force: true, yaw: yaw);
                go.AddComponent<BoxCollider>();
                // İkinci sıra: yükseklik ve doku için
                if (i % 2 == 0)
                {
                    var p2 = new Vector2(Mathf.Cos(a + 0.03f), Mathf.Sin(a + 0.03f)) * (d + 4.5f);
                    Koy(world, "Kayalik", p2, RR(1.3f, 1.8f), 0f, force: true, yaw: yaw + 180f + RR(-20f, 20f));
                }
            }

            // 2) Dışarıdaki orman (sadece görüntü; oyuncu buraya giremez)
            for (int i = 0; i < 260; i++)
            {
                float a = R01() * Mathf.PI * 2f, d = RR(R + 11f, R + 30f);
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                string kind = R01() < 0.55 ? "Agac_Cam" : R01() < 0.6 ? "Agac_Olu2" : "Agac_Olu";
                Koy(world, kind, p, RR(1.3f, 2.2f), 0f, force: true);
            }

            float inner = R - 8f;

            // 2b) Sunaklar: 6 güç + 2 hazine, haritaya eşit dağılmış açılarda
            for (int i = 0; i < 8; i++)
            {
                var type = i % 4 == 3 ? Altar.AltarType.Hazine : Altar.AltarType.Guc;
                float baseA = i * Mathf.PI * 2f / 8f + RR(-0.2f, 0.2f);
                Vector2 p = Vector2.zero;
                for (int t = 0; t < 40; t++)
                {
                    float a = baseA + RR(-0.25f, 0.25f), d = RR(28f, Mathf.Min(62f, inner - 4f));
                    p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    if (Bos(p, 6f)) break;
                }
                Sunak(world, p, type);
            }

            // 3) Seyrek korular (çam + ölü ağaç), arada geçit bırakarak
            for (int g = 0; g < 11; g++)
            {
                var c = Rastgele(inner, 9f);
                int n = rng.Next(2, 5);
                for (int i = 0; i < n; i++)
                    Agac(world, c + Daire(4.5f), RR(1.0f, 1.5f), R01() < 0.6 ? "Agac_Cam" : "Agac_Olu2");
                for (int i = 0; i < 2; i++) Kucuk(world, "Cali", c + Daire(5.5f), RR(0.8f, 1.2f));
            }

            // 4) Kaya kümeleri ve kül kristalleri (parlayan, karanlıkta yön gösteren)
            for (int i = 0; i < 18; i++) Koy(world, "Kaya_Kume", Rastgele(inner, 2.5f), RR(0.9f, 1.8f), 2.2f, collider: true);
            for (int i = 0; i < 38; i++)
            {
                var p = Rastgele(inner, 1.2f);
                Koy(world, "Kul_Kristali", p, RR(0.8f, 1.6f), 1.2f, collider: false);
            }

            // 5) Mezarlıklar: mezar sıraları, sütunlar, kemikler, ölü ağaç, meşaleler
            for (int g = 0; g < 5; g++)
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
            for (int i = 0; i < 8; i++)
            {
                var p = Rastgele(inner, 3f);
                Koy(world, "Harabe_Duvar", p, RR(0.9f, 1.3f), 3f, collider: true);
                if (R01() < 0.6) Mesale(world, p + Daire(3f));
            }
            for (int i = 0; i < 8; i++) Agac(world, Rastgele(inner, 2f), RR(1f, 1.4f), "Agac_Olu");
            for (int i = 0; i < 30; i++) Kucuk(world, "Cali", Rastgele(inner, 1.2f), RR(0.7f, 1.2f));
            for (int i = 0; i < 24; i++) Kucuk(world, "Kemik_Yigini", Rastgele(inner, 0.6f), RR(0.9f, 1.4f));
            for (int i = 0; i < 5; i++) Koy(world, "Sutun_Kirik", Rastgele(inner, 1.5f), RR(0.9f, 1.3f), 1.2f, collider: true);
        }

        /// <summary>Zemindeki seyrek kuru otlar ve küçük mor çiçekler (yeşil çimen bıçakları kaldırıldı).</summary>
        public static InstancedScatter.Kind[] OtTurleri() => new[]
        {
            new InstancedScatter.Kind { mesh = MeshOf("Cimen"), materials = new[] { AssetDatabase.LoadAssetAtPath<Material>($"{Data}/Materials/CimenKuru.mat") }, count = 4500, minScale = 0.45f, maxScale = 0.9f },
            new InstancedScatter.Kind { mesh = MeshOf("Cicek_Mor"), materials = MaterialsOf("Cicek_Mor"), count = 500, minScale = 0.8f, maxScale = 1.3f },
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

        static void Agac(Transform world, Vector2 p, float s, string kind)
        {
            if (p.magnitude > RunConfig.ArenaRadius - 3f || !Bos(p, 1.2f)) return;
            var go = Koy(world, kind, p, s, 2.2f, force: true);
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
            var go = Koy(world, "Sunak", p, 1.1f, 6f, collider: false, force: true);
            go.name = type == Altar.AltarType.Hazine ? "Sunak_Hazine" : "Sunak_Guc";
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
            l.color = type == Altar.AltarType.Hazine ? new Color(1f, 0.75f, 0.3f) : new Color(0.75f, 0.4f, 1f);
            l.range = 10f;
            l.intensity = 4f;
            l.shadows = LightShadows.None;
            var altar = go.AddComponent<Altar>();
            altar.type = type;
            altar.crystal = crystal.transform;
            altar.glow = l;
        }

        static GameObject Koy(Transform world, string kind, Vector2 p, float s, float clearance, bool collider = false, float? yaw = null, float tilt = 0f, bool force = false)
        {
            if (!force && !Bos(p, clearance * 0.5f)) return null;
            if (clearance > 0f) occupied.Add((p, clearance));
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Model(kind));
            go.transform.SetParent(world, false);
            go.transform.SetPositionAndRotation(new Vector3(p.x, 0f, p.y), Quaternion.Euler(tilt, yaw ?? RR(0f, 360f), 0f));
            go.transform.localScale = Vector3.one * s;
            if (collider) go.AddComponent<BoxCollider>();
            foreach (var t in go.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            Placed.Add(go);
            return go;
        }

        static Vector2 XZ(this Vector3 v) => new Vector2(v.x, v.z);
    }
}
