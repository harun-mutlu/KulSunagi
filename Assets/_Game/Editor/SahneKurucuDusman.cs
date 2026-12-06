using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>Sonradan eklenen düşmanlar: Kor Hortlağı, Kalkanlı İskelet, Okçu İskelet. Sahneyi yeniden kurmadan prefab üretir ve ayarlara bağlar.</summary>
    public static partial class SahneKurucu
    {
        const string Silahlar = Root + "/Art/Weapons";

        public static string YeniDusmanlariKur()
        {
            var report = new List<string>();
            SilahAyarla(Silahlar + "/Skeleton_Shield_Large_A.fbx");
            SilahAyarla(Silahlar + "/Skeleton_Crossbow.fbx");
            var skelTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/skeleton_texture.png");
            var prop = Malzeme("IskeletEsya", Color.white, skelTex, emission: Color.black, smooth: 0.3f);
            var korMat = Malzeme("KorHortlagi", new Color(1f, 0.72f, 0.55f), skelTex, emission: new Color(1f, 0.32f, 0.05f) * 1.4f);
            var kalkanMat = Malzeme("IskeletKalkanli", new Color(0.78f, 0.8f, 0.9f), skelTex, emission: Color.black);
            var okcuMat = Malzeme("IskeletOkcu", new Color(0.9f, 0.84f, 0.72f), skelTex, emission: new Color(0.05f, 0.12f, 0.02f));

            var korAc = DusmanAnimatoru("KorHortlagi", Art + "/Skeleton_Minion.fbx", "Running_C");
            var kalkanAc = SavasciAnimatoru("IskeletKalkanli", Art + "/Skeleton_Warrior.fbx", "Walking_D_Skeletons", "1H_Melee_Attack_Chop");
            var okcuAc = SavasciAnimatoru("IskeletOkcu", Art + "/Skeleton_Rogue.fbx", "Running_A", "1H_Ranged_Shoot");

            var cfg = AssetDatabase.LoadAssetAtPath<RunConfig>(Data + "/KosuAyarlari.asset");
            cfg.exploderPrefab = EkliPrefab("KorHortlagi", Art + "/Skeleton_Minion.fbx", 0.95f, korMat, korAc, EnemyKind.Exploder, null, report);
            cfg.shieldPrefab = EkliPrefab("IskeletKalkanli", Art + "/Skeleton_Warrior.fbx", 1.05f, kalkanMat, kalkanAc, EnemyKind.ShieldBearer,
                m => Tak(m, Silahlar + "/Skeleton_Shield_Large_A.fbx", prop, "handslot.l", report), report);
            cfg.archerPrefab = EkliPrefab("IskeletOkcu", Art + "/Skeleton_Rogue.fbx", 0.88f, okcuMat, okcuAc, EnemyKind.Archer,
                m => Tak(m, Silahlar + "/Skeleton_Crossbow.fbx", prop, "handslot.r", report), report);
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            return string.Join("\n", report);
        }

        /// <summary>Kül Ejderhası boss prefabı (Art/Monsters/KulEjderhasi.fbx, Blender'da sadeleştirildi).</summary>
        public static string EjderhaKur()
        {
            var prefab = CanavarPrefabi("KulEjderhasi", 18f, EnemyKind.Dragon, run: "Walk", attack: "Saldiri", death: "Olum",
                loops: new[] { "Walk", "Run", "Idle_Stand", "Idle_Sit", "Fly" });
            EjderhaHareketi(AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(Data + "/Animators/Canavar_KulEjderhasi.controller"),
                "Assets/_Game/Art/Monsters/KulEjderhasi.fbx");
            // Boss her zaman canlı oynasın (kamera dışında donmasın)
            var path = AssetDatabase.GetAssetPath(prefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            foreach (var a in root.GetComponentsInChildren<Animator>(true)) a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
            YuruyusPozunaOturt(root, "Walk");
            IsimaAnahtarlari();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            var cfg = AssetDatabase.LoadAssetAtPath<RunConfig>(Data + "/KosuAyarlari.asset");
            cfg.dragonPrefab = prefab;
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            var anim = prefab.GetComponentInChildren<Animator>();
            if (anim.runtimeAnimatorController == null) throw new System.Exception("Ejderha: animator boş");
            var rs = prefab.GetComponentsInChildren<Renderer>(true);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            var mats = rs.SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => $"{m.name}({(m.GetTexture("_BaseMap") ? "doku" : "dokusuz")})").Distinct();
            return $"Ejderha hazır: boyut {b.size}, avatar={(anim.avatar != null)}, malzemeler: {string.Join(", ", mats)}";
        }

        /// <summary>
        /// Ejderha animatörü: "Kos" durumu Hiz'a göre Idle_Stand (0) / Walk (1) / Run (2,2) karışımı olur,
        /// Ucus açıkken Fly oynar (ateş yağmurunda havalanır). Saldırı ve ölüm durumları aynen kalır.
        /// </summary>
        static void EjderhaHareketi(UnityEditor.Animations.AnimatorController ac, string fbx)
        {
            ac.AddParameter("Hiz", AnimatorControllerParameterType.Float);
            ac.AddParameter("Ucus", AnimatorControllerParameterType.Bool);
            var sm = ac.layers[0].stateMachine;
            var kos = sm.states.First(st => st.state.name == "Kos").state;
            foreach (var eski in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(ac)).OfType<UnityEditor.Animations.BlendTree>().ToArray())
                Object.DestroyImmediate(eski, true);
            var bt = new UnityEditor.Animations.BlendTree
            {
                name = "Hareket", blendParameter = "Hiz", blendType = UnityEditor.Animations.BlendTreeType.Simple1D,
                useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy,
            };
            AssetDatabase.AddObjectToAsset(bt, ac);
            bt.AddChild(Klip(fbx, "Idle_Stand"), 0f);
            bt.AddChild(Klip(fbx, "Walk"), 1f);
            bt.AddChild(Klip(fbx, "Run"), 2.2f);
            kos.motion = bt;

            var uc = sm.AddState("Uc");
            uc.motion = Klip(fbx, "Fly");
            var t = sm.AddAnyStateTransition(uc); t.hasExitTime = false; t.duration = 0.3f; t.canTransitionToSelf = false;
            t.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Ucus");
            t = uc.AddTransition(kos); t.hasExitTime = false; t.duration = 0.4f;
            t.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0, "Ucus");
            // Saldırı uçuşu kesmesin: uçuş geçişi saldırıdan önce denensin
            var any = sm.anyStateTransitions.ToList();
            any.Remove(t = any.First(x => x.destinationState == uc)); any.Insert(0, t);
            sm.anyStateTransitions = any.ToArray();
            EditorUtility.SetDirty(ac);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Bağlama pozu (T-poz) ile oyun pozu çok farklı olan modellerde (European Dragon) ortalama ve yere oturtma
        /// verilen klibin ilk karesine göre yapılır: deri ağları pişirilip gerçek sınır ölçülür, model kaydırılır.
        /// </summary>
        static void YuruyusPozunaOturt(GameObject root, string clip)
        {
            var anim = root.GetComponentInChildren<Animator>();
            var c = anim.runtimeAnimatorController.animationClips.FirstOrDefault(x => x.name.EndsWith(clip));
            if (c == null) throw new System.Exception("klip yok: " + clip);
            c.SampleAnimation(anim.gameObject, 0f);
            bool any = false;
            var b = new Bounds();
            var baked = new Mesh();
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.BakeMesh(baked, false);
                foreach (var v in baked.vertices)
                {
                    var w = smr.transform.TransformPoint(v);
                    if (!any) { b = new Bounds(w, Vector3.zero); any = true; } else b.Encapsulate(w);
                }
            }
            Object.DestroyImmediate(baked);
            var model = anim.transform;
            model.position += new Vector3(root.transform.position.x - b.center.x, root.transform.position.y - b.min.y, root.transform.position.z - b.center.z);
        }

        /// <summary>
        /// Kül Tazısı (Harun 2026-12-06: Magma Hound modeli, Art/Monsters/MagmaTazisi.fbx; Blender'da magma_tazi_hazirla.py ile
        /// Kos/Bekle/Saldiri, ölüm klibi yok: yana devrilir). Yönü kemiklerden bulunur (sırtın arkası → baş, +z'ye çevrilir),
        /// boyu deri pişirilerek ölçülür, koşu ayarlarına elit tazı olarak bağlanır. Eski el yapımı model KulTazisi.fbx yerinde durur.
        /// </summary>
        public static string TaziKur()
        {
            const string ad = "MagmaTazisi";
            var fbx = $"{Monsters}/{ad}.fbx";
            AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate);
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (src == null) throw new System.Exception(ad + ".fbx bulunamadı");
            var tmp = Object.Instantiate(src);
            var ts = tmp.GetComponentsInChildren<Transform>(true);
            var hip = ts.FirstOrDefault(t => t.name.StartsWith("DEF-spine.004"));
            var head = ts.FirstOrDefault(t => t.name.StartsWith("DEF-spine.011"));
            if (hip == null || head == null) { Object.DestroyImmediate(tmp); throw new System.Exception("Tazı kemikleri (DEF-spine.004/.011) yok"); }
            var fwd = head.position - hip.position; fwd.y = 0f;
            float yaw = -Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
            Object.DestroyImmediate(tmp);

            var prefab = CanavarPrefabi(ad, 3.9f, EnemyKind.Hound, run: "Kos", attack: "Saldiri", death: null, loops: new[] { "Kos", "Bekle" }, yaw: yaw, prefabName: "KulTazisi");
            prefab = SahneKurucuElite.GercekBoyut(prefab, 3.9f);
            var cfg = AssetDatabase.LoadAssetAtPath<RunConfig>(Data + "/KosuAyarlari.asset");
            cfg.houndPrefab = prefab;
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();

            var anim = prefab.GetComponentInChildren<Animator>();
            if (anim.runtimeAnimatorController == null) throw new System.Exception("Tazı: animator boş");
            var rs = prefab.GetComponentsInChildren<Renderer>(true);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).Select(c => $"{c.name}({c.length:0.00}s{(c.isLooping ? ",döngü" : "")})");
            var mats = rs.SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => $"{m.name}(renk {(m.GetTexture("_BaseMap") ? "+" : "-")}, normal {(m.GetTexture("_BumpMap") ? "+" : "-")}, ışıma {(m.GetTexture("_EmissionMap") ? "+" : "-")})").Distinct();
            return $"Kül Tazısı hazır: yön düzeltmesi {yaw:0}°, boyut {b.size}, klipler {string.Join(", ", clips)}, malzemeler {string.Join(", ", mats)}";
        }

        /// <summary>
        /// Saldırıda boştaki sağ kol (aynalanmış klipte kılıçsız el) geriye/yukarı savrulup kolluk ve pelerini
        /// çarşaf gibi geriyor: eşzamanlı ikinci katman yalnız sağ kolu, yalnız saldırı durumunda durgun pozda tutar.
        /// </summary>
        static void SagKoluSabitle(UnityEditor.Animations.AnimatorController ac, AnimationClip still)
        {
            var dir = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(ac)).Replace('\\', '/');
            var maskPath = $"{dir}/{ac.name}_SagKol.mask";
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
            if (mask == null) { mask = new AvatarMask(); AssetDatabase.CreateAsset(mask, maskPath); }
            for (var bp = AvatarMaskBodyPart.Root; bp < AvatarMaskBodyPart.LastBodyPart; bp++)
                mask.SetHumanoidBodyPartActive(bp, bp == AvatarMaskBodyPart.RightArm || bp == AvatarMaskBodyPart.RightFingers);
            EditorUtility.SetDirty(mask);
            ac.AddLayer("SagKol"); // kendi boş durum makinesiyle; aşağıda eşzamanlıya çevrilir
            var layers = ac.layers;
            var saldiri = layers[0].stateMachine.states.First(s => s.state.name == "Saldiri").state;
            var l = layers[layers.Length - 1];
            l.defaultWeight = 1f; l.avatarMask = mask; l.syncedLayerIndex = 0; l.blendingMode = UnityEditor.Animations.AnimatorLayerBlendingMode.Override;
            l.SetOverrideMotion(saldiri, still);
            ac.layers = layers;
            EditorUtility.SetDirty(ac);
        }

        public static string KurtSaldiri = "Sword_Attack";

        /// <summary>
        /// Kurt Şövalye (Art/Monsters/KurtSovalye.fbx, Blender'da kurt_rig.py + kurt_iskelet.py ile kaynaklanıp insan iskeleti takıldı).
        /// Humanoid: yürüyüş/saldırı/ölüm Quaternius kütüphanesinden. Atılmadan önce gerilirken sol eldeki kılıçla (aynalanmış) savurur.
        /// </summary>
        public static string KurtKur()
        {
            var fbx = $"{Monsters}/KurtSovalye.fbx";
            InsanAyarla(fbx, false, null);
            CanavarAyarla(fbx, new string[0], generic: false);
            // Koyu zırh karanlık zeminde kaybolmasın: hafif mor parıltı; pelerin tek katlı, iki yüzü de çizilsin
            foreach (var m in System.IO.Directory.GetFiles(Data + "/Materials/Canavar", "KurtSovalye_*.mat").Select(x => AssetDatabase.LoadAssetAtPath<Material>(x.Replace('\\', '/'))))
            {
                if (m == null) continue;
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(0.16f, 0.09f, 0.24f));
                m.SetColor("_BaseColor", new Color(1.25f, 1.2f, 1.3f));
                m.SetFloat("_Cull", 0f);
                m.doubleSidedGI = true;
                EditorUtility.SetDirty(m);
            }
            var av = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault();
            if (av == null || !av.isHuman || !av.isValid) throw new System.Exception("Kurt Şövalye avatarı geçersiz");
            var ac = InsanAnimatoru("KurtSovalye", Klip(Ual, "Walk_Loop"), Klip(Ual, "Death01"), Klip(Ual, KurtSaldiri), null, attackSpeed: 1.1f, runSpeed: 1.2f, attackMirror: true);
            SagKoluSabitle(ac, Klip(Ual, "Idle_Loop"));
            var prefab = InsanPrefabi("KurtSovalye", fbx, 3.8f, null, ac, EnemyKind.Knight);

            var cfg = AssetDatabase.LoadAssetAtPath<RunConfig>(Data + "/KosuAyarlari.asset");
            cfg.knightPrefab = prefab;
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            var rs = prefab.GetComponentsInChildren<Renderer>(true);
            var bb = rs[0].bounds;
            foreach (var r in rs) bb.Encapsulate(r.bounds);
            var mats = rs.SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => $"{m.name}({(m.GetTexture("_BaseMap") ? "doku" : "dokusuz")})").Distinct();
            return $"Kurt Şövalye hazır: boy {Boy(prefab):0.00}, malzemeler: {string.Join(", ", mats)}";
        }

        /// <summary>
        /// İskeletsiz Kurt Şövalye modeline iki kalça kemiği ekler: kalçanın altındaki köşeler, bulundukları tarafa göre
        /// sol/sağ kemiğe, üstü gövdeye bağlanır (yumuşak geçişli ağırlıkla, dikiş yırtılmaz). Modeli ayakların ortasına ortalar.
        /// </summary>
        static (Transform l, Transform r) KurtBacaklari(Transform root, Transform body, GameObject model)
        {
            const float HipY = 1.05f, Blend = 0.35f;
            var filters = model.GetComponentsInChildren<MeshFilter>(true);
            var feet = new List<Vector3>();
            foreach (var mf in filters)
            {
                var m = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var p = m.MultiplyPoint3x4(v);
                    if (p.y < 0.15f) feet.Add(p);
                }
            }
            // Ayakların ortasına ortala (kılıç sınır kutusunu kaydırmasın)
            var shift = new Vector3(feet.Average(p => p.x), 0f, feet.Average(p => p.z));
            model.transform.position -= shift;
            for (int i = 0; i < feet.Count; i++) feet[i] -= shift;
            float zMin = feet.Min(p => p.z) - 0.04f, zMax = feet.Max(p => p.z) + 0.1f, zc = (zMin + zMax) * 0.5f;
            float lx = feet.Where(p => p.x < 0f).DefaultIfEmpty(new Vector3(-0.4f, 0, 0)).Average(p => p.x);
            float rx = feet.Where(p => p.x >= 0f).DefaultIfEmpty(new Vector3(0.4f, 0, 0)).Average(p => p.x);

            var hipL = new GameObject("KalcaSol").transform;
            hipL.SetParent(body, false);
            hipL.localPosition = new Vector3(lx, HipY, zc);
            var hipR = new GameObject("KalcaSag").transform;
            hipR.SetParent(body, false);
            hipR.localPosition = new Vector3(rx, HipY, zc);
            var bones = new[] { body, hipL, hipR };

            var path = Data + "/Prefabs/KurtSovalye_Deri.asset";
            AssetDatabase.DeleteAsset(path);
            bool first = true;
            foreach (var mf in filters)
            {
                var src = mf.sharedMesh;
                var mesh = Object.Instantiate(src);
                mesh.name = src.name + "_deri";
                var toRoot = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var verts = mesh.vertices;
                var weights = new BoneWeight[verts.Length];
                for (int i = 0; i < verts.Length; i++)
                {
                    var p = toRoot.MultiplyPoint3x4(verts[i]);
                    float leg = Mathf.Clamp01((HipY - p.y) / Blend);
                    leg = leg * leg * (3f - 2f * leg);
                    // Bacak sütununun önü/arkası (kılıç ucu, pelerin eteği) yavaşça gövdeye kalır
                    float outZ = Mathf.Max(zMin - p.z, p.z - zMax);
                    if (outZ > 0f) leg *= Mathf.Clamp01(1f - outZ / 0.12f);
                    float side = Mathf.Clamp01(p.x / 0.2f + 0.5f);
                    float wl = leg * (1f - side), wr = leg * side, wb = 1f - leg;
                    var list = new[] { (0, wb), (1, wl), (2, wr) }.OrderByDescending(x => x.Item2).ToArray();
                    weights[i] = new BoneWeight
                    {
                        boneIndex0 = list[0].Item1, weight0 = list[0].Item2,
                        boneIndex1 = list[1].Item1, weight1 = list[1].Item2,
                        boneIndex2 = list[2].Item1, weight2 = list[2].Item2,
                    };
                }
                mesh.boneWeights = weights;
                mesh.bindposes = bones.Select(b => b.worldToLocalMatrix * mf.transform.localToWorldMatrix).ToArray();
                if (first) { AssetDatabase.CreateAsset(mesh, path); first = false; }
                else AssetDatabase.AddObjectToAsset(mesh, path);

                var go = mf.gameObject;
                var mr = go.GetComponent<MeshRenderer>();
                var mats = mr.sharedMaterials;
                Object.DestroyImmediate(mr);
                Object.DestroyImmediate(mf);
                var smr = go.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = mesh;
                smr.sharedMaterials = mats;
                smr.bones = bones;
                smr.rootBone = body;
                smr.quality = SkinQuality.Bone4;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                smr.localBounds = new Bounds(new Vector3(0f, 1.6f, 0f), new Vector3(3.2f, 3.6f, 3.2f));
            }
            AssetDatabase.SaveAssets();
            return (hipL, hipR);
        }

        static GameObject EkliPrefab(string name, string fbx, float scale, Material mat, RuntimeAnimatorController ac, EnemyKind kind,
            System.Action<GameObject> decorate, List<string> report)
        {
            var root = new GameObject(name);
            root.AddComponent<Enemy>().kind = kind;
            var model = Model(fbx, root.transform, scale, mat, ac, AnimatorCullingMode.CullCompletely);
            // Modelin içinde gelen hazır silah/kalkan parçaları
            var parts = model.GetComponentsInChildren<Renderer>(true).Select(r => r.name).ToArray();
            report.Add($"{name}: parçalar = {string.Join(", ", parts)}");
            decorate?.Invoke(model);
            AssetDatabase.SaveAssets();
            var path = $"{Data}/Prefabs/{name}.prefab";
            AssetDatabase.DeleteAsset(path);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            if (prefab.GetComponentInChildren<Animator>().runtimeAnimatorController == null) throw new System.Exception(name + ": animator boş");
            return prefab;
        }

        static void Tak(GameObject model, string fbx, Material mat, string bone, List<string> report)
        {
            var slot = model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.ToLowerInvariant() == bone)
                       ?? model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.ToLowerInvariant().Contains(bone.Replace("slot", "")));
            if (slot == null) { report.Add($"  {bone} bulunamadı"); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.SetParent(slot, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
            report.Add($"  {System.IO.Path.GetFileNameWithoutExtension(fbx)} → {slot.name}");
        }
    }
}
