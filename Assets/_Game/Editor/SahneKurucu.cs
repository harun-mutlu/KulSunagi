using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace KulSunagi.Editor
{
    /// <summary>Oyun sahnesini, malzemeleri, Animator'ları ve prefabları koddan kurar; Windows sürümünü derler.</summary>
    public static partial class SahneKurucu
    {
        const string Root = "Assets/_Game";
        const string Art = Root + "/Art/Characters";
        const string Data = Root + "/Data";
        const string ScenePath = Root + "/Scenes/Oyun.unity";
        const string BuildPath = "D:/OyunGelistirme/Derlemeler/KulSunagi/KulSunagi.exe";
        const string WeaponFbx = Root + "/Art/Weapons/dagger.fbx";
        const int Seed = 7;

        // Küllü alacakaranlık: mor-gri sis, turuncu alçak güneş
        static readonly Color FogColor = new Color(0.30f, 0.26f, 0.36f);

        [MenuItem("Kül Sunağı/Sahneyi Kur")]
        public static string Kur() => KurIc(izlenebilir: false);

        /// <summary>Sahneyi kurar, sonra dünyadaki nesneleri Scene görünümünde sırayla belirterek gösterir.</summary>
        [MenuItem("Kül Sunağı/Sahneyi Kur (izlenebilir)")]
        public static string KurIzlenebilir() => KurIc(izlenebilir: true);

        static string KurIc(bool izlenebilir)
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Play modu açıkken sahne kurulamaz; önce 'dur'.");
            foreach (var d in new[] { Data, Data + "/Materials", Data + "/Meshes", Data + "/Textures", Data + "/Animators", Data + "/Prefabs", Root + "/Scenes" })
                Directory.CreateDirectory(d);

            KahramanlariIceAl();
            EsyaModelleriniAyarla();
            ModeliAyarla(Art + "/Skeleton_Minion.fbx", "Running_C");
            ModeliAyarla(Art + "/Skeleton_Warrior.fbx", "Running_C", "Walking_D_Skeletons", "Idle");
            ModeliAyarla(Art + "/Skeleton_Rogue.fbx", "Running_A");
            ModeliAyarla(Art + "/Skeleton_Mage.fbx", "Running_B", "Walking_D_Skeletons");

            // Karakter malzemeleri
            var mage = Malzeme("Buyucu", Color.white, AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/mage_texture.png"));
            var skelTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/skeleton_texture.png");
            var skel = Malzeme("Iskelet", Color.white, skelTex, emission: Color.black);
            var rogue = Malzeme("IskeletHaydut", new Color(0.92f, 0.88f, 0.8f), skelTex, emission: Color.black);
            var smage = Malzeme("IskeletBuyucu", new Color(0.85f, 0.85f, 1f), skelTex, emission: new Color(0.12f, 0.05f, 0.25f));
            var elite = Malzeme("IskeletElit", new Color(0.85f, 0.75f, 1f), skelTex, emission: new Color(0.45f, 0.15f, 0.8f));
            var bossMat = Malzeme("KemikLordu", new Color(0.7f, 0.6f, 0.65f), skelTex, emission: new Color(0.8f, 0.12f, 0.3f));
            var ground = ZeminMalzemesi();

            // Blender modellerinin malzemeleri (adlar Blender'daki adlarla aynı)
            Malzeme("Govde", new Color(0.40f, 0.29f, 0.20f));
            Malzeme("GovdeKoyu", new Color(0.24f, 0.19f, 0.17f));
            Malzeme("Yaprak1", new Color(0.17f, 0.34f, 0.26f));
            Malzeme("Yaprak2", new Color(0.30f, 0.42f, 0.22f));
            Malzeme("Yaprak3", new Color(0.30f, 0.36f, 0.20f));
            Malzeme("Cimen", new Color(0.42f, 0.66f, 0.30f));
            Malzeme("CimenKuru", new Color(0.42f, 0.38f, 0.24f));
            Malzeme("CicekSari", new Color(1f, 0.82f, 0.25f), emission: new Color(0.25f, 0.18f, 0f));
            Malzeme("CicekMor", new Color(0.70f, 0.45f, 1f), emission: new Color(0.35f, 0.12f, 0.6f));
            Malzeme("Kaya", new Color(0.46f, 0.45f, 0.50f), smooth: 0.1f);
            Malzeme("KayaKoyu", new Color(0.28f, 0.27f, 0.31f), smooth: 0.1f);
            Malzeme("TasAcik", new Color(0.62f, 0.60f, 0.56f), smooth: 0.1f);
            Malzeme("TasMezar", new Color(0.50f, 0.51f, 0.56f), smooth: 0.1f);
            Malzeme("Yosun", new Color(0.26f, 0.36f, 0.20f));
            Malzeme("Kemik", new Color(0.93f, 0.90f, 0.81f), smooth: 0.3f);
            Malzeme("AlevCekirdek", new Color(1f, 0.92f, 0.65f), emission: new Color(1f, 0.75f, 0.35f) * 4f);
            Malzeme("Alev", new Color(1f, 0.5f, 0.12f), emission: new Color(1f, 0.35f, 0.05f) * 3f);
            Malzeme("KulKristal", new Color(0.75f, 0.45f, 1f), emission: new Color(0.7f, 0.25f, 1f) * 2.2f, smooth: 0.8f);
            Malzeme("RuhCelik", new Color(0.7f, 0.95f, 1f), emission: new Color(0.35f, 0.75f, 1f) * 2.5f, smooth: 0.9f);
            Malzeme("Demir", new Color(0.22f, 0.22f, 0.25f), smooth: 0.5f);
            Malzeme("Altin", new Color(1f, 0.76f, 0.3f), emission: new Color(0.3f, 0.18f, 0.02f), smooth: 0.8f);
            Malzeme("Balcik", new Color(0.45f, 0.88f, 0.35f), emission: new Color(0.06f, 0.18f, 0.03f), smooth: 0.85f);
            Malzeme("GozBeyaz", new Color(0.98f, 0.98f, 0.95f), emission: Color.black, smooth: 0.6f);
            Malzeme("GozSiyah", new Color(0.05f, 0.05f, 0.07f), emission: Color.black, smooth: 0.8f);
            Malzeme("GozKirmizi", new Color(1f, 0.2f, 0.1f), emission: new Color(1f, 0.1f, 0.05f) * 2f);
            Malzeme("Yarasa", new Color(0.30f, 0.22f, 0.36f), emission: Color.black);
            var gem = Malzeme("Kristal", new Color(0.44f, 0.88f, 1f), emission: new Color(0.16f, 0.66f, 1f) * 1.8f, smooth: 0.8f);
            var gemBig = Malzeme("KristalBuyuk", new Color(0.55f, 1f, 0.61f), emission: new Color(0.18f, 0.83f, 0.35f) * 1.8f, smooth: 0.8f);
            var bolt = Malzeme("KivilcimOku", new Color(1f, 0.69f, 0.35f), emission: new Color(1f, 0.42f, 0.1f) * 3f);
            var orb = Malzeme("DusmanKuresi", new Color(0.8f, 0.5f, 1f), emission: new Color(0.7f, 0.25f, 1f) * 3f);
            var fx = ParcacikMalzemesi();
            var trail = IzMalzemesi();
            DunyaKurucu.ModelleriAyarla();

            // Animator'lar ve düşman prefabları
            var playerAc = OyuncuAnimatoru(Ual);
            var enemyAc = DusmanAnimatoru("Iskelet", Art + "/Skeleton_Minion.fbx", "Running_C");
            var rogueAc = DusmanAnimatoru("IskeletHaydut", Art + "/Skeleton_Rogue.fbx", "Running_A");
            var mageAc = SavasciAnimatoru("IskeletBuyucu", Art + "/Skeleton_Mage.fbx", "Running_B", "Spellcast_Shoot");
            var warriorAc = SavasciAnimatoru("IskeletSavasci", Art + "/Skeleton_Warrior.fbx", "Running_C", "1H_Melee_Attack_Chop");
            var enemyPrefab = DusmanPrefabi("Iskelet", Art + "/Skeleton_Minion.fbx", 0.9f, skel, enemyAc, EnemyKind.Minion);
            var roguePrefab = DusmanPrefabi("IskeletHaydut", Art + "/Skeleton_Rogue.fbx", 0.85f, rogue, rogueAc, EnemyKind.Rogue);
            var magePrefab = DusmanPrefabi("IskeletBuyucu", Art + "/Skeleton_Mage.fbx", 0.95f, smage, mageAc, EnemyKind.Mage);
            // İndirilen canavarlar (Blender'da hazırlandı): akrep, örümcek, uçan böcek, ruh ayısı (elit)
            var elitePrefab = CanavarPrefabi("RuhAyisi", 3.4f, EnemyKind.Elite, run: "walk", attack: null, death: null, loops: new[] { "walk", "idle" });
            var bossPrefab = DusmanPrefabi("KemikLordu", Art + "/Skeleton_Warrior.fbx", 2.0f, bossMat, warriorAc, EnemyKind.Boss);
            var spiderPrefab = CanavarPrefabi("Orumcek", 2.3f, EnemyKind.Spider, run: "run", attack: "attack", death: null, loops: new[] { "run", "waiting" });
            var spiderSmallPrefab = CanavarPrefabi("Orumcek", 1.2f, EnemyKind.SpiderSmall, run: "run", attack: "attack", death: null, loops: new[] { "run", "waiting" }, prefabName: "OrumcekYavru");
            var bugPrefab = CanavarPrefabi("UcanBocek", 1.7f, EnemyKind.Bug, run: "flight", attack: "attack", death: null, loops: new[] { "flight", "stoped" }, flying: true);
            var scorpionPrefab = CanavarPrefabi("Akrep", 2.6f, EnemyKind.Scorpion, run: "Walk", attack: "Area_Attack", death: "Death", loops: new[] { "Walk", "Idle" });

            var config = AssetDatabase.LoadAssetAtPath<RunConfig>(Data + "/KosuAyarlari.asset");
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<RunConfig>();
                AssetDatabase.CreateAsset(config, Data + "/KosuAyarlari.asset");
            }
            config.enemyPrefab = enemyPrefab;
            config.roguePrefab = roguePrefab;
            config.magePrefab = magePrefab;
            config.elitePrefab = elitePrefab;
            config.bossPrefab = bossPrefab;
            config.spiderPrefab = spiderPrefab;
            config.spiderSmallPrefab = spiderSmallPrefab;
            config.bugPrefab = bugPrefab;
            config.scorpionPrefab = scorpionPrefab;
            config.bladeMesh = DunyaKurucu.MeshOf("Ruh_Kilici");
            config.bladeMaterials = DunyaKurucu.MaterialsOf("Ruh_Kilici");
            config.projectileMesh = DunyaKurucu.MeshOf("KivilcimOku");
            config.projectileMaterials = DunyaKurucu.MaterialsOf("KivilcimOku");
            config.trailMaterial = trail;
            config.enemyOrbMaterial = orb;
            config.gemMesh = DunyaKurucu.MeshOf("Kristal");
            config.projectileMaterial = bolt;
            config.gemMaterial = gem;
            config.gemBigMaterial = gemBig;
            config.effectMaterial = fx;
            config.chestPrefab = SandikPrefabi();
            config.axeMesh = EsyaMesh("axe_1handed");
            config.axeMaterials = new[] { EsyaMalzemesi("barbarian") };
            config.daggerMesh = EsyaMesh("dagger");
            config.daggerMaterials = new[] { EsyaMalzemesi("rogue") };
            config.titleFont = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Art/Fonts/Cinzel.ttf");
            config.bodyFont = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Art/Fonts/Nunito.ttf");
            KartGorselleri.Kur(config);
            EditorUtility.SetDirty(config);
            foreach (var p in new[] { enemyPrefab, roguePrefab, magePrefab, elitePrefab, bossPrefab, spiderPrefab, spiderSmallPrefab, bugPrefab, scorpionPrefab })
                if (p.GetComponentInChildren<Animator>().runtimeAnimatorController == null)
                    throw new System.Exception("Prefabın Animator controller'ı boş: " + p.name);

            // Sahne
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            IsikVeOrtam();
            var cam = Kamera();
            Dunya(ground);
            var player = Oyuncu(mage, playerAc, cam.transform);
            Ata(cam.GetComponent<FollowCamera>(), "target", player.transform);

            var game = new GameObject("Oyun");
            var run = game.AddComponent<RunManager>();
            Ata(run, "config", config);
            Ata(run, "player", player.GetComponent<PlayerController>());
            game.AddComponent<EnemyManager>();
            game.AddComponent<EnemyProjectiles>();
            game.AddComponent<Effects>();
            game.AddComponent<DamageNumbers>();
            game.AddComponent<GemManager>();
            game.AddComponent<SparkBoltSkill>();
            game.AddComponent<OrbitBladesSkill>();
            game.AddComponent<ShockRingSkill>();
            game.AddComponent<LightningSkill>();
            game.AddComponent<AxeSkill>();
            game.AddComponent<DaggerSkill>();
            game.AddComponent<FlameTrailSkill>();
            game.AddComponent<FrostLanceSkill>();
            game.AddComponent<ChestManager>();
            game.AddComponent<BossDirector>();
            game.AddComponent<GameUI>();

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = "Kül Sunağı";
            PlayerSettings.companyName = "KulSunagi";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SplashScreen.show = false;
            AssetDatabase.SaveAssets();

            if (izlenebilir)
            {
                SahneGosterisi.Baslat(scene, ScenePath, DunyaKurucu.Placed);
                return $"Sahne kuruluyor (izlenebilir): {DunyaKurucu.Placed.Count} nesne sırayla belirecek, ~{SahneGosterisi.TahminiSure(DunyaKurucu.Placed.Count):0} sn";
            }
            EditorSceneManager.SaveScene(scene, ScenePath);
            return "Sahne kuruldu: " + ScenePath;
        }


        [MenuItem("Kül Sunağı/Windows Sürümünü Derle")]
        public static string Derle()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(BuildPath));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = BuildPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });
            var s = report.summary;
            var msg = $"Derleme {s.result}: {s.totalSize / (1024 * 1024)} MB, {s.totalTime.TotalSeconds:0} sn, {s.totalErrors} hata -> {BuildPath}";
            if (s.result != BuildResult.Succeeded) throw new System.Exception(msg);
            return msg;
        }

        // ---------- Varlıklar ----------

        static void ModeliAyarla(string path, params string[] loops)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            var clips = imp.defaultClipAnimations;
            foreach (var c in clips) c.loopTime = loops.Any(l => KlipAdiUyar(c.name, l));
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
        }

        internal static Material Malzeme(string name, Color color, Texture tex = null, Color? emission = null, float smooth = 0.15f)
        {
            var path = $"{Data}/Materials/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetColor("_BaseColor", color);
            m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0f);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else m.DisableKeyword("_EMISSION");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material ParcacikMalzemesi()
        {
            var path = Data + "/Materials/Parcacik.mat";
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Zemin: bütün haritayı tek seferde kaplayan renk haritası (tekrar etmez) + yakından görünen ince ayrıntı dokusu.</summary>
        static Material ZeminMalzemesi()
        {
            const int macro = 1024;
            var rng = new System.Random(Seed);
            var macroPx = new Color[macro * macro];
            for (int y = 0; y < macro; y++)
                for (int x = 0; x < macro; x++)
                {
                    // Küllü toprak: koyu sıcak toprak, üstünde açık gri kül lekeleri ve koyu yosun adacıkları
                    float u = x / (float)macro, v = y / (float)macro;
                    float n1 = Mathf.PerlinNoise(u * 7f + 11f, v * 7f + 3f);
                    float n2 = Mathf.PerlinNoise(u * 30f + 5f, v * 30f + 17f);
                    float n3 = Mathf.PerlinNoise(u * 90f + 2f, v * 90f + 9f);
                    float ashN = Mathf.PerlinNoise(u * 11f + 41f, v * 11f + 29f) * 0.7f + n2 * 0.3f;
                    float mossN = Mathf.PerlinNoise(u * 8f + 71f, v * 8f + 13f) * 0.75f + n2 * 0.25f;
                    var earth = Color.HSVToRGB(0.06f + (n1 - 0.5f) * 0.03f, 0.30f, 0.34f + (n1 - 0.5f) * 0.08f + (n3 - 0.5f) * 0.04f);
                    var ash = Color.HSVToRGB(0.72f, 0.06f, 0.54f + (n2 - 0.5f) * 0.1f + (n3 - 0.5f) * 0.05f);
                    var moss = Color.HSVToRGB(0.24f, 0.42f, 0.25f + (n3 - 0.5f) * 0.05f);
                    var c = Color.Lerp(earth, ash, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.58f, 0.70f, ashN)));
                    c = Color.Lerp(c, moss, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.64f, 0.74f, mossN)) * 0.85f);
                    // Arena kenarına doğru hafif kararma
                    float wx = (u - 0.5f) * RunConfig.MapHalf * 2f, wz = (v - 0.5f) * RunConfig.MapHalf * 2f;
                    float edge = Mathf.InverseLerp(RunConfig.ArenaRadius - 15f, RunConfig.ArenaRadius + 2f, Mathf.Sqrt(wx * wx + wz * wz));
                    macroPx[y * macro + x] = Color.Lerp(c, c * 0.6f, edge);
                }
            var macroTex = DokuKaydet("zemin_renk", macro, macroPx, TextureWrapMode.Clamp);

            const int detail = 256;
            var detailPx = new Color[detail * detail];
            for (int i = 0; i < detailPx.Length; i++)
            {
                float g = 0.5f + ((float)rng.NextDouble() - 0.5f) * 0.14f;
                detailPx[i] = new Color(g, g, g);
            }
            // Çakıl taneleri: kenarlardan sarılan (tekrarda dikiş yapmayan) küçük açık/koyu lekeler
            for (int k = 0; k < 500; k++)
            {
                int cx = rng.Next(detail), cy = rng.Next(detail), r = rng.Next(1, 4);
                float tone = rng.NextDouble() < 0.6 ? 0.62f : 0.4f;
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (dx * dx + dy * dy > r * r) continue;
                        int px = (cx + dx + detail) % detail, py = (cy + dy + detail) % detail;
                        detailPx[py * detail + px] = new Color(tone, tone, tone);
                    }
            }
            var detailTex = DokuKaydet("zemin_ayrinti", detail, detailPx, TextureWrapMode.Repeat);

            var m = Malzeme("Zemin", Color.white, macroTex, smooth: 0.05f);
            m.SetTextureScale("_BaseMap", Vector2.one);
            m.SetTexture("_DetailAlbedoMap", detailTex);
            m.SetFloat("_DetailAlbedoMapScale", 1f);
            m.SetTextureScale("_DetailAlbedoMap", new Vector2(70f, 70f));
            m.EnableKeyword("_DETAIL_MULX2");
            EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D DokuKaydet(string name, int size, Color[] px, TextureWrapMode wrap)
        {
            var path = $"{Data}/Textures/{name}.png";
            var tex = new Texture2D(size, size, TextureFormat.RGB24, true);
            tex.SetPixels(px);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode = wrap;
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 4;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>İz ve parıltılar için eklemeli (additive) saydam parçacık malzemesi.</summary>
        static Material IzMalzemesi()
        {
            var path = Data + "/Materials/Iz.mat";
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        static VolumeProfile IsikProfili()
        {
            var path = Data + "/IsikProfili.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            void Ekle(VolumeComponent c) { c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(c, profile); }

            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(1.2f);
            bloom.threshold.Override(0.95f);
            bloom.scatter.Override(0.7f);
            Ekle(bloom);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            Ekle(tone);
            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.6f);
            ca.contrast.Override(18f);
            ca.saturation.Override(10f);
            Ekle(ca);
            var wb = profile.Add<WhiteBalance>(true);
            wb.temperature.Override(4f);
            Ekle(wb);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.32f);
            vig.smoothness.Override(0.45f);
            Ekle(vig);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        static Mesh MeshKaydet(Mesh mesh, string name)
        {
            var path = $"{Data}/Meshes/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) { EditorUtility.CopySerialized(mesh, existing); return existing; }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static AnimationClip Klip(string fbx, string name)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).FirstOrDefault(c => KlipAdiUyar(c.name, name));
            if (clip == null) throw new System.Exception($"Klip bulunamadı: {name} ({fbx})");
            return clip;
        }

        static AnimatorController YeniAnimator(string name)
        {
            // Dosyayı silip yeniden yaratma: bellekteki prefablar eski (silinmiş) nesneyi göstermeye devam eder
            // ve düşmanlar controller'sız kalır. Bunun yerine mevcut controller'ı boşaltıp yeniden doldur.
            var path = $"{Data}/Animators/{name}.controller";
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (ac == null) return AnimatorController.CreateAnimatorControllerAtPath(path);
            while (ac.parameters.Length > 0) ac.RemoveParameter(0);
            while (ac.layers.Length > 1) ac.RemoveLayer(1);
            var sm = ac.layers[0].stateMachine;
            foreach (var t in sm.anyStateTransitions.ToArray()) sm.RemoveAnyStateTransition(t);
            foreach (var s in sm.states.ToArray()) sm.RemoveState(s.state);
            foreach (var m in sm.stateMachines.ToArray()) sm.RemoveStateMachine(m.stateMachine);
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(path).OfType<UnityEditor.Animations.BlendTree>().ToArray())
                Object.DestroyImmediate(sub, true);
            return ac;
        }

        static AnimatorController OyuncuAnimatoru(string fbx)
        {
            var ac = YeniAnimator("Oyuncu");
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Dash", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Dead", AnimatorControllerParameterType.Bool);
            var ps = ac.parameters;
            ps.First(p => p.name == "Grounded").defaultBool = true;
            ac.parameters = ps;

            var sm = ac.layers[0].stateMachine;
            var loco = ac.CreateBlendTreeInController("Hareket", out var tree, 0);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(Klip(fbx, "Idle_Loop"), 0f);
            tree.AddChild(Klip(fbx, "Jog_Fwd_Loop"), 1f);
            sm.defaultState = loco;

            var air = sm.AddState("Havada");
            air.motion = Klip(fbx, "Jump_Loop");
            var dash = sm.AddState("Atilma");
            dash.motion = Klip(fbx, "Roll");
            dash.speed = 1.8f;
            var death = sm.AddState("Olum");
            death.motion = Klip(fbx, "Death01");

            var t = loco.AddTransition(air); t.hasExitTime = false; t.duration = 0.1f; t.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
            t = air.AddTransition(loco); t.hasExitTime = false; t.duration = 0.1f; t.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            t = sm.AddAnyStateTransition(dash); t.hasExitTime = false; t.duration = 0.05f; t.canTransitionToSelf = false; t.AddCondition(AnimatorConditionMode.If, 0, "Dash");
            t = dash.AddTransition(loco); t.hasExitTime = true; t.exitTime = 0.85f; t.duration = 0.1f;
            t = sm.AddAnyStateTransition(death); t.hasExitTime = false; t.duration = 0.1f; t.canTransitionToSelf = false; t.AddCondition(AnimatorConditionMode.If, 0, "Dead");

            // Silah kolu katmanı: bacaklar ve gövde koşmaya devam eder, yalnız sağ (silahlı) kol öne savurup atar.
            // Gövdeyi maskeye katma: Spell_Simple_Shoot göğsü ~45° döndürüp karakteri yan koşuyor gösterdi.
            ac.AddParameter("Cast", AnimatorControllerParameterType.Trigger);
            ac.AddLayer("UstGovde");
            var layers = ac.layers;
            layers[1].defaultWeight = 1f;
            layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
            layers[1].avatarMask = UstGovdeMaskesi();
            ac.layers = layers;
            var upper = ac.layers[1].stateMachine;
            var empty = upper.AddState("Bos");
            upper.defaultState = empty;
            var cast = upper.AddState("Buyu");
            cast.motion = Klip(fbx, "Punch_Cross");
            cast.speed = 1.6f;
            t = empty.AddTransition(cast); t.hasExitTime = false; t.duration = 0.05f; t.AddCondition(AnimatorConditionMode.If, 0, "Cast");
            t = cast.AddTransition(empty); t.hasExitTime = true; t.exitTime = 0.8f; t.duration = 0.15f;
            EditorUtility.SetDirty(ac);
            return ac;
        }

        /// <summary>Humanoid silah kolu maskesi: yalnız sağ kol ve parmaklar (gövde, baş, bacaklar alt katmanda kalır).</summary>
        static AvatarMask UstGovdeMaskesi()
        {
            var path = Data + "/Animators/UstGovde.mask";
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            bool isNew = mask == null;
            if (isNew) mask = new AvatarMask();
            mask.transformCount = 0;
            for (var p = AvatarMaskBodyPart.Root; p < AvatarMaskBodyPart.LastBodyPart; p++)
                mask.SetHumanoidBodyPartActive(p, p == AvatarMaskBodyPart.RightArm || p == AvatarMaskBodyPart.RightFingers);
            if (isNew) AssetDatabase.CreateAsset(mask, path);
            else EditorUtility.SetDirty(mask);
            return mask;
        }

        internal static AnimatorController DusmanAnimatoru(string name, string fbx, string runClip)
        {
            var ac = YeniAnimator(name);
            ac.AddParameter("Die", AnimatorControllerParameterType.Trigger);
            var sm = ac.layers[0].stateMachine;
            var run = sm.AddState("Kos");
            run.motion = Klip(fbx, runClip);
            sm.defaultState = run;
            var death = sm.AddState("Olum");
            death.motion = Klip(fbx, "Death_C_Skeletons");
            var t = sm.AddAnyStateTransition(death); t.hasExitTime = false; t.duration = 0.08f; t.canTransitionToSelf = false; t.AddCondition(AnimatorConditionMode.If, 0, "Die");
            EditorUtility.SetDirty(ac);
            return ac;
        }

        internal static AnimatorController SavasciAnimatoru(string name, string fbx, string runClip, string attackClip)
        {
            var ac = YeniAnimator(name);
            foreach (var p in new[] { "Die", "Attack", "Spawn" }) ac.AddParameter(p, AnimatorControllerParameterType.Trigger);
            var sm = ac.layers[0].stateMachine;
            var run = sm.AddState("Kos");
            run.motion = Klip(fbx, runClip);
            sm.defaultState = run;
            var death = sm.AddState("Olum");
            death.motion = Klip(fbx, "Death_C_Skeletons");
            var attack = sm.AddState("Saldiri");
            attack.motion = Klip(fbx, attackClip);
            attack.speed = 0.9f;
            var spawn = sm.AddState("Dogus");
            spawn.motion = Klip(fbx, "Spawn_Ground_Skeletons");
            spawn.speed = 1.6f;
            var t = sm.AddAnyStateTransition(death); t.hasExitTime = false; t.duration = 0.08f; t.canTransitionToSelf = false; t.AddCondition(AnimatorConditionMode.If, 0, "Die");
            t = sm.AddAnyStateTransition(attack); t.hasExitTime = false; t.duration = 0.1f; t.canTransitionToSelf = false; t.AddCondition(AnimatorConditionMode.If, 0, "Attack");
            t = attack.AddTransition(run); t.hasExitTime = true; t.exitTime = 0.9f; t.duration = 0.15f;
            t = sm.AddAnyStateTransition(spawn); t.hasExitTime = false; t.duration = 0.05f; t.canTransitionToSelf = false; t.AddCondition(AnimatorConditionMode.If, 0, "Spawn");
            t = spawn.AddTransition(run); t.hasExitTime = true; t.exitTime = 0.95f; t.duration = 0.2f;
            EditorUtility.SetDirty(ac);
            return ac;
        }

        internal static void SilahAyarla(string path)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            imp.animationType = ModelImporterAnimationType.None;
            imp.importAnimation = false;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.SaveAndReimport();
        }

        internal static GameObject Model(string fbx, Transform parent, float scale, Material mat, RuntimeAnimatorController ac, AnimatorCullingMode culling)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            // İç içe prefab bağlantısını çöz: eklenen bileşenler ve ayarlar kendi prefabımızda kalıcı olsun.
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.SetParent(parent, false);
            model.transform.localScale = Vector3.one * scale;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (mat != null) r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.On;
            }
            var anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.avatar = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault();
            anim.runtimeAnimatorController = ac;
            anim.applyRootMotion = false;
            anim.cullingMode = culling;
            if (anim.avatar == null) throw new System.Exception("Avatar oluşmadı: " + fbx);
            return model;
        }

        static GameObject DusmanPrefabi(string name, string fbx, float scale, Material mat, RuntimeAnimatorController ac, EnemyKind kind)
        {
            var root = new GameObject(name);
            root.AddComponent<Enemy>().kind = kind;
            var culling = kind == EnemyKind.Boss ? AnimatorCullingMode.AlwaysAnimate : AnimatorCullingMode.CullCompletely;
            var model = Model(fbx, root.transform, scale, mat, ac, culling);
            var before = model.GetComponent<Animator>().runtimeAnimatorController;
            // Var olan prefabın üstüne yazınca Unity bellekteki eski kopyayı (controller'ı kopuk) döndürüyor;
            // önce controller'ı diske yaz, eski prefabı sil, temiz dosyaya kaydet.
            AssetDatabase.SaveAssets();
            var prefabPath = $"{Data}/Prefabs/{name}.prefab";
            AssetDatabase.DeleteAsset(prefabPath);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            var after = prefab.GetComponentInChildren<Animator>().runtimeAnimatorController;
            if (after == null)
                throw new System.Exception($"{name}: ac={(ac ? ac.name : "null")} kayittanOnce={(before ? before.name : "null")} kayittanSonra=null animatorSayisi={prefab.GetComponentsInChildren<Animator>(true).Length}");
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------- Sahne ----------

        static void IsikVeOrtam()
        {
            // Alçak, turuncu batan güneş: uzun gölgeler
            var sun = new GameObject("Gunes").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.66f, 0.42f);
            sun.intensity = 1.9f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.transform.rotation = Quaternion.Euler(32f, -42f, 0f);
            RenderSettings.sun = sun;

            // Ters yönden soğuk mor dolgu ışığı
            var fill = new GameObject("DolguIsigi").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.45f, 0.4f, 0.75f);
            fill.intensity = 0.35f;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(50f, 140f, 0f);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.52f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.36f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.21f, 0.18f, 0.17f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogDensity = 0.012f;

            var vol = new GameObject("IsikAyari").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = IsikProfili();
        }

        static Camera Kamera()
        {
            var go = new GameObject("Kamera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = FogColor;
            cam.fieldOfView = 52f;
            cam.farClipPlane = 220f;
            go.AddComponent<AudioListener>();
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            go.AddComponent<FollowCamera>();
            go.transform.SetPositionAndRotation(new Vector3(0f, 15f, -11f), Quaternion.Euler(50f, 0f, 0f));
            return cam;
        }

        static void Dunya(Material ground)
        {
            foreach (var h in HaritaVerisi.Hepsi) HaritaKur(h.bolge);
        }

        /// <summary>Bölgenin dünya kökünün adı (Küllü Orman eski adıyla "Dunya").</summary>
        public static string KokAdi(RegionId r) => r == RegionId.KulluOrman ? "Dunya" : "Dunya_" + r;

        /// <summary>
        /// Bir bölgenin haritasını kurar: arazi, dekor, simge yapılar, sunaklar, otlar. Kurulum sırasında Zemin o haritayı okur.
        /// Küllü Orman dışındaki kökler kapalı durur (koşu Küllü Orman'da başlar).
        /// </summary>
        public static GameObject HaritaKur(RegionId r)
        {
            var eski = Zemin.Harita;
            Zemin.Harita = HaritaVerisi.For(r);
            try
            {
                var world = new GameObject(KokAdi(r)).transform;
                world.gameObject.AddComponent<HaritaKoku>().bolge = r;
                AraziKurucu.Kur(world, AraziKurucu.Katmanlar(r), AraziKurucu.VeriYolu(r));
                DunyaKurucu.Kur(world, Seed + (int)r * 101);
                var otlar = r == RegionId.KulluOrman ? DunyaKurucu.OtTurleri() : r == RegionId.DonmusMezarlik ? DunyaKurucu.KiragiOtlari() : null;
                if (otlar != null)
                {
                    var scatter = new GameObject("OtVeCicekler").AddComponent<InstancedScatter>();
                    scatter.transform.SetParent(world);
                    scatter.Configure(otlar, RunConfig.ArenaRadius - 2f);
                }
                SaydamMalzemeler.Kur(world.gameObject);
                if (r != RegionId.KulluOrman) world.gameObject.SetActive(false);
                return world.gameObject;
            }
            finally { Zemin.Harita = eski; }
        }

        /// <summary>Balçık: Blender modeli + kodla zıplama animasyonu.</summary>
        internal static GameObject BalcikPrefabi(string name, float scale, EnemyKind kind, Material govde = null, Mesh govdeMesh = null)
        {
            var root = new GameObject(name);
            root.AddComponent<Enemy>().kind = kind;
            var body = new GameObject("Govde").transform;
            body.SetParent(root.transform, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(DunyaKurucu.Model("Balcik"));
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.SetParent(body, false);
            model.transform.localScale = Vector3.one * scale;
            // Blender'da gözler -Y'de; FBX dönüşümünden sonra Unity'de zaten +Z'ye (ileri) bakıyor.
            model.transform.localRotation = Quaternion.identity;
            if (govde != null)
                foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    bool bizim = false;
                    for (int i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].name == "Balcik") { mats[i] = govde; bizim = true; }
                    r.sharedMaterials = mats;
                    if (bizim && govdeMesh != null && r.TryGetComponent<MeshFilter>(out var mf)) mf.sharedMesh = govdeMesh;
                }
            var anim = root.AddComponent<ProceduralAnim>();
            anim.mode = ProceduralAnim.Mode.Slime;
            anim.body = body;
            anim.hopSpeed = kind == EnemyKind.SpiderSmall || kind == EnemyKind.MagmaSlimeSmall ? 10f : 7f;
            return KaydetPrefab(root, name);
        }

        /// <summary>Yarasa: gövde + iki kanat (biri aynalı), kodla kanat çırpma.</summary>
        static GameObject YarasaPrefabi()
        {
            var root = new GameObject("Yarasa");
            root.AddComponent<Enemy>().kind = EnemyKind.Bug;
            var fly = new GameObject("Ucus").transform;
            fly.SetParent(root.transform, false);
            var body = (GameObject)PrefabUtility.InstantiatePrefab(DunyaKurucu.Model("Yarasa_Govde"));
            PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            body.transform.SetParent(fly, false);
            body.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            body.transform.localScale = Vector3.one * 1.3f;
            Transform Kanat(string n, float side)
            {
                var pivot = new GameObject(n).transform;
                pivot.SetParent(fly, false);
                pivot.localPosition = new Vector3(side * 0.28f, 0.05f, 0f);
                var w = (GameObject)PrefabUtility.InstantiatePrefab(DunyaKurucu.Model("Yarasa_Kanat"));
                PrefabUtility.UnpackPrefabInstance(w, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                w.transform.SetParent(pivot, false);
                w.transform.localScale = new Vector3(-side * 1.5f, 1.5f, 1.5f);
                return pivot;
            }
            var anim = root.AddComponent<ProceduralAnim>();
            anim.mode = ProceduralAnim.Mode.Bat;
            anim.body = fly;
            anim.wingLeft = Kanat("KanatSol", -1f);
            anim.wingRight = Kanat("KanatSag", 1f);
            return KaydetPrefab(root, "Yarasa");
        }

        internal static GameObject KaydetPrefab(GameObject root, string name)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.On;
            AssetDatabase.SaveAssets();
            var path = $"{Data}/Prefabs/{name}.prefab";
            AssetDatabase.DeleteAsset(path);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject Oyuncu(Material mat, RuntimeAnimatorController ac, Transform cam)
        {
            var root = new GameObject("Oyuncu");
            var cc = root.AddComponent<CharacterController>();
            cc.height = 2.3f;
            cc.radius = 0.5f;
            cc.center = new Vector3(0f, 1.15f, 0f);
            cc.stepOffset = 0.4f;
            cc.skinWidth = 0.05f;
            var pc = root.AddComponent<PlayerController>();
            Ata(pc, "cameraTransform", cam);
            var models = KahramanModelleri(root.transform, ac);
            var so = new SerializedObject(pc);
            var arr = so.FindProperty("models");
            arr.arraySize = models.Length;
            for (int i = 0; i < models.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = models[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            root.transform.position = Zemin.BaslangicNoktasi + Vector3.up * 0.05f;
            return root;
        }

        static void Ata(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) throw new System.Exception($"Alan yok: {target.GetType().Name}.{field}");
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
