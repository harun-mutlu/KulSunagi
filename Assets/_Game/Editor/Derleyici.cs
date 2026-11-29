using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace KulSunagi.Editor
{
    /// <summary>Windows derlemesi: Build/KulSunagi.exe (Build/ git dışında). Sonuç Build/derleme.txt'ye yazılır.</summary>
    public static class Derleyici
    {
        public const string Klasor = "Build";

        public static string Derle() => Baslat(false);

        /// <summary>Geliştirici derlemesi (profiler açık): Build/Gelistirme/KulSunagi.exe.</summary>
        public static string DerleGelistirici() => Baslat(true);

        static bool gelistirici;

        static string Baslat(bool dev)
        {
            gelistirici = dev;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "play modu açık";
            Directory.CreateDirectory(Klasor);
            File.WriteAllText(Path.Combine(Klasor, "derleme.txt"), "sürüyor");
            EditorApplication.delayCall += Calistir;
            return "derleme başladı";
        }

        static void Calistir()
        {
            var opt = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = gelistirici ? Path.Combine(Klasor, "Gelistirme", "KulSunagi.exe") : Path.Combine(Klasor, "KulSunagi.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = gelistirici ? BuildOptions.Development : BuildOptions.None,
            };
            string sonuc;
            try
            {
                var r = BuildPipeline.BuildPlayer(opt);
                var s = r.summary;
                sonuc = $"{s.result} | {s.totalTime.TotalSeconds:0} sn | {s.totalSize / (1024 * 1024)} MB | hata {s.totalErrors}";
                if (s.result != BuildResult.Succeeded)
                    sonuc += "\n" + string.Join("\n", r.steps.SelectMany(st => st.messages).Where(m => m.type == UnityEngine.LogType.Error).Take(10).Select(m => m.content));
            }
            catch (System.Exception e) { sonuc = "HATA " + e.Message; }
            File.WriteAllText(Path.Combine(Klasor, "derleme.txt"), sonuc);
        }
    }
}
