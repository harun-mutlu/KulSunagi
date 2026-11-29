using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>Derlemeye giren varlıkların tahmini boyutu (doku, model, ses, animasyon): en büyükler ve türe göre toplam.</summary>
    public static class BoyutRaporu
    {
        public const string Dosya = "D:/OyunGelistirme/Proje/komut/boyut_rapor.txt";

        public static string Calistir()
        {
            var kokler = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
            kokler.AddRange(Directory.GetFiles("Assets", "*", SearchOption.AllDirectories)
                .Where(p => p.Replace('\\', '/').Contains("/Resources/") && !p.EndsWith(".meta")).Select(p => p.Replace('\\', '/')));
            var bag = AssetDatabase.GetDependencies(kokler.ToArray(), true).Distinct().ToList();
            var util = typeof(EditorApplication).Assembly.GetType("UnityEditor.TextureUtil");
            var storage = util?.GetMethod("GetStorageMemorySizeLong", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var satir = new List<(string yol, string tur, long boy, string not)>();
            foreach (var p in bag)
            {
                if (p.EndsWith(".cs") || p.EndsWith(".shader") || p.EndsWith(".hlsl")) continue;
                var tip = AssetDatabase.GetMainAssetTypeAtPath(p);
                if (tip == null) continue;
                if (typeof(Texture).IsAssignableFrom(tip))
                {
                    var t = AssetDatabase.LoadAssetAtPath<Texture>(p);
                    long b = storage != null ? (long)storage.Invoke(null, new object[] { t }) : UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);
                    var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                    string not = $"{t.width}x{t.height} {t.graphicsFormat}" + (imp != null ? $" max {imp.maxTextureSize} {imp.textureCompression}" : "");
                    satir.Add((p, "doku", b, not));
                }
                else if (tip == typeof(AudioClip))
                {
                    var a = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                    var imp = AssetImporter.GetAtPath(p) as AudioImporter;
                    long b = 0; string not = "";
                    if (imp != null)
                    {
                        var s = imp.defaultSampleSettings;
                        var prop = typeof(AudioImporter).GetProperty("compSize", BindingFlags.Instance | BindingFlags.NonPublic);
                        b = prop != null ? (int)prop.GetValue(imp) : (long)(a.samples * a.channels * 2);
                        not = $"{a.length:0.0} sn {s.compressionFormat} q{s.quality:0.00} {s.loadType}";
                    }
                    satir.Add((p, "ses", b, not));
                }
                else
                {
                    long b = 0;
                    foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p))
                        if (o is Mesh || o is AnimationClip || o is TerrainData || o is ScriptableObject) b += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(o);
                    if (b > 0) satir.Add((p, tip.Name, b, ""));
                }
            }
            var sb = new StringBuilder();
            sb.AppendLine($"toplam {satir.Sum(s => s.boy) / 1048576f:0} MB, {satir.Count} varlık");
            foreach (var g in satir.GroupBy(s => s.tur).OrderByDescending(g => g.Sum(s => s.boy)))
                sb.AppendLine($"  {g.Key}: {g.Sum(s => s.boy) / 1048576f:0.0} MB ({g.Count()})");
            foreach (var g in satir.GroupBy(s => Path.GetDirectoryName(s.yol).Replace('\\', '/')).OrderByDescending(g => g.Sum(s => s.boy)).Take(15))
                sb.AppendLine($"  klasör {g.Key}: {g.Sum(s => s.boy) / 1048576f:0.0} MB");
            foreach (var s in satir.OrderByDescending(s => s.boy).Take(60))
                sb.AppendLine($"{s.boy / 1048576f,7:0.0} MB  {s.tur,-12} {s.yol}  {s.not}");
            File.WriteAllText(Dosya, sb.ToString());
            return $"rapor: {Dosya}";
        }
    }
}
