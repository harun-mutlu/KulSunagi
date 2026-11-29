using System.Linq;
using System.Text;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>Play modunda canlı düşmanları ölçer: türe göre ekrandaki boy ve gövdenin gidiş yönünden sapması.</summary>
    public static class DusmanOlcum
    {
        /// <summary>Eski KayKit iskeletlerinin (Skeleton_*.fbx × eski ölçek) metre cinsinden boyu.</summary>
        public static string EskiBoylar()
        {
            var sb = new StringBuilder();
            foreach (var (f, s) in new[] { ("Skeleton_Minion", 0.9f), ("Skeleton_Rogue", 0.85f), ("Skeleton_Mage", 0.95f), ("Skeleton_Warrior", 1f) })
            {
                var go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Art/Characters/{f}.fbx");
                if (go == null) { sb.Append($"{f} yok | "); continue; }
                var i = Object.Instantiate(go);
                var rs = i.GetComponentsInChildren<Renderer>();
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                sb.Append($"{f}: {b.size.y * s:0.00} m | ");
                Object.DestroyImmediate(i);
            }
            return sb.ToString();
        }

        /// <summary>Editörde prefab modelinin yön ölçümleri: kayıtlı düzeltme, bacak çapraz yönü, insan gövdesi yönü.</summary>
        public static string YonTeshis()
        {
            var sb = new StringBuilder();
            foreach (var n in new[] { "Iskelet", "IskeletHaydut", "KorHortlagi", "IskeletKalkanli", "IskeletOkcu", "KemikLordu", "KurtSovalye" })
            {
                var pf = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Prefabs/Enemies/{n}.prefab")
                         ?? UnityEditor.AssetDatabase.FindAssets($"{n} t:Prefab").Select(g => UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(UnityEditor.AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(g => g.name == n);
                if (pf == null) { sb.Append($"{n} yok | "); continue; }
                var i = Object.Instantiate(pf);
                i.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var a = i.GetComponentInChildren<Animator>();
                float kayit = a.transform.localEulerAngles.y;
                a.Rebind(); a.Play("Kos", 0, 0.3f); a.Update(0f); a.Update(0.001f);
                var l = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position;
                var r = a.GetBoneTransform(HumanBodyBones.RightUpperLeg).position;
                var bacak = Vector3.Cross(r - l, Vector3.up);
                var govde = a.bodyRotation * Vector3.forward;
                var hips = a.GetBoneTransform(HumanBodyBones.Hips).forward;
                sb.Append($"{n}: kök {a.applyRootMotion} sonra {a.transform.localEulerAngles.y:0}, kayıt {kayit:0}, bacak {Vector3.SignedAngle(Vector3.forward, new Vector3(bacak.x, 0, bacak.z), Vector3.up):0}, gövde {Vector3.SignedAngle(Vector3.forward, new Vector3(govde.x, 0, govde.z), Vector3.up):0} | ");
                Object.DestroyImmediate(i);
            }
            return sb.ToString();
        }

        /// <summary>Editörde: UAL Jog_Fwd_Loop klibini her kahramana ve mumyaya uygulayıp döngü boyunca kalça ve göğüs yönünü (köke göre) ölçer.</summary>
        public static string KlipYonTeshis()
        {
            var clip = UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/_Game/Art/Characters/UAL1_Standard.fbx").OfType<AnimationClip>().First(c => c.name.EndsWith("Jog_Fwd_Loop"));
            var sb = new StringBuilder();
            foreach (var fbx in new[] { "Kahraman_Buyucu", "Kahraman_Sovalye", "Kahraman_Barbar", "Kahraman_Haydut", "UAL1_Standard" })
            {
                var go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Art/Characters/{fbx}.fbx");
                if (go == null) { sb.Append(fbx + " yok | "); continue; }
                var i = Object.Instantiate(go);
                var a = i.GetComponent<Animator>() ?? i.AddComponent<Animator>();
                a.avatar = UnityEditor.AssetDatabase.LoadAllAssetsAtPath($"Assets/_Game/Art/Characters/{fbx}.fbx").OfType<Avatar>().FirstOrDefault();
                float k = 0, g = 0, kMin = 999, kMax = -999; int n = 0;
                for (float t = 0; t < clip.length; t += clip.length / 12f)
                {
                    clip.SampleAnimation(i, t);
                    float A(HumanBodyBones l, HumanBodyBones r)
                    {
                        var v = Vector3.Cross(a.GetBoneTransform(r).position - a.GetBoneTransform(l).position, Vector3.up); v.y = 0;
                        return Vector3.SignedAngle(Vector3.forward, v, Vector3.up);
                    }
                    float kk = A(HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg);
                    k += kk; g += A(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm); n++;
                    kMin = Mathf.Min(kMin, kk); kMax = Mathf.Max(kMax, kk);
                }
                var foot = a.GetBoneTransform(HumanBodyBones.LeftFoot);
                sb.Append($"{fbx}: kalça ort {k / n:0}° ({kMin:0}..{kMax:0}), göğüs ort {g / n:0}° | ");
                Object.DestroyImmediate(i);
            }
            return sb.ToString();
        }

        /// <summary>Editörde: saldırı kliplerinde hangi elin ne kadar oynadığı (kalçaya göre en büyük yer değiştirme) ve en öne uzanış.</summary>
        public static string KlipElTeshis()
        {
            const string fbx = "Assets/_Game/Art/Characters/UAL1_Standard.fbx";
            var sb = new StringBuilder();
            var go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            foreach (var ad in new[] { "Sword_Attack", "Pistol_Shoot", "Spell_Simple_Shoot", "Punch_Jab", "Punch_Cross" })
            {
                var clip = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().FirstOrDefault(c => c.name.EndsWith(ad));
                if (clip == null) { sb.Append(ad + " yok | "); continue; }
                var i = Object.Instantiate(go);
                var a = i.GetComponent<Animator>() ?? i.AddComponent<Animator>();
                a.avatar = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault();
                Vector3 Rel(HumanBodyBones b) => a.GetBoneTransform(b).position - a.GetBoneTransform(HumanBodyBones.Hips).position;
                clip.SampleAnimation(i, 0f);
                Vector3 l0 = Rel(HumanBodyBones.LeftHand), r0 = Rel(HumanBodyBones.RightHand);
                float lm = 0, rm = 0, lf = -9, rf = -9, govde = 0;
                for (float t = 0; t <= clip.length; t += clip.length / 20f)
                {
                    clip.SampleAnimation(i, t);
                    lm = Mathf.Max(lm, (Rel(HumanBodyBones.LeftHand) - l0).magnitude); rm = Mathf.Max(rm, (Rel(HumanBodyBones.RightHand) - r0).magnitude);
                    lf = Mathf.Max(lf, Rel(HumanBodyBones.LeftHand).z); rf = Mathf.Max(rf, Rel(HumanBodyBones.RightHand).z);
                    var c = Vector3.Cross(a.GetBoneTransform(HumanBodyBones.RightUpperArm).position - a.GetBoneTransform(HumanBodyBones.LeftUpperArm).position, Vector3.up);
                    govde = Mathf.Max(govde, Mathf.Abs(Vector3.SignedAngle(Vector3.forward, new Vector3(c.x, 0, c.z), Vector3.up)));
                }
                sb.Append($"{ad} ({clip.length:0.00} sn): sol el {lm:0.00} m (öne {lf:0.00}), sağ el {rm:0.00} m (öne {rf:0.00}), göğüs dönüşü en çok {govde:0}° | ");
                Object.DestroyImmediate(i);
            }
            return sb.ToString();
        }

        static int kahramanSira = -1;

        /// <summary>Play modunda sıradaki kahramanı açar; boyunu, ölçeğini, gövde sapmasını ve animasyon durumunu döndürür.</summary>
        public static string KahramanSiradaki()
        {
            var pc = Object.FindFirstObjectByType<PlayerController>();
            if (!Application.isPlaying || pc == null) return "Play modunda değil.";
            kahramanSira = (kahramanSira + 1) % 4;
            pc.SetCharacter((CharacterId)kahramanSira);
            return KahramanOlc();
        }

        static float eskiHiz = 1f;
        /// <summary>Oyunu dondurur / eski hızına döndürür (yakın görüntü için).</summary>
        public static string Dondur()
        {
            if (!Application.isPlaying) return "Play modunda değil.";
            if (Time.timeScale > 0f) { eskiHiz = Time.timeScale; Time.timeScale = 0f; return "donduruldu"; }
            Time.timeScale = eskiHiz; return "sürüyor x" + eskiHiz;
        }

        static string Yakin(float ek)
        {
            var pc = Object.FindFirstObjectByType<PlayerController>();
            if (!Application.isPlaying || pc == null || FollowCamera.Instance == null) return "Play modunda değil.";
            var an = pc.GetComponentsInChildren<Animator>().FirstOrDefault(a => a.gameObject.activeInHierarchy);
            float yaw = (an != null ? an.transform.eulerAngles.y : pc.transform.eulerAngles.y) + ek;
            FollowCamera.Instance.SetView(yaw, 12f, 6f);
            return FollowCamera.Instance.Describe();
        }
        public static string KahramanYakinOn() => Yakin(180f);
        public static string KahramanYakinYan() => Yakin(90f);
        public static string KahramanYakinArka() => Yakin(0f);

        static string yonRapor = "henüz yok";
        /// <summary>~2 sn boyunca her kare: kalça (bacak çizgisi) ve göğüs (omuz çizgisi) yönünün gidiş yönünden sapması, üst katmanın durumu.</summary>
        public static string KahramanYonOlc()
        {
            var pc = Object.FindFirstObjectByType<PlayerController>();
            if (!Application.isPlaying || pc == null) return "Play modunda değil.";
            var an = pc.GetComponentsInChildren<Animator>().FirstOrDefault(a => a.gameObject.activeInHierarchy);
            int n = 0, cast = 0; float kalca = 0, gogus = 0, kalcaCast = 0, gogusCast = 0, maxG = 0;
            float Aci(HumanBodyBones l, HumanBodyBones r)
            {
                var v = Vector3.Cross(an.GetBoneTransform(r).position - an.GetBoneTransform(l).position, Vector3.up); v.y = 0;
                return Vector3.SignedAngle(pc.transform.forward, v, Vector3.up);
            }
            var son = pc.transform.position; int hk = 0; float hKalca = 0, hGovde = 0, hYerel = 0, hAbs = 0;
            void Tick()
            {
                if (!Application.isPlaying || n >= 120)
                {
                    UnityEditor.EditorApplication.update -= Tick;
                    yonRapor = $"{an.name} kare {n}: kalça ort {kalca / Mathf.Max(1, n - cast):0}°, göğüs ort {gogus / Mathf.Max(1, n - cast):0}° (büyüsüz) | büyü kareleri {cast}: kalça {kalcaCast / Mathf.Max(1, cast):0}°, göğüs {gogusCast / Mathf.Max(1, cast):0}° | en büyük göğüs {maxG:0}°"
                             + $" || hareketli kare {hk}: gidişe göre kalça (işaretli) {hKalca / Mathf.Max(1, hk):0}°, |kalça| {hAbs / Mathf.Max(1, hk):0}°, kök {hGovde / Mathf.Max(1, hk):0}°, model yerel yaw {hYerel / Mathf.Max(1, hk):0}°";
                    return;
                }
                n++;
                var p = pc.transform.position; var vel = p - son; vel.y = 0; son = p;
                if (vel.magnitude > 0.02f)
                {
                    hk++;
                    var v = Vector3.Cross(an.GetBoneTransform(HumanBodyBones.RightUpperLeg).position - an.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position, Vector3.up); v.y = 0;
                    float a = Vector3.SignedAngle(vel, v, Vector3.up);
                    hKalca += a; hAbs += Mathf.Abs(a);
                    hGovde += Mathf.Abs(Vector3.SignedAngle(vel, pc.transform.forward, Vector3.up));
                    hYerel += Mathf.DeltaAngle(0, an.transform.localEulerAngles.y);
                }
                float k = Aci(HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg), g = Aci(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm);
                bool c = an.layerCount > 1 && !an.GetCurrentAnimatorStateInfo(1).IsName("Bos");
                if (c) { cast++; kalcaCast += Mathf.Abs(k); gogusCast += Mathf.Abs(g); } else { kalca += Mathf.Abs(k); gogus += Mathf.Abs(g); }
                if (Mathf.Abs(g) > maxG) maxG = Mathf.Abs(g);
            }
            UnityEditor.EditorApplication.update += Tick;
            return "ölçülüyor";
        }
        public static string KahramanYonRapor() => yonRapor;

        /// <summary>
        /// Edit modu: sahnedeki oyuncunun her kahramanı, oyuncu animatörüyle koşu döngüsünde (12 an) ve atışta;
        /// kalça (bacak çizgisi) ve omuz çizgisinin modelin önüne göre işaretli sapması. Düz koşuda ortalama ~0 olmalı.
        /// </summary>
        public static string KosuYonuEdit()
        {
            var pc = Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            var arr = new UnityEditor.SerializedObject(pc).FindProperty("models");
            var sb = new StringBuilder();
            for (int i = 0; i < arr.arraySize; i++)
            {
                var go = Object.Instantiate((GameObject)arr.GetArrayElementAtIndex(i).objectReferenceValue);
                try
                {
                    go.SetActive(true);
                    go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    var a = go.GetComponent<Animator>();
                    float Aci(HumanBodyBones l, HumanBodyBones r)
                    {
                        var v = Vector3.Cross(a.GetBoneTransform(r).position - a.GetBoneTransform(l).position, Vector3.up); v.y = 0;
                        return Vector3.SignedAngle(go.transform.forward, v, Vector3.up);
                    }
                    float sk = 0, sg = 0, mk = 0, mg = 0;
                    for (int k = 0; k < 12; k++)
                    {
                        a.Rebind(); a.SetFloat("Speed", 1f); a.SetBool("Grounded", true);
                        a.Play("Hareket", 0, k / 12f); a.Update(0f); a.Update(0.001f);
                        float h = Aci(HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg), g = Aci(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm);
                        sk += h; sg += g; mk = Mathf.Max(mk, Mathf.Abs(h)); mg = Mathf.Max(mg, Mathf.Abs(g));
                    }
                    SahneKurucu.OyuncuPozu(a, 1f, true);
                    float ck = Aci(HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg), cg = Aci(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm);
                    sb.Append($"{go.name.Replace("(Clone)", "")}: koşu kalça ort {sk / 12:0}° (en {mk:0}°), omuz ort {sg / 12:0}° (en {mg:0}°) | atış kalça {ck:0}° omuz {cg:0}° || ");
                }
                finally { Object.DestroyImmediate(go); }
            }
            return sb.ToString();
        }

        /// <summary>
        /// Prefabın koşu durumunun doğal ilerleme hızı (m/sn): yere yakın kemiklerin bir döngüde öne-arkaya süpürdüğü mesafe / basış süresi.
        /// Oyundaki hızdan çok düşükse hayvan kayarak ilerliyor görünür.
        /// </summary>
        public static string AdimHizi()
        {
            var sb = new StringBuilder();
            foreach (var n in new[] { "RuhAyisi", "Akrep", "Orumcek", "KulTazisi", "KurtSovalye", "Iskelet", "KemikLordu" })
            {
                var src = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Data/Prefabs/{n}.prefab");
                if (src == null) { sb.Append($"{n}: yok || "); continue; }
                var go = Object.Instantiate(src);
                try
                {
                    go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    var a = go.GetComponentInChildren<Animator>();
                    var st = a.runtimeAnimatorController.animationClips;
                    a.Rebind(); a.Play("Kos", 0, 0f); a.Update(0f);
                    var info = a.GetCurrentAnimatorStateInfo(0);
                    var ctl = (UnityEditor.Animations.AnimatorController)a.runtimeAnimatorController;
                    var clip = (AnimationClip)ctl.layers[0].stateMachine.states.First(x => x.state.name == "Kos").state.motion;
                    float len = clip.length / Mathf.Max(0.01f, ctl.layers[0].stateMachine.states.First(x => x.state.name == "Kos").state.speed);
                    var ts = go.GetComponentsInChildren<Transform>();
                    var min = new float[ts.Length]; var max = new float[ts.Length]; var lowY = new float[ts.Length];
                    for (int i = 0; i < ts.Length; i++) { min[i] = 1e9f; max[i] = -1e9f; lowY[i] = 1e9f; }
                    for (int k = 0; k < 40; k++)
                    {
                        clip.SampleAnimation(a.gameObject, len * k / 40f);
                        for (int i = 0; i < ts.Length; i++)
                        {
                            var p = ts[i].position;
                            min[i] = Mathf.Min(min[i], p.z); max[i] = Mathf.Max(max[i], p.z); lowY[i] = Mathf.Min(lowY[i], p.y);
                        }
                    }
                    float gMin = lowY.Min(), gMax = ts.Max(t => t.position.y), hgt = gMax - gMin;
                    var b = new Bounds(Vector3.zero, new Vector3(1, hgt, 1));
                    float best = 0; string bn = "";
                    for (int i = 0; i < ts.Length; i++)
                        if (lowY[i] < gMin + hgt * 0.15f && max[i] - min[i] > best) { best = max[i] - min[i]; bn = ts[i].name; }
                    float v = best / (0.55f * len);
                    var k2 = go.GetComponent<Enemy>();
                    sb.Append($"{n}: döngü {len:0.00} sn, adım {best:0.00} m ({bn}), doğal hız ~{v:0.0} m/sn, klip {clip.name}, boy {b.size.y:0.0} || ");
                }
                finally { Object.DestroyImmediate(go); }
            }
            return sb.ToString();
        }

        public static string KahramanOlc()
        {
            var pc = Object.FindFirstObjectByType<PlayerController>();
            if (!Application.isPlaying || pc == null) return "Play modunda değil.";
            var an = pc.GetComponentsInChildren<Animator>().FirstOrDefault(a => a.gameObject.activeInHierarchy);
            if (an == null) return "aktif model yok";
            var rs = an.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var f = an.bodyRotation * Vector3.forward; f.y = 0f;
            var st = an.GetCurrentAnimatorStateInfo(0);
            var clip = an.GetCurrentAnimatorClipInfo(0).Select(c => c.clip.name).FirstOrDefault();
            return $"{an.name}: boy {b.size.y:0.00}, taban {b.min.y - pc.transform.position.y:0.00}, ölçek {an.transform.localScale.y:0.000}, "
                   + $"gövde sapması {Vector3.SignedAngle(pc.transform.forward, f, Vector3.up):0}°, insan {an.isHuman}, klip {clip}";
        }

        public static string Olc()
        {
            if (!Application.isPlaying || EnemyManager.Instance == null) return "Play modunda değil.";
            var sb = new StringBuilder();
            foreach (var g in EnemyManager.Instance.Active.GroupBy(e => e.name.Replace("(Clone)", "")))
            {
                float h = 0f, yaw = 0f; int n = 0, hum = 0;
                foreach (var e in g)
                {
                    var rs = e.GetComponentsInChildren<Renderer>();
                    if (rs.Length == 0) continue;
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    h += b.size.y; n++;
                    var an = e.GetComponentInChildren<Animator>();
                    if (an != null && an.isHuman)
                    {
                        var f = an.bodyRotation * Vector3.forward; f.y = 0f;
                        yaw += Mathf.Abs(Vector3.SignedAngle(e.transform.forward, f, Vector3.up)); hum++;
                    }
                }
                if (n == 0) continue;
                sb.Append($"{g.Key} x{n}: boy {h / n:0.00}, ölçek {g.First().transform.localScale.y:0.00}");
                if (hum > 0) sb.Append($", gövde sapması {yaw / hum:0}°");
                sb.Append(" | ");
            }
            return sb.Length == 0 ? "düşman yok" : sb.ToString();
        }

        /// <summary>Her düşman prefabının renderer sayısı, üçgeni, kemik sayısı ve malzeme sayısı.</summary>
        public static string UcgenRaporu()
        {
            var sb = new StringBuilder();
            foreach (var path in UnityEditor.AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Data/Prefabs" }).Select(UnityEditor.AssetDatabase.GUIDToAssetPath))
            {
                var go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                int tris = 0, skins = 0, meshes = 0, bones = 0, mats = 0, shadow = 0;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    Mesh m = r is SkinnedMeshRenderer smr ? smr.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                    if (m == null) continue;
                    tris += m.triangles.Length / 3;
                    if (r is SkinnedMeshRenderer sk) { skins++; bones = Mathf.Max(bones, sk.bones.Length); } else meshes++;
                    mats += r.sharedMaterials.Length;
                    if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) shadow++;
                }
                sb.Append($"{System.IO.Path.GetFileNameWithoutExtension(path)}: üçgen {tris}, deri {skins}, mesh {meshes}, kemik {bones}, malzeme {mats}, gölge {shadow}\n");
            }
            return sb.ToString();
        }
    }
}
