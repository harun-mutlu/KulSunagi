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
            var prefab = CanavarPrefabi("KulEjderhasi", 9f, EnemyKind.Dragon, run: "Qishilong_walk", attack: "Qishilong_attack01", death: "Qishilong_die",
                loops: new[] { "Qishilong_walk", "Qishilong_stand", "Qishilong_fly2" });
            // Boss her zaman canlı oynasın (kamera dışında donmasın)
            var path = AssetDatabase.GetAssetPath(prefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            foreach (var a in root.GetComponentsInChildren<Animator>(true)) a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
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

        /// <summary>Kurt Şövalye (Art/Monsters/KurtSovalye.fbx): iskeleti yok, kodla canlanır (ProceduralAnim.Knight), ölünce devrilir.</summary>
        /// <summary>Model -x yönüne bakıyor (ayaklar z ekseninde yan yana); düşmanlar +z'ye döndüğü için 90° çevrilir.</summary>
        public static string KurtKur(float yaw = 90f)
        {
            var fbx = $"{Monsters}/KurtSovalye.fbx";
            CanavarAyarla(fbx, new string[0]);
            // Koyu zırh karanlık zeminde kaybolmasın: hafif mor parıltı
            foreach (var m in System.IO.Directory.GetFiles(Data + "/Materials/Canavar", "KurtSovalye_*.mat").Select(x => AssetDatabase.LoadAssetAtPath<Material>(x.Replace('\\', '/'))))
            {
                if (m == null) continue;
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(0.16f, 0.09f, 0.24f));
                m.SetColor("_BaseColor", new Color(1.25f, 1.2f, 1.3f));
                // Pelerin tek katlı: arkadan bakınca delik deşik görünmesin
                m.SetFloat("_Cull", 0f);
                m.doubleSidedGI = true;
                EditorUtility.SetDirty(m);
            }
            var root = new GameObject("KurtSovalye");
            var enemy = root.AddComponent<Enemy>();
            enemy.kind = EnemyKind.Knight;
            enemy.hasDeathAnim = false;
            var body = new GameObject("Govde").transform;
            body.SetParent(root.transform, false);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.SetParent(body, false);
            model.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            foreach (var a in model.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);

            var renderers = model.GetComponentsInChildren<Renderer>(true);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            // Boyu 3 m olsun (yüksekliğe göre; kılıç/pelerin genişliği ölçeği bozmasın)
            if (b.size.y > 0.0001f) model.transform.localScale *= 3.0f / b.size.y;
            b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            model.transform.localPosition += new Vector3(-b.center.x, -b.min.y, -b.center.z);
            foreach (var r in renderers) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var hips = KurtBacaklari(root.transform, body, model);

            var pa = root.AddComponent<ProceduralAnim>();
            pa.mode = ProceduralAnim.Mode.Knight;
            pa.body = body;
            pa.hopSpeed = 6f;
            pa.legLeft = hips.l;
            pa.legRight = hips.r;

            AssetDatabase.SaveAssets();
            var path = $"{Data}/Prefabs/KurtSovalye.prefab";
            AssetDatabase.DeleteAsset(path);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);

            var cfg = AssetDatabase.LoadAssetAtPath<RunConfig>(Data + "/KosuAyarlari.asset");
            cfg.knightPrefab = prefab;
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            var rs = prefab.GetComponentsInChildren<Renderer>(true);
            var bb = rs[0].bounds;
            foreach (var r in rs) bb.Encapsulate(r.bounds);
            var mats = rs.SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => $"{m.name}({(m.GetTexture("_BaseMap") ? "doku" : "dokusuz")})").Distinct();
            return $"Kurt Şövalye hazır: boyut {bb.size}, parça {rs.Length}, malzemeler: {string.Join(", ", mats)}";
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
