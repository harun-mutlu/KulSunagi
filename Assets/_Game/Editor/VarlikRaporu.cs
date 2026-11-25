using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>Karakter FBX'lerindeki animasyon kliplerini ve kemik yapısını bir metin dosyasına yazar.</summary>
    public static class VarlikRaporu
    {
        public static void Yaz()
        {
            var sb = new StringBuilder();
            foreach (var path in new[] { "Assets/_Game/Art/Characters/Mage.fbx", "Assets/_Game/Art/Characters/Skeleton_Minion.fbx" })
            {
                sb.AppendLine("=== " + path);
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                sb.AppendLine($"rig: {importer.animationType}  scale: {importer.globalScale}  useFileScale: {importer.useFileScale}");
                var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__"));
                foreach (var c in clips) sb.AppendLine($"clip: {c.name}  len={c.length:F2}");
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) sb.AppendLine($"renderer: {r.name} ({r.GetType().Name}) aktif={r.gameObject.activeSelf}");
                var b = go.GetComponentsInChildren<Renderer>(true).Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
                sb.AppendLine($"bounds: {b.size}");
            }
            File.WriteAllText("D:/OyunGelistirme/Proje/varlik-raporu.txt", sb.ToString());
        }
    }
}
