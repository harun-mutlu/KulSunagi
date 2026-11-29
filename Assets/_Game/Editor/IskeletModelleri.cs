using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace KulSunagi.Editor
{
    /// <summary>
    /// Aşama 3: KayKit iskeletlerinin yerine gelen Sketchfab modelleri (Mumya Savaşçı, Kemik Lordu, İskelet Büyücü)
    /// ve Quaternius animasyon kütüphanesi. İnsan iskeletli modeller Humanoid olarak alınır; eksik animasyonlar kütüphaneden aktarılır.
    /// </summary>
    public static partial class SahneKurucu
    {
        const string Ual = Art + "/UAL1_Standard.fbx";
        const string MumyaFbx = Monsters + "/MumyaSavasci.fbx";
        const string LordFbx = Monsters + "/KemikLordu.fbx";
        const string LichFbx = Monsters + "/IskeletBuyucu.fbx";
        const string KilicFbx = Silahlar + "/RuhBekcisi.fbx";

        static readonly string[] MumyaDongu = { "Kos", "Yuru", "Kos2", "Durus", "Tetik", "Dinle" };

        /// <summary>Klip adı → kök dönüş düzeltmesi (derece), gövde ileri baksın diye (DusmanOlcum.KosuYonuEdit ile ölçüldü).</summary>
        internal static readonly Dictionary<string, float> KokDuzelt = new Dictionary<string, float> { { "Jog_Fwd_Loop", 27f } };

        /// <summary>Yalnız UAL animasyon dosyasının klip ayarlarını yeniden uygular (kök düzeltmesi değişince).</summary>
        public static string UalYenidenAl()
        {
            InsanAyarla(Ual, true, n => n.EndsWith("_Loop") || n.Contains("Idle"));
            return "UAL klipleri yeniden içe alındı";
        }

        static void InsanAyarla(string fbx, bool anim, System.Func<string, bool> loop)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = anim;
            imp.SaveAndReimport();
            if (!anim) return;
            var clips = imp.defaultClipAnimations;
            foreach (var c in clips)
            {
                string n = c.name.Contains('|') ? c.name.Substring(c.name.LastIndexOf('|') + 1) : c.name;
                c.loopTime = loop(n);
                c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
                // Gövde yönüne göre: her model (iskelet nasıl dönük olursa olsun) Animator'ın ileri yönüne bakar
                c.keepOriginalOrientation = false;
                c.keepOriginalPositionY = false;
                c.heightFromFeet = true;
                c.keepOriginalPositionXZ = false;
                // UAL koşusunda gövde (kalça ve omuz) ileri yöne göre ~27° sağa dönük kalıyor: karakter yan koşuyor görünüyordu
                if (KokDuzelt.TryGetValue(n, out var d)) c.rotationOffset = d;
            }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
        }

        /// <summary>Yeni modelleri içe aktarma ayarlarına sokar ve durumlarını raporlar (prefab üretmez).</summary>
        public static string YeniModelleriIceAl()
        {
            var r = new List<string>();
            InsanAyarla(Ual, true, n => n.EndsWith("_Loop") || n.Contains("Idle"));
            InsanAyarla(MumyaFbx, true, n => MumyaDongu.Contains(n));
            InsanAyarla(LordFbx, false, null);
            SilahAyarla(KilicFbx);
            foreach (var f in new[] { Ual, MumyaFbx, LordFbx })
            {
                var av = AssetDatabase.LoadAllAssetsAtPath(f).OfType<Avatar>().FirstOrDefault();
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(f);
                r.Add($"{Path.GetFileName(f)}: avatar={(av ? $"insan={av.isHuman} gecerli={av.isValid}" : "yok")}, boy={Boy(go):0.00}");
                if (av != null && av.isHuman)
                {
                    var hd = av.humanDescription;
                    var need = new[] { "Hips", "Spine", "Chest", "Neck", "Head", "LeftUpperArm", "LeftLowerArm", "LeftHand", "LeftUpperLeg", "LeftLowerLeg", "LeftFoot" };
                    r.Add("  " + string.Join(", ", need.Select(h => $"{h}={hd.human.FirstOrDefault(b => b.humanName == h.Replace("Upper", "Upper ").Replace("Lower", "Lower ").Replace("Left", "Left ").Replace("  ", " ").Trim()).boneName ?? hd.human.FirstOrDefault(b => b.humanName.Replace(" ", "") == h).boneName ?? "-"}")));
                }
                var clips = AssetDatabase.LoadAllAssetsAtPath(f).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
                if (clips.Length > 0) r.Add($"  klipler({clips.Length}): " + string.Join(", ", clips.Select(c => $"{c.name}:{c.length:0.0}{(c.isLooping ? "L" : "")}")));
            }
            // Lich: Generic, kendi tek animasyonu
            var limp = (ModelImporter)AssetImporter.GetAtPath(LichFbx);
            limp.animationType = ModelImporterAnimationType.Generic;
            limp.SaveAndReimport();
            var lclips = AssetDatabase.LoadAllAssetsAtPath(LichFbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
            r.Add($"IskeletBuyucu.fbx: boy={Boy(AssetDatabase.LoadAssetAtPath<GameObject>(LichFbx)):0.000}, klipler: " + string.Join(", ", lclips.Select(c => $"{c.name}:{c.length:0.0}")));
            r.Add($"RuhBekcisi.fbx: boy={Boy(AssetDatabase.LoadAssetAtPath<GameObject>(KilicFbx)):0.00}");
            foreach (var p in new[] { "Iskelet", "IskeletHaydut", "IskeletBuyucu", "KemikLordu", "KorHortlagi", "IskeletKalkanli", "IskeletOkcu" })
                r.Add($"eski {p}: boy={Boy(AssetDatabase.LoadAssetAtPath<GameObject>($"{Data}/Prefabs/{p}.prefab")):0.00}");
            return string.Join("\n", r);
        }

        // ---------- Prefablar ----------

        static AnimatorController InsanAnimatoru(string name, AnimationClip run, AnimationClip death, AnimationClip attack = null, AnimationClip spawn = null,
                                                 float attackSpeed = 1f, float runSpeed = 1f, bool attackMirror = false)
        {
            var ac = YeniAnimator(name);
            foreach (var p in new[] { "Die", "Attack", "Spawn" }) ac.AddParameter(p, AnimatorControllerParameterType.Trigger);
            var sm = ac.layers[0].stateMachine;
            var runS = sm.AddState("Kos");
            runS.motion = run;
            runS.speed = runSpeed;
            sm.defaultState = runS;
            var d = sm.AddState("Olum");
            d.motion = death;
            var t = sm.AddAnyStateTransition(d); t.hasExitTime = false; t.duration = 0.08f; t.canTransitionToSelf = false; t.AddCondition(AnimatorConditionMode.If, 0, "Die");
            if (attack != null)
            {
                var a = sm.AddState("Saldiri");
                a.motion = attack;
                a.speed = attackSpeed;
                a.mirror = attackMirror; // silah sol eldeyse sağ elli klibi aynala
                t = sm.AddAnyStateTransition(a); t.hasExitTime = false; t.duration = 0.1f; t.canTransitionToSelf = false; t.AddCondition(AnimatorConditionMode.If, 0, "Attack");
                t = a.AddTransition(runS); t.hasExitTime = true; t.exitTime = 0.9f; t.duration = 0.15f;
            }
            if (spawn != null)
            {
                var sp = sm.AddState("Dogus");
                sp.motion = spawn;
                t = sm.AddAnyStateTransition(sp); t.hasExitTime = false; t.duration = 0.05f; t.canTransitionToSelf = false; t.AddCondition(AnimatorConditionMode.If, 0, "Spawn");
                t = sp.AddTransition(runS); t.hasExitTime = true; t.exitTime = 0.95f; t.duration = 0.2f;
            }
            EditorUtility.SetDirty(ac);
            return ac;
        }

        /// <summary>Temel malzemenin renk/ışıltı ayarlı kopyası (aynı modelden türeyen düşmanlar için).</summary>
        static Material Turev(Material src, string name, Color tint, Color emission)
        {
            var path = $"{Data}/Materials/Canavar/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
            else m.CopyPropertiesFromMaterial(src);
            m.SetColor("_BaseColor", tint);
            m.EnableKeyword("_EMISSION");
            bool glow = emission.maxColorComponent > 0.004f;
            m.SetColor("_EmissionColor", glow ? emission : new Color(0.003f, 0.003f, 0.003f));
            if (glow) m.SetTexture("_EmissionMap", src.GetTexture("_BaseMap"));
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>İnsan iskeletli model prefabı: boyu <paramref name="height"/> metreye ölçeklenir, tabanı yere oturur.</summary>
        static GameObject InsanPrefabi(string name, string fbx, float height, Material mat, RuntimeAnimatorController ac, EnemyKind kind,
                                       System.Action<GameObject> decorate = null, bool boss = false)
        {
            var root = new GameObject(name);
            root.AddComponent<Enemy>().kind = kind;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.SetParent(root.transform, false);
            var anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.avatar = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().First();
            anim.runtimeAnimatorController = ac;
            anim.applyRootMotion = false;
            // Yön düzeltmesi yok: Humanoid animasyon gövdeyi zaten Animator'ın önüne hizalar
            // (eskiden ölçülüp eklenen 90° mumyaları oyunda yan koşturuyordu).
            var rs = model.GetComponentsInChildren<Renderer>(true);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            model.transform.localScale *= height / b.size.y;
            b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            model.transform.localPosition += new Vector3(-b.center.x, -b.min.y, -b.center.z);
            foreach (var r in rs)
            {
                if (mat != null) r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
                r.shadowCastingMode = ShadowCastingMode.On;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = boss;
            }
            anim.cullingMode = boss ? AnimatorCullingMode.AlwaysAnimate : AnimatorCullingMode.CullCompletely;
            decorate?.Invoke(model);
            AssetDatabase.SaveAssets();
            var path = $"{Data}/Prefabs/{name}.prefab";
            AssetDatabase.DeleteAsset(path);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            if (prefab.GetComponentInChildren<Animator>().runtimeAnimatorController == null) throw new System.Exception(name + ": animator boş");
            return prefab;
        }

        /// <summary>Silahı bir kemiğe takar; en uzun kenarı <paramref name="length"/> metre olur (kemiğin ölçeğinden bağımsız).
        /// <paramref name="pos"/> metre cinsinden, silahın ortasından kaydırma.</summary>
        static void SilahTak(GameObject model, string fbx, Material mat, string bone, float length, Vector3 pos, Vector3 euler, List<string> report)
        {
            var slot = model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.ToLowerInvariant() == bone.ToLowerInvariant());
            if (slot == null) { report.Add($"  {bone} bulunamadı"); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var rs = go.GetComponentsInChildren<Renderer>(true);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float size = Mathf.Max(b.size.x, b.size.y, b.size.z);
            var holder = new GameObject("Silah_" + Path.GetFileNameWithoutExtension(fbx)).transform;
            holder.SetParent(slot, false);
            holder.localPosition = Vector3.zero;
            holder.localRotation = Quaternion.Euler(euler);
            var ls = slot.lossyScale;
            holder.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z) * (length / size);
            go.transform.SetParent(holder, false);
            go.transform.localPosition = pos * (size / length) - b.center;
            if (mat != null) foreach (var r in rs) r.sharedMaterial = mat;
            foreach (var r in rs) r.shadowCastingMode = ShadowCastingMode.On;
            report.Add($"  {Path.GetFileNameWithoutExtension(fbx)} → {slot.name}");
        }

        public static Vector3 KilicKonum = new Vector3(0f, -1.25f, 0f), KilicAci = new Vector3(90f, 0f, 0f);
        public static Vector3 KalkanKonum = Vector3.zero, KalkanAci = new Vector3(37f, 170f, 147f);
        public static Vector3 OkKonum = Vector3.zero, OkAci = new Vector3(316f, 111f, 226f);

        /// <summary>Sadece Kemik Lordu prefabını yeniden kurar (kılıç tutuşunu denemek için).</summary>
        public static string LordKur()
        {
            var r = new List<string>();
            var cfg = AssetDatabase.LoadAssetAtPath<RunConfig>(Data + "/KosuAyarlari.asset");
            cfg.bossPrefab = InsanPrefabi("KemikLordu", LordFbx, 5.0f, null,
                InsanAnimatoru("KemikLordu", Klip(Ual, "Walk_Loop"), Klip(Ual, "Death01"), Klip(Ual, "Sword_Attack"), Klip(Ual, "Jump_Land"), attackSpeed: 0.9f), EnemyKind.Boss,
                m => SilahTak(m, KilicFbx, null, "R_wrist", 3.0f, KilicKonum, KilicAci, r), boss: true);
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            return string.Join("\n", r);
        }

        /// <summary>Yedi iskelet düşmanını yeni modellerle yeniden kurar ve koşu ayarlarına bağlar.</summary>
        public static string IskeletleriYenile()
        {
            var r = new List<string>();
            YeniModelleriIceAl();
            CanavarAyarla(MumyaFbx, MumyaDongu, generic: false);
            CanavarAyarla(LordFbx, new string[0], generic: false);
            CanavarAyarla(KilicFbx, new string[0]);
            SilahAyarla(Silahlar + "/Skeleton_Shield_Large_A.fbx");
            SilahAyarla(Silahlar + "/Skeleton_Crossbow.fbx");

            var mumya = AssetDatabase.LoadAssetAtPath<Material>($"{Data}/Materials/Canavar/MumyaSavasci_Mumya.mat");
            if (mumya == null) throw new System.Exception("Mumya malzemesi çıkmadı");
            var haydut = Turev(mumya, "MumyaHaydut", new Color(0.62f, 0.56f, 0.5f), Color.black);
            var kor = Turev(mumya, "MumyaKor", new Color(1f, 0.7f, 0.5f), new Color(1f, 0.32f, 0.05f) * 0.9f);
            var kalkan = Turev(mumya, "MumyaKalkanli", new Color(0.78f, 0.82f, 0.95f), Color.black);
            var okcu = Turev(mumya, "MumyaOkcu", new Color(0.86f, 0.9f, 0.7f), new Color(0.04f, 0.1f, 0.02f));
            var skelTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/skeleton_texture.png");
            var prop = Malzeme("IskeletEsya", Color.white, skelTex, emission: Color.black, smooth: 0.3f);

            AnimationClip M(string c) => Klip(MumyaFbx, c);
            AnimationClip U(string c) => Klip(Ual, c);

            var cfg = AssetDatabase.LoadAssetAtPath<RunConfig>(Data + "/KosuAyarlari.asset");
            cfg.enemyPrefab = InsanPrefabi("Iskelet", MumyaFbx, 2.7f, null, InsanAnimatoru("Iskelet", M("Kos"), M("Olum")), EnemyKind.Minion);
            cfg.roguePrefab = InsanPrefabi("IskeletHaydut", MumyaFbx, 2.6f, haydut, InsanAnimatoru("IskeletHaydut", M("Kos2"), M("Olum")), EnemyKind.Rogue);
            cfg.exploderPrefab = InsanPrefabi("KorHortlagi", MumyaFbx, 2.8f, kor, InsanAnimatoru("KorHortlagi", U("Sprint_Loop"), M("Olum")), EnemyKind.Exploder);
            cfg.shieldPrefab = InsanPrefabi("IskeletKalkanli", MumyaFbx, 3.15f, kalkan,
                InsanAnimatoru("IskeletKalkanli", M("Yuru"), M("Olum"), U("Punch_Cross"), U("Jump_Land")), EnemyKind.ShieldBearer,
                m => SilahTak(m, Silahlar + "/Skeleton_Shield_Large_A.fbx", prop, "LeftHand", 1.45f, KalkanKonum, KalkanAci, r));
            cfg.archerPrefab = InsanPrefabi("IskeletOkcu", MumyaFbx, 2.65f, okcu,
                InsanAnimatoru("IskeletOkcu", M("Kos"), M("Olum"), U("Pistol_Shoot"), U("Jump_Land")), EnemyKind.Archer,
                m => SilahTak(m, Silahlar + "/Skeleton_Crossbow.fbx", prop, "RightHand", 1.1f, OkKonum, OkAci, r));
            cfg.bossPrefab = InsanPrefabi("KemikLordu", LordFbx, 5.0f, null,
                InsanAnimatoru("KemikLordu", U("Walk_Loop"), U("Death01"), U("Sword_Attack"), U("Jump_Land"), attackSpeed: 0.9f), EnemyKind.Boss,
                m => SilahTak(m, KilicFbx, null, "R_wrist", 3.0f, KilicKonum, KilicAci, r), boss: true);
            cfg.magePrefab = CanavarPrefabi("IskeletBuyucu", 3.2f, EnemyKind.Mage, run: "Take 001", attack: null, death: null,
                loops: new[] { "Take 001" }, flying: true);
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            foreach (var p in new[] { cfg.enemyPrefab, cfg.roguePrefab, cfg.exploderPrefab, cfg.shieldPrefab, cfg.archerPrefab, cfg.bossPrefab, cfg.magePrefab })
                r.Add($"{p.name}: boy={Boy(p):0.00}");
            return string.Join("\n", r);
        }

        /// <summary>Prefab/modelin dünya boyutundaki yüksekliği (sahneye geçici koyup ölçer).</summary>
        static float Boy(GameObject src)
        {
            if (src == null) return -1f;
            var go = Object.Instantiate(src);
            var rs = go.GetComponentsInChildren<Renderer>(true);
            float h = 0f;
            if (rs.Length > 0)
            {
                var b = rs[0].bounds;
                foreach (var x in rs) b.Encapsulate(x.bounds);
                h = b.size.y;
            }
            Object.DestroyImmediate(go);
            return h;
        }
    }
}
