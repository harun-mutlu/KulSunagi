using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace KulSunagi.Editor
{
    /// <summary>Kahramanlar, hazine sandığı ve eşya malzemeleri.</summary>
    public static partial class SahneKurucu
    {
        /// <summary>
        /// CharacterId sırasıyla: FBX, doku (null = FBX'in kendi malzemeleri), ad ve gizlenecek parçalar.
        /// Modeller Sketchfab'den (CC-BY, Emegi_Gecenler.txt), Blender'da kahraman_hazirla.py / kahraman_iskelet.py ile
        /// Mixamo adlı insan iskeletine bağlandı; animasyonlar Quaternius UAL kütüphanesinden (Humanoid).
        /// </summary>
        public static readonly (CharacterId id, string fbx, string texture, string material, string[] hide)[] Kahramanlar =
        {
            (CharacterId.Buyucu, Art + "/Kahraman_Buyucu.fbx", null, "Buyucu", new string[0]),
            (CharacterId.Sovalye, Art + "/Kahraman_Sovalye.fbx", null, "Sovalye", new string[0]),
            (CharacterId.Barbar, Art + "/Kahraman_Barbar.fbx", null, "Barbar", new string[0]),
            (CharacterId.Haydut, Art + "/Kahraman_Haydut.fbx", null, "Haydut", new string[0]),
        };

        /// <summary>Oyundaki kahraman boyu (eski KayKit kahramanlarının ortalaması: 2.37–2.90).</summary>
        const float KahramanBoyu = 2.6f;

        public static Material KahramanMalzemesi(CharacterId id)
        {
            var k = Kahramanlar[(int)id];
            if (k.texture == null) return null;
            return Malzeme(k.material, Color.white, AssetDatabase.LoadAssetAtPath<Texture2D>(k.texture));
        }

        /// <summary>Kahraman FBX'lerini Humanoid içe aktarır, malzemelerini Art/Characters/Dokular/&lt;ad&gt;/ dokularıyla doldurur.</summary>
        public static string KahramanlariIceAl()
        {
            var r = new System.Collections.Generic.List<string>();
            foreach (var k in Kahramanlar)
            {
                // Büyücünün ayakları cüppenin altında ağırlıksız: "ağırlıksız kemikleri at" ayarı ayağı silip avatarı bozar
                ((ModelImporter)AssetImporter.GetAtPath(k.fbx)).optimizeBones = false;
                InsanAyarla(k.fbx, false, null);
                MixamoEsle(k.fbx);
                CanavarAyarla(k.fbx, new string[0], generic: false, texRoot: Art + "/Dokular", texSize: 2048);
                var av = AssetDatabase.LoadAllAssetsAtPath(k.fbx).OfType<Avatar>().FirstOrDefault();
                if (av == null || !av.isHuman || !av.isValid) throw new System.Exception("Kahraman avatarı geçersiz: " + k.fbx);
                r.Add($"{k.material}: boy {Boy(AssetDatabase.LoadAssetAtPath<GameObject>(k.fbx)):0.00} -> ölçek {KahramanOlcegi(k.id):0.000}");
            }
            r.Add(SilahlariIceAl());
            return string.Join(" | ", r);
        }

        /// <summary>Mixamo adlı kemikleri elle eşle (otomatik eşleme büyücünün dik ve bitişik bacaklarında ayağı bulamadı).</summary>
        static void MixamoEsle(string fbx)
        {
            var map = new System.Collections.Generic.Dictionary<string, string>
            {
                { "Hips", "Hips" }, { "Spine", "Spine" }, { "Spine1", "Chest" }, { "Spine2", "UpperChest" }, { "Neck", "Neck" }, { "Head", "Head" },
            };
            foreach (var s in new[] { "Left", "Right" })
            {
                map[s + "Shoulder"] = s + "Shoulder"; map[s + "Arm"] = s + "UpperArm"; map[s + "ForeArm"] = s + "LowerArm"; map[s + "Hand"] = s + "Hand";
                map[s + "UpLeg"] = s + "UpperLeg"; map[s + "Leg"] = s + "LowerLeg"; map[s + "Foot"] = s + "Foot"; map[s + "ToeBase"] = s + "Toes";
            }
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var names = go.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToHashSet();
            var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
            var hd = imp.humanDescription;
            hd.human = map.Where(kv => names.Contains(kv.Key)).Select(kv =>
            {
                var hb = new HumanBone { boneName = kv.Key, humanName = HumanTrait.BoneName.First(b => b.Replace(" ", "") == kv.Value) };
                hb.limit.useDefaultValues = true;
                return hb;
            }).ToArray();
            if (hd.skeleton == null || hd.skeleton.Length == 0)
                hd.skeleton = go.GetComponentsInChildren<Transform>(true).Select(t => new SkeletonBone
                    { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale }).ToArray();
            imp.humanDescription = hd;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.SaveAndReimport();
        }

        /// <summary>
        /// Sağ ele takılan silahlar (Blender silah_hazirla.py: uzun eksen Blender +Z = Unity +Y, tutma noktası orijinde, metre).
        /// ters: iş ucu -Y'de ise. kos / atis: koşu ve atış pozlarında silah ucunun bakacağı yön, modelin ekseninde
        /// (z = karakterin önü); oyunda SilahKolu bileği buna göre döndürür. dondur: silahın kendi ekseni çevresinde dönüşü.
        /// uc: tutma noktasından mermilerin çıktığı uca uzaklık (gerçek metre). Haydudun kılıcı modelin içinde, takılmaz.
        /// </summary>
        static readonly (CharacterId id, string fbx, bool ters, Vector3 kos, Vector3 atis, float dondur, float uc)[] KahramanSilahlari =
        {
            (CharacterId.Buyucu, Art + "/Silah_Asa.fbx", false, new Vector3(0f, 1f, 0.2f), new Vector3(0f, 0.75f, 0.65f), 0f, 0.92f),
            (CharacterId.Sovalye, Art + "/Silah_Kilic.fbx", false, new Vector3(0.1f, 0.6f, 1f), new Vector3(0f, 0.1f, 1f), 0f, 1.0f),
            (CharacterId.Barbar, Art + "/Silah_Balta.fbx", false, new Vector3(0f, 1f, 0.35f), new Vector3(0f, 0.6f, 0.8f), 0f, 0.85f),
        };

        /// <summary>Silahlar kahramanlarla aynı oranda büyür (gerçek ~1,85 m insan → oyunda KahramanBoyu).</summary>
        const float SilahOlcegi = KahramanBoyu / 1.85f;

        public static string SilahlariIceAl()
        {
            var r = new System.Collections.Generic.List<string>();
            foreach (var s in KahramanSilahlari)
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath(s.fbx);
                imp.animationType = ModelImporterAnimationType.None;
                imp.importAnimation = false;
                imp.SaveAndReimport();
                CanavarAyarla(s.fbx, new string[0], generic: false, texRoot: Art + "/Dokular", texSize: 1024);
                if (s.id == CharacterId.Barbar)
                {
                    // Balta barbarın kendi dokusunu kullanır
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(Data + "/Materials/Canavar/Kahraman_Barbar_Barbar.mat");
                    if (mat != null) { imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Barbar"), mat); imp.SaveAndReimport(); }
                }
                r.Add($"{System.IO.Path.GetFileNameWithoutExtension(s.fbx)}: boy {Boy(AssetDatabase.LoadAssetAtPath<GameObject>(s.fbx)):0.00}");
            }
            return string.Join(" | ", r);
        }

        /// <summary>Modeli oyuncu animatörüyle bir poza getirir (edit modunda; oyundaki duruşla aynı, kök dönmez).</summary>
        internal static void OyuncuPozu(Animator a, float speed, bool cast, float castT = 0.3f)
        {
            a.Rebind();
            a.SetFloat("Speed", speed);
            a.SetBool("Grounded", true);
            if (cast) a.Play("Buyu", 1, castT);
            a.Update(0f);
            a.Update(0.001f);
        }

        /// <summary>
        /// Silahı modelin sağ el kemiğine takar: koşu pozunda tutma noktası avucun ortasına, ucu 'kos' yönüne gelir ve ele bağlanır.
        /// Atış pozundaki yönü oyunda SilahKolu bileşeni ayarlar. Sonra kemikler eski hâline döner.
        /// </summary>
        static void SilahTak(GameObject model, CharacterId id)
        {
            var s = KahramanSilahlari.FirstOrDefault(x => x.id == id);
            if (s.fbx == null) return;
            var anim = model.GetComponent<Animator>();
            var hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            var fore = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
            if (hand == null || fore == null) throw new System.Exception("Sağ el kemiği yok: " + model.name);
            var mt = model.transform;
            var kayit = model.GetComponentsInChildren<Transform>(true).Select(t => (t, t.localPosition, t.localRotation, t.localScale)).ToArray();

            OyuncuPozu(anim, 1f, false);
            var dir = mt.TransformDirection(s.kos.normalized);
            var perp = Vector3.ProjectOnPlane(mt.forward, dir);
            if (perp.sqrMagnitude < 0.01f) perp = Vector3.ProjectOnPlane(mt.up, dir);
            perp = Quaternion.AngleAxis(s.dondur, dir) * perp.normalized;
            var root = new GameObject("Silah").transform;
            root.SetPositionAndRotation(hand.position + (hand.position - fore.position).normalized * 0.09f * SilahOlcegi / 1.4f,
                Quaternion.LookRotation(perp, dir));
            root.SetParent(hand, true);
            root.localScale = Vector3.one * (SilahOlcegi / hand.lossyScale.x);

            var w = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(s.fbx));
            PrefabUtility.UnpackPrefabInstance(w, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            w.name = "Model";
            // FBX kökünde içe aktarmanın eksen dönüşümü (-90° X) var: korunur, üstüne yalnız ters çevirme eklenir
            var importRot = w.transform.localRotation;
            w.transform.SetParent(root, false);
            w.transform.localRotation = (s.ters ? Quaternion.Euler(180f, 0f, 0f) : Quaternion.identity) * importRot;
            foreach (var rr in w.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = ShadowCastingMode.On;
            var uc = new GameObject("SilahUcu").transform;
            uc.SetParent(root, false);
            uc.localPosition = Vector3.up * s.uc;
            model.AddComponent<SilahKolu>().Kur(hand, root, uc, s.kos, s.atis);

            anim.Rebind();
            foreach (var (t, p, q, sc) in kayit) { t.localPosition = p; t.localRotation = q; t.localScale = sc; }
        }

        /// <summary>Modeli KahramanBoyu'na getiren ölçek.</summary>
        static float KahramanOlcegi(CharacterId id)
        {
            float boy = Boy(AssetDatabase.LoadAssetAtPath<GameObject>(Kahramanlar[(int)id].fbx));
            return boy > 0f ? KahramanBoyu / boy : 1f;
        }

        public static void GizliParcalariKapat(GameObject model, string[] hide)
        {
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (hide.Contains(t.name)) t.gameObject.SetActive(false);
        }

        /// <summary>Eşya FBX'leri için dokulu malzeme (KayKit eşyaları kahraman dokularını paylaşır).</summary>
        public static Material EsyaMalzemesi(string texture)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/Items/{texture}_texture.png");
            return Malzeme("Esya_" + texture, Color.white, tex, smooth: 0.35f);
        }

        public static Mesh EsyaMesh(string name) =>
            AssetDatabase.LoadAllAssetsAtPath($"{Root}/Art/Items/{name}.fbx").OfType<Mesh>().First();

        static void EsyaModelleriniAyarla()
        {
            foreach (var path in System.IO.Directory.GetFiles(Root + "/Art/Items", "*.fbx").Select(p => p.Replace('\\', '/')))
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                imp.animationType = ModelImporterAnimationType.None;
                imp.importAnimation = false;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.SaveAndReimport();
            }
        }

        /// <summary>
        /// Tüm sahneyi kurmadan yalnız dünyayı (arazi, dekor, sunaklar, otlar) yeniden kurar ve sahneyi kaydeder.
        /// Düşman prefablarına ve oyuncuya dokunmaz.
        /// </summary>
        public static string DunyaYenile() => HaritalariYenile(RegionId.KulluOrman, RegionId.DonmusMezarlik, RegionId.LavSunagi);
        public static string OrmanYenile() => HaritalariYenile(RegionId.KulluOrman);
        public static string MezarlikYenile() => HaritalariYenile(RegionId.DonmusMezarlik);
        public static string LavYenile() => HaritalariYenile(RegionId.LavSunagi);
        public static string HaritaModelleriniAl() => HaritaModelleri.Al();

        /// <summary>
        /// Işıma rengi olan her URP Lit malzemede _EMISSION anahtarını açar ve GI bayrağını RealtimeEmissive yapar.
        /// URP malzemeyi her yüklediğinde (ValidateMaterial) anahtarı bu bayraktan yeniden hesaplar: bayrak None kalırsa
        /// anahtar her derlemeden sonra kapanıyor, çatlaklar ve vuruş parlaması sönüyordu. Eşik 0,002: vuruş parlaması için
        /// bırakılan 0,003'lük ışımalar da kapsanır.
        /// </summary>
        public static string IsimaAnahtarlari()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { Data + "/Materials" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m == null || m.shader == null || !m.shader.name.StartsWith("Universal Render Pipeline/Lit") || !m.HasProperty("_EmissionColor")) continue;
                if (m.GetColor("_EmissionColor").maxColorComponent < 0.002f) continue;
                bool bayrak = (m.globalIlluminationFlags & MaterialGlobalIlluminationFlags.AnyEmissive) != 0;
                if (bayrak && m.IsKeywordEnabled("_EMISSION")) continue;
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.EnableKeyword("_EMISSION");
                EditorUtility.SetDirty(m);
                n++;
            }
            AssetDatabase.SaveAssets();
            return $"ışıma anahtarı açılan malzeme: {n}";
        }

        /// <summary>Verilen bölgelerin dünya köklerini silip yeniden kurar (diğer köklere, düşmanlara ve oyuncuya dokunmaz).</summary>
        static string HaritalariYenile(params RegionId[] bolgeler)
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Play modu açıkken olmaz; önce 'dur'.");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            var rapor = new System.Collections.Generic.List<string>();
            foreach (var r in bolgeler)
            {
                GameObject eski = null;
                foreach (var k in Object.FindObjectsByType<HaritaKoku>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (k.bolge == r) eski = k.gameObject;
                if (eski == null) eski = GameObject.Find(KokAdi(r));
                int index = eski != null ? eski.transform.GetSiblingIndex() : -1;
                if (eski == null && r != RegionId.KulluOrman)
                {
                    var orman = GameObject.Find("Dunya");
                    if (orman != null) index = orman.transform.GetSiblingIndex() + (int)r;
                }
                if (eski != null) Object.DestroyImmediate(eski);
                var yeni = HaritaKur(r);
                if (index >= 0) yeni.transform.SetSiblingIndex(index);
                int sunak = yeni.GetComponentsInChildren<Altar>(true).Length;
                rapor.Add($"{r}: {yeni.transform.childCount} nesne, {sunak} sunak");
            }
            // Dağ halkasında görünen arazi yerleştirme yüksekliğinden alçak kalabiliyor: havada kalan dekoru zemine indir
            foreach (var r in bolgeler) rapor.Add(Teshis.BolgeyiZemineOturt(r));
            var oyuncu = Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (oyuncu != null) oyuncu.transform.position = Zemin.BaslangicNoktasi + Vector3.up * 0.05f;
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, ScenePath);
            return "Dünya yenilendi: " + string.Join(" | ", rapor) + " | " + IsimaAnahtarlari();
        }

        /// <summary>
        /// Tüm sahneyi kurmadan yalnız oyuncuyu yeniler: kahramanları ve silahları içe alır, oyuncu animatörünü yeniden üretir,
        /// sahnedeki oyuncunun modellerini silip yeniden kurar ve sahneyi kaydeder (düşman prefablarına dokunmaz).
        /// </summary>
        public static string OyuncuYenile()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Play modu açıkken olmaz; önce 'dur'.");
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            var rapor = KahramanlariIceAl();
            var ac = OyuncuAnimatoru(Ual);
            var pc = Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (pc == null) throw new System.Exception("Sahnede oyuncu yok");
            var so = new SerializedObject(pc);
            var arr = so.FindProperty("models");
            for (int i = 0; i < arr.arraySize; i++)
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue is GameObject old) Object.DestroyImmediate(old);
            var models = KahramanModelleri(pc.transform, ac);
            arr.arraySize = models.Length;
            for (int i = 0; i < models.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = models[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, ScenePath);
            return "Oyuncu yenilendi: " + rapor;
        }

        /// <summary>Oyuncu kökünün altına dört kahraman modelini kurar; seçilmeyenler kapalı durur.</summary>
        static GameObject[] KahramanModelleri(Transform root, RuntimeAnimatorController ac)
        {
            var models = new GameObject[Kahramanlar.Length];
            for (int i = 0; i < Kahramanlar.Length; i++)
            {
                var k = Kahramanlar[i];
                var m = Model(k.fbx, root, KahramanOlcegi(k.id), KahramanMalzemesi(k.id), ac, AnimatorCullingMode.AlwaysAnimate);
                m.name = "Model_" + k.material;
                GizliParcalariKapat(m, k.hide);
                SilahTak(m, k.id);
                m.SetActive(i == 0);
                models[i] = m;
            }
            return models;
        }

        /// <summary>Hazine sandığı: gövde + menteşeden dönen kapak + altın ışık.</summary>
        static GameObject SandikPrefabi()
        {
            var root = new GameObject("Sandik");
            var body = (GameObject)PrefabUtility.InstantiatePrefab(DunyaKurucu.Model("Sandik_Govde"));
            PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            body.transform.SetParent(root.transform, false);
            var lidPivot = new GameObject("Kapak").transform;
            lidPivot.SetParent(root.transform, false);
            lidPivot.localPosition = new Vector3(0f, 0.68f, -0.43f);
            var lid = (GameObject)PrefabUtility.InstantiatePrefab(DunyaKurucu.Model("Sandik_Kapak"));
            PrefabUtility.UnpackPrefabInstance(lid, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            lid.transform.SetParent(lidPivot, false);
            var light = new GameObject("Isik").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.75f, 0.35f);
            light.range = 7f;
            light.intensity = 3f;
            light.shadows = LightShadows.None;
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            return KaydetPrefab(root, "Sandik");
        }
    }
}
