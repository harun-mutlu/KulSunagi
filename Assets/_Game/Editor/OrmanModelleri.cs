using System.Linq;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>
    /// Küllü Orman mobları (Harun 2026-12-06): iskelet ailesi Donmuş Mezarlık'ta kalır, ormanda doğan sıradanlar bu
    /// modelleri giyer (RunConfig.orman*Prefab). Davranış türünkiyle aynıdır. Modeller Blender'da hazırlanır
    /// (Blender/scriptler/agac_adam_hazirla.py vb.), insan iskeletliler Quaternius UAL kliplerini kullanır.
    /// </summary>
    public static partial class SahneKurucu
    {
        const string AgacAdamFbx = Monsters + "/AgacAdam.fbx";

        static RunConfig KosuAyarlari() => AssetDatabase.LoadAssetAtPath<RunConfig>(Data + "/KosuAyarlari.asset");

        static string AvatarDurumu(string fbx)
        {
            var av = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault();
            if (av == null) throw new System.Exception(fbx + ": avatar yok");
            if (!av.isHuman || !av.isValid) throw new System.Exception($"{fbx}: avatar insan={av.isHuman} geçerli={av.isValid}");
            return "avatar geçerli";
        }

        /// <summary>Ağaç Adam (Treeman, DJMaesen): ormanın sıradan sürüsü. UAL yürüyüşüyle ağır ağır gelir, Death01 ile düşer.</summary>
        public static string AgacAdamKur()
        {
            InsanAyarla(AgacAdamFbx, false, null);
            string av = AvatarDurumu(AgacAdamFbx);
            CanavarAyarla(AgacAdamFbx, new string[0], generic: false);
            AnimationClip U(string c) => Klip(Ual, c);
            var p = InsanPrefabi("AgacAdam", AgacAdamFbx, 3.0f, null, InsanAnimatoru("AgacAdam", U("Walk_Loop"), U("Death01")), EnemyKind.Minion);
            var cfg = KosuAyarlari();
            cfg.ormanMinionPrefab = p;
            EditorUtility.SetDirty(cfg);
            IsimaAnahtarlari(); // vuruş parlaması için bırakılan küçük ışımanın GI bayrağı
            AssetDatabase.SaveAssets();
            var mats = p.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null)
                .Select(m => $"{m.name}(renk {(m.GetTexture("_BaseMap") ? "+" : "-")}, normal {(m.GetTexture("_BumpMap") ? "+" : "-")})").Distinct();
            return $"Ağaç Adam hazır: {av}, malzemeler {string.Join(", ", mats)}";
        }

        /// <summary>Modelin ileri yönünü kemiklerden bulur, +z'ye çeviren açıyı verir.</summary>
        static float OrmanYonu(string ad, System.Func<Transform[], Vector3> ileri)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{Monsters}/{ad}.fbx");
            if (src == null) throw new System.Exception(ad + ".fbx bulunamadı");
            var tmp = Object.Instantiate(src);
            try
            {
                var f = ileri(tmp.GetComponentsInChildren<Transform>(true));
                f.y = 0f;
                return -Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            }
            finally { Object.DestroyImmediate(tmp); }
        }

        static Transform Kemik(Transform[] ts, string bas) =>
            ts.FirstOrDefault(t => t.name.StartsWith(bas)) ?? throw new System.Exception("kemik yok: " + bas);

        static string OrmanBitir(GameObject p, string ad, System.Action<RunConfig> bagla)
        {
            var cfg = KosuAyarlari();
            bagla(cfg);
            EditorUtility.SetDirty(cfg);
            IsimaAnahtarlari();
            AssetDatabase.SaveAssets();
            var clips = AssetDatabase.LoadAllAssetsAtPath($"{Monsters}/{ad}.fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview"))
                .Select(c => $"{c.name}({c.length:0.00}s{(c.isLooping ? ",döngü" : "")})");
            return $"{p.name} hazır: klipler {string.Join(", ", clips)}";
        }

        /// <summary>Orman Mantarı (Mushroom Creature, valentin.perez): ormanın okçusu. Ölüm klibi yok, yana devrilir.</summary>
        public static string OrmanMantariKur()
        {
            const string ad = "OrmanMantari";
            AssetDatabase.ImportAsset($"{Monsters}/{ad}.fbx", ImportAssetOptions.ForceUpdate);
            float yaw = OrmanYonu(ad, ts => Vector3.Cross(Kemik(ts, "R.arm").position - Kemik(ts, "L.arm").position, Vector3.up));
            var p = CanavarPrefabi(ad, 2.2f, EnemyKind.Archer, run: "Kos", attack: null, death: null, loops: new[] { "Kos", "Bekle" }, yaw: yaw);
            p = SahneKurucuElite.GercekBoyut(p, 2.2f);
            return OrmanBitir(p, ad, c => c.ormanArcherPrefab = p) + $", yön {yaw:0}°";
        }

        /// <summary>Kuzgun (Crow, Alexei Ostapenko): ormanın uçanı (uçan böcek yerine). Kanat çırparak gelir, dalarak vurur.</summary>
        public static string KuzgunKur()
        {
            const string ad = "Kuzgun";
            AssetDatabase.ImportAsset($"{Monsters}/{ad}.fbx", ImportAssetOptions.ForceUpdate);
            float yaw = OrmanYonu(ad, ts => Kemik(ts, "CROW_ Head").position - Kemik(ts, "CROW_ Pelvis").position);
            var p = CanavarPrefabi(ad, 2.0f, EnemyKind.Bug, run: "Kos", attack: "Saldiri", death: null, loops: new[] { "Kos" }, flying: true, yaw: yaw);
            p = SahneKurucuElite.GercekBoyut(p, 2.0f);
            return OrmanBitir(p, ad, c => c.ormanBugPrefab = p) + $", yön {yaw:0}°";
        }

        /// <summary>
        /// Skawg (ChristopheBorgers): ormanın hızlı koşanı (haydut yerine). Modelin koşusu yoktu; Blender'da Bekle pozundan
        /// kodla üretildi (orman_hazirla.py, kosu_uret). Saldırı modelin kendi Attack1'i; ölüm klibi yok.
        /// </summary>
        public static string SkawgKur()
        {
            const string ad = "Skawg";
            AssetDatabase.ImportAsset($"{Monsters}/{ad}.fbx", ImportAssetOptions.ForceUpdate);
            // glb'de gövde (Material.001) düz mor ve dokusuz geliyor; aynı dosyadaki doku gövdenin UV'sine oturuyor
            // (kafatası beyaz, gövde siyah, kuyruk turuncu): gövdeye o doku bağlanır.
            var tsv = $"{Monsters}/Dokular/{ad}/malzemeler.tsv";
            var satirlar = System.IO.File.ReadAllLines(tsv).Select(l => l.StartsWith("Material.001	")
                ? "Material.001	Material_renk.png	-	-	-	1.0000,1.0000,1.0000,1.0000	OPAQUE	0.5	0.0000,0.0000,0.0000	True" : l).ToArray();
            System.IO.File.WriteAllLines(tsv, satirlar);
            float yaw = OrmanYonu(ad, ts => Kemik(ts, "Head").position - Kemik(ts, "TailFront").position);
            var p = CanavarPrefabi(ad, 3.4f, EnemyKind.Rogue, run: "Kos", attack: "Saldiri", death: null, loops: new[] { "Kos", "Bekle" }, yaw: yaw);
            p = SahneKurucuElite.GercekBoyut(p, 3.4f);
            return OrmanBitir(p, ad, c => c.ormanRoguePrefab = p) + $", yön {yaw:0}°";
        }

        /// <summary>
        /// Kaplumbağa (Geode Snapper, tranb95): ormanın kalkanlısı. Sırtındaki kaya kabuk önden gelen vuruşu tutar;
        /// saldırısı şahlanıp gövdesiyle yere çarpmak (Belly Flop'tan kesildi). Ölüm klibi yok, yana devrilir.
        /// </summary>
        public static string KaplumbagaKur()
        {
            const string ad = "Kaplumbaga";
            AssetDatabase.ImportAsset($"{Monsters}/{ad}.fbx", ImportAssetOptions.ForceUpdate);
            float yaw = OrmanYonu(ad, ts => Kemik(ts, "Head").position - Kemik(ts, "Tail1").position);
            var p = CanavarPrefabi(ad, 3.6f, EnemyKind.ShieldBearer, run: "Kos", attack: "Saldiri", death: null, loops: new[] { "Kos", "Bekle" }, yaw: yaw);
            p = SahneKurucuElite.GercekBoyut(p, 3.6f);
            return OrmanBitir(p, ad, c => c.ormanShieldPrefab = p) + $", yön {yaw:0}°";
        }

        /// <summary>
        /// İskeletsiz gelen modeller (orman_iskelet.py): kemikler Blender'da konup ısı ağırlıklarıyla bağlandı, Kos ve
        /// Saldiri klipleri kemik salınımlarıyla üretildi. Ölüm klibi yok, yana devrilir.
        /// </summary>
        static string IskeletsizOrman(string ad, float boy, EnemyKind kind, System.Action<RunConfig, GameObject> bagla)
        {
            AssetDatabase.ImportAsset($"{Monsters}/{ad}.fbx", ImportAssetOptions.ForceUpdate);
            float yaw = OrmanYonu(ad, ts => Kemik(ts, "Head").position - Kemik(ts, "Hips").position);
            var p = CanavarPrefabi(ad, boy, kind, run: "Kos", attack: "Saldiri", death: null, loops: new[] { "Kos" }, yaw: yaw);
            p = SahneKurucuElite.GercekBoyut(p, boy);
            return OrmanBitir(p, ad, c => bagla(c, p)) + $", yön {yaw:0}°";
        }

        /// <summary>Ağaç Golemi (Tree Golem, patromes): ormanın hücum edeni (şövalye yerine). İki koluyla yere vurur.</summary>
        public static string AgacGolemiKur() => IskeletsizOrman("AgacGolemi", 3.8f, EnemyKind.Knight, (c, p) => c.ormanKnightPrefab = p);

        /// <summary>Orman Bekçisi (Forest Guardian, jessielea): ormanın büyücüsü. Kollarını kaldırıp ileri savurur.</summary>
        public static string OrmanBekcisiKur() => IskeletsizOrman("OrmanBekcisi", 3.2f, EnemyKind.Mage, (c, p) => c.ormanMagePrefab = p);

        /// <summary>
        /// Buz Elementali (Fire and Ice Elemental'ın buz kopyası, MatthiasDegroote): Donmuş Mezarlık ara bossu. Süzülür,
        /// buz halkaları atar, iki yumruğuyla önüne çarpar. Ara boss olarak ayrıca büyütülür (ModeRules.MiniBossScale).
        /// </summary>
        public static string BuzElementaliKur() => IskeletsizOrman("BuzElementali", 3.4f, EnemyKind.IceElemental, (c, p) => c.iceElementalPrefab = p);

        /// <summary>Ateş Elementali (aynı modelin ateş kopyası): Lav Sunağı'nın dördüncü eliti. Yere vurur, kor yanığı bırakır.</summary>
        public static string AtesElementaliKur() => IskeletsizOrman("AtesElementali", 3.4f, EnemyKind.FireElemental, (c, p) => c.fireElementalPrefab = p);
    }
}
