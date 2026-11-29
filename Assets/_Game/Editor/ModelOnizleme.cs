using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace KulSunagi.Editor
{
    /// <summary>Düşman prefablarını oyun açmadan, ayrı bir önizleme sahnesinde yan yana çizip PNG kaydeder.</summary>
    public static class ModelOnizleme
    {
        public static string Durum = "Kos";
        public static float Zaman = 0.3f;
        public static float Yaw = 200f;

        public static string IskeletDizisi() => Ciz(Path.Combine(Path.GetTempPath(), "kul_iskeletler.png"), 2400, 900,
            "Iskelet", "IskeletHaydut", "KorHortlagi", "IskeletKalkanli", "IskeletOkcu", "IskeletBuyucu", "KemikLordu");

        public static string IkiMumya() => Ciz(Path.Combine(Path.GetTempPath(), "kul_iki.png"), 1600, 800, "Iskelet", "IskeletOkcu", "KorHortlagi");
        public static string MumyaYan() { float y = Yaw; Yaw = 270f; var s = Ciz(Path.Combine(Path.GetTempPath(), "kul_yan.png"), 1600, 800, "Iskelet", "KorHortlagi", "KemikLordu"); Yaw = y; return s; }
        public static string MumyaYakin() { var s1 = Ciz(Path.Combine(Path.GetTempPath(), "kul_m1.png"), 900, 900, "Iskelet"); float y = Yaw; Yaw = y + 180f; Ciz(Path.Combine(Path.GetTempPath(), "kul_m2.png"), 900, 900, "Iskelet"); Yaw = y; return s1; }
        public static string Yonler()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var n in new[] { "Iskelet", "IskeletOkcu", "KorHortlagi", "KemikLordu" })
            {
                var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Data/Prefabs/{n}.prefab"));
                go.transform.rotation = Quaternion.Euler(0f, Yaw, 0f);
                var a = go.GetComponentInChildren<Animator>();
                a.Rebind(); a.Play("Kos", 0, Zaman); a.Update(0f); a.Update(0.001f);
                var l = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position; var r = a.GetBoneTransform(HumanBodyBones.RightUpperLeg).position;
                var f = Vector3.Cross(r - l, Vector3.up).normalized;
                var lt = a.GetBoneTransform(HumanBodyBones.LeftToes); var lf = a.GetBoneTransform(HumanBodyBones.LeftFoot); var rt2 = a.GetBoneTransform(HumanBodyBones.RightToes); var rf = a.GetBoneTransform(HumanBodyBones.RightFoot);
                var toe = (lt && rt2) ? ((lt.position - lf.position) + (rt2.position - rf.position)) : Vector3.zero; toe.y = 0f;
                var head = a.GetBoneTransform(HumanBodyBones.Head); 
                sb.AppendLine($"{n}: parmak={toe.normalized} basIleri={head.forward} basUst={head.up}");
                sb.AppendLine($"{n}: ileri={f} modelRot={a.transform.localEulerAngles} kokRot={a.transform.GetChild(0).localEulerAngles}");
                Object.DestroyImmediate(go);
            }
            return sb.ToString();
        }

        public static string LordIkili()
        {
            var t = Path.GetTempPath();
            Yaw = 230f; Ciz(Path.Combine(t, "kul_l1.png"), 800, 900, "KemikLordu");
            Durum = "Saldiri"; Zaman = 0.4f; Ciz(Path.Combine(t, "kul_l2.png"), 800, 900, "KemikLordu");
            Zaman = 0.6f; Ciz(Path.Combine(t, "kul_l3.png"), 800, 900, "KemikLordu");
            Durum = "Kos"; Zaman = 0.3f; Yaw = 200f;
            return "ok";
        }
        public static string Kurt()
        {
            var t = Path.GetTempPath();
            Yaw = 200f; Zaman = 0.3f; Ciz(Path.Combine(t, "kul_k1.png"), 800, 900, "KurtSovalye");
            Yaw = 110f; Ciz(Path.Combine(t, "kul_k2.png"), 800, 900, "KurtSovalye");
            Yaw = 200f; Durum = "Saldiri"; Zaman = 0.45f; Ciz(Path.Combine(t, "kul_k3.png"), 800, 900, "KurtSovalye");
            Yaw = 20f; Zaman = 0.3f; Durum = "Kos"; Ciz(Path.Combine(t, "kul_k4.png"), 800, 900, "KurtSovalye");
            Yaw = 200f;
            return "ok";
        }
        public static string KurtSaldiriYan()
        {
            var t = Path.GetTempPath();
            Durum = "Saldiri";
            float[] yaws = { 250f, 70f, 340f }; float[] ts = { 0.35f, 0.55f };
            int k = 0;
            foreach (var z in ts) foreach (var yw in yaws) { Zaman = z; Yaw = yw; Ciz(Path.Combine(t, $"kul_ky{k++}.png"), 700, 800, "KurtSovalye"); }
            Durum = "Kos"; Zaman = 0.3f; Yaw = 200f;
            return "ok";
        }
        public static string KurtSaldiriSerisi()
        {
            var t = Path.GetTempPath();
            Yaw = 160f; Durum = "Saldiri";
            float[] ts = { 0.15f, 0.35f, 0.55f, 0.75f };
            for (int i = 0; i < ts.Length; i++) { Zaman = ts[i]; Ciz(Path.Combine(t, $"kul_ks{i}.png"), 700, 800, "KurtSovalye"); }
            Durum = "Kos"; Zaman = 0.3f; Yaw = 200f;
            return "ok";
        }
        public static string Lord() => Ciz(Path.Combine(Path.GetTempPath(), "kul_lord.png"), 1200, 1200, "KemikLordu");
        public static string LordSaldiri() { Durum = "Saldiri"; Zaman = 0.45f; var s = Lord(); Durum = "Kos"; Zaman = 0.3f; return s; }
        public static string Kalkanli() => Ciz(Path.Combine(Path.GetTempPath(), "kul_kalkan.png"), 1400, 1000, "IskeletKalkanli", "IskeletOkcu");

        public static string Ciz(string png, int w, int h, params string[] names)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var light = new GameObject("Isik").AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.6f;
                light.color = new Color(1f, 0.85f, 0.7f);
                light.transform.rotation = Quaternion.Euler(35f, 150f, 0f);
                SceneManager_Move(light.gameObject, scene);

                float x = 0f;
                var all = new Bounds();
                bool first = true;
                foreach (var n in names)
                {
                    var src = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Data/Prefabs/{n}.prefab");
                    if (src == null) continue;
                    var go = (GameObject)Object.Instantiate(src);
                    SceneManager_Move(go, scene);
                    foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
                    go.transform.rotation = Quaternion.Euler(0f, Yaw, 0f);
                    var anim = go.GetComponentInChildren<Animator>();
                    if (anim != null && anim.runtimeAnimatorController != null)
                    {
                        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        anim.Rebind();
                        var st = anim.HasState(0, Animator.StringToHash(Durum)) ? Durum : "Kos";
                        anim.Play(st, 0, Zaman);
                        anim.Update(0f);
                        anim.Update(0.001f);
                    }
                    var rs = go.GetComponentsInChildren<Renderer>(true);
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    go.transform.position += new Vector3(x - b.min.x, 0f, 0f);
                    b.center += new Vector3(x - b.min.x, 0f, 0f);
                    x += b.size.x + 0.6f;
                    if (first) { all = b; first = false; } else all.Encapsulate(b);
                }

                var cam = new GameObject("Kamera").AddComponent<Camera>();
                SceneManager_Move(cam.gameObject, scene);
                cam.scene = scene;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.16f, 0.15f, 0.2f);
                cam.fieldOfView = 30f;
                cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                float aspect = (float)w / h;
                float dist = Mathf.Max(all.size.y, all.size.x / aspect) * 0.5f / Mathf.Tan(15f * Mathf.Deg2Rad) * 1.15f;
                cam.transform.position = all.center + new Vector3(0f, all.size.y * 0.12f, -dist);
                cam.transform.LookAt(all.center);
                cam.nearClipPlane = 0.05f; cam.farClipPlane = dist * 3f;

                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                cam.targetTexture = rt;
                cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                RenderTexture.active = prev;
                File.WriteAllBytes(png, tex.EncodeToPNG());
                cam.targetTexture = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
                return png;
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        /// <summary>Kahraman pozları: sahnedeki oyuncunun modelleri; satır = kahraman, sütun = Idle / koşu / atış (silah kolu).</summary>
        public static float PozYaw = 35f;
        public static string KahramanPoz()
        {
            var pc = Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            var arr = new SerializedObject(pc).FindProperty("models");
            var pozlar = new (string ad, float hiz, bool atis)[] { ("Durus", 0f, false), ("Kosu", 1f, false), ("Atis", 1f, true) };
            var dir = Path.Combine(Path.GetTempPath(), "kul_poz");
            Directory.CreateDirectory(dir);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < arr.arraySize; i++)
            {
                var srcGo = (GameObject)arr.GetArrayElementAtIndex(i).objectReferenceValue;
                for (int j = 0; j < pozlar.Length; j++)
                {
                    var scene = EditorSceneManager.NewPreviewScene();
                    try
                    {
                        var light = new GameObject("Isik").AddComponent<Light>();
                        light.type = LightType.Directional; light.intensity = 1.8f;
                        light.transform.rotation = Quaternion.Euler(40f, 160f, 0f);
                        SceneManager_Move(light.gameObject, scene);
                        var go = Object.Instantiate(srcGo);
                        go.SetActive(true);
                        SceneManager_Move(go, scene);
                        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                        var (ad, hiz, atis) = pozlar[j];
                        SahneKurucu.OyuncuPozu(go.GetComponent<Animator>(), hiz, atis);
                        var sk = go.GetComponent<SilahKolu>();
                        if (sk)
                        {
                            var so2 = new SerializedObject(sk);
                            var g2 = (Transform)so2.FindProperty("grip").objectReferenceValue; var t2 = (Transform)so2.FindProperty("tip").objectReferenceValue;
                            var h2 = (Transform)so2.FindProperty("hand").objectReferenceValue;
                            sb.Append($"[{ad} el {(h2 ? h2.name : "yok")} {(g2 && g2.root == go.transform ? "klon" : "DIS")} once {(g2 && t2 ? (t2.position - g2.position).normalized.ToString("F2") : "-")} ");
                            sk.Uygula(atis ? 1f : 0f);
                            sb.Append($"sonra {(g2 && t2 ? (t2.position - g2.position).normalized.ToString("F2") : "-")}] ");
                        }
                        var cam = new GameObject("Kamera").AddComponent<Camera>();
                        SceneManager_Move(cam.gameObject, scene);
                        cam.scene = scene;
                        cam.clearFlags = CameraClearFlags.SolidColor;
                        cam.backgroundColor = new Color(0.55f, 0.6f, 0.68f);
                        cam.fieldOfView = 30f;
                        cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                        var center = new Vector3(0f, 1.4f, 0f);
                        float dist = 3.6f / Mathf.Tan(15f * Mathf.Deg2Rad) * 0.5f * 1.1f;
                        cam.transform.position = center + Quaternion.Euler(10f, PozYaw, 0f) * go.transform.forward * dist;
                        cam.transform.LookAt(center);
                        var tip = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "SilahUcu");
                        if (tip) sb.Append($"{srcGo.name}/{ad}: uç yerel {go.transform.InverseTransformPoint(tip.position)} | ");
                        var rt = new RenderTexture(500, 600, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                        cam.targetTexture = rt; cam.Render();
                        var prev = RenderTexture.active; RenderTexture.active = rt;
                        var tex = new Texture2D(500, 600, TextureFormat.RGB24, false);
                        tex.ReadPixels(new Rect(0, 0, 500, 600), 0, 0);
                        RenderTexture.active = prev;
                        File.WriteAllBytes(Path.Combine(dir, $"p{i}{j}.png"), tex.EncodeToPNG());
                        cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
                    }
                    finally { EditorSceneManager.ClosePreviewScene(scene); }
                }
            }
            return dir + " || " + sb;
        }

        static void SceneManager_Move(GameObject go, UnityEngine.SceneManagement.Scene scene) =>
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
    }
}
