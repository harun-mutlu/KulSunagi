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
    }
}
