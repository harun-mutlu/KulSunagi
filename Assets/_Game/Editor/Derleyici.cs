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

        /// <summary>Installer için sıkıştırmasız derleme: Build/Paket. Installer LZMA2 ile sıkıştırır; LZ4 verisi yeniden sıkışmaz.</summary>
        public static string DerlePaket() { paket = true; return Baslat(false); }

        static bool gelistirici, paket;

        static string Baslat(bool dev)
        {
            gelistirici = dev;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "play modu açık";
            Directory.CreateDirectory(Klasor);
            File.WriteAllText(Path.Combine(Klasor, "derleme.txt"), "sürüyor");
            EditorApplication.delayCall += Calistir;
            return "derleme başladı";
        }

        /// <summary>Sürümün tek kaynağı proje kökündeki Surum.txt: oyunun Application.version'ı, installer adı ve GitHub etiketi buradan.</summary>
        public const string SurumDosyasi = "Surum.txt";

        static void Calistir()
        {
            if (File.Exists(SurumDosyasi))
            {
                string surum = File.ReadAllText(SurumDosyasi).Trim();
                if (PlayerSettings.bundleVersion != surum) { PlayerSettings.bundleVersion = surum; AssetDatabase.SaveAssets(); }
            }
            string kucult = BoyutKucult.Uygula();
            var opt = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = gelistirici ? Path.Combine(Klasor, "Gelistirme", "KulSunagi.exe")
                    : paket ? Path.Combine(Klasor, "Paket", "KulSunagi.exe") : Path.Combine(Klasor, "KulSunagi.exe"),
                target = BuildTarget.StandaloneWindows64,
                // LZ4HC: diskte küçük, açılışta hızlı açılır
                options = gelistirici ? BuildOptions.Development : paket ? BuildOptions.None : BuildOptions.CompressWithLz4HC,
            };
            paket = false;
            string sonuc;
            try
            {
                var r = BuildPipeline.BuildPlayer(opt);
                var s = r.summary;
                sonuc = $"{s.result} | sürüm {PlayerSettings.bundleVersion} | anahtar {(File.Exists("Assets/_Game/Resources/GuncellemeAnahtari.txt") ? "var" : "YOK")} | {s.totalTime.TotalSeconds:0} sn | {s.totalSize / (1024 * 1024)} MB | diskte {DiskMb(Path.GetDirectoryName(opt.locationPathName))} MB | hata {s.totalErrors} | {kucult}";
                if (s.result != BuildResult.Succeeded)
                    sonuc += "\n" + string.Join("\n", r.steps.SelectMany(st => st.messages).Where(m => m.type == UnityEngine.LogType.Error).Take(10).Select(m => m.content));
            }
            catch (System.Exception e) { sonuc = "HATA " + e.Message; }
            File.WriteAllText(Path.Combine(Klasor, "derleme.txt"), sonuc);
        }

        /// <summary>Oyuncuya gidecek klasörün diskteki boyu (geliştirici derlemesi, profil ve DoNotShip hariç).</summary>
        static long DiskMb(string klasor)
        {
            long b = 0;
            foreach (var f in Directory.GetFiles(klasor, "*", SearchOption.AllDirectories))
            {
                var p = f.Replace(Path.DirectorySeparatorChar, '/');
                if (p.Contains("/Gelistirme/") || p.Contains("DoNotShip") || p.EndsWith(".raw") || p.EndsWith(".txt")) continue;
                b += new FileInfo(f).Length;
            }
            return b / (1024 * 1024);
        }
    }
}
