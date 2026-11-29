using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>Düşük donanım için içe aktarma ayarları: düşman modellerine otomatik Mesh LOD üretir.</summary>
    public static class PerfAraclari
    {
        const string PrefabKlasoru = "Assets/_Game/Data/Prefabs";

        /// <summary>Düşman prefablarının kullandığı model dosyaları (FBX/GLB).</summary>
        static IEnumerable<string> DusmanModelleri()
        {
            var set = new HashSet<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabKlasoru }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                    if (m == null) continue;
                    var p = AssetDatabase.GetAssetPath(m);
                    if (AssetImporter.GetAtPath(p) is ModelImporter) set.Add(p);
                }
            }
            return set;
        }

        /// <summary>Düşman modellerinde Mesh LOD üretimini açar ve yeniden içe aktarır.</summary>
        public static string MeshLodAc()
        {
            var sb = new StringBuilder();
            foreach (var p in DusmanModelleri())
            {
                var mi = (ModelImporter)AssetImporter.GetAtPath(p);
                if (!mi.generateMeshLods) { mi.generateMeshLods = true; mi.SaveAndReimport(); }
            }
            return MeshLodRaporu();
        }

        /// <summary>Her düşman modelinin LOD sayısı ve her seviyenin üçgen sayısı.</summary>
        public static string MeshLodRaporu()
        {
            var sb = new StringBuilder();
            foreach (var p in DusmanModelleri())
            {
                var meshes = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>().ToArray();
                sb.Append(System.IO.Path.GetFileName(p)).Append(": ");
                foreach (var m in meshes)
                {
                    sb.Append($"{m.name}[");
                    for (int l = 0; l < m.lodCount; l++)
                    {
                        uint n = 0;
                        for (int s = 0; s < m.subMeshCount; s++) n += m.GetLod(s, l).indexCount / 3;
                        sb.Append(l == 0 ? "" : "/").Append(n);
                    }
                    sb.Append("] ");
                }
                sb.Append('\n');
            }
            sb.Append($"meshLodThreshold {QualitySettings.meshLodThreshold}, lodBias {QualitySettings.lodBias}");
            return sb.ToString();
        }
    }
}
