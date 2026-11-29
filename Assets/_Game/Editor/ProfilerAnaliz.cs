using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor.Profiling;
using UnityEditorInternal;

namespace KulSunagi.Editor
{
    /// <summary>Play modunda profiler kaydını açar ve son karelerin ana iş parçacığı dökümünü verir.</summary>
    public static class ProfilerAnaliz
    {
        public static string Baslat()
        {
            ProfilerDriver.ClearAllFrames();
            ProfilerDriver.profileEditor = false;
            ProfilerDriver.enabled = true;
            return "profiler kayıtta";
        }

        /// <summary>Derlemeden kaydedilmiş .raw profilini yükler; ardından Rapor/RaporRender son 120 kareyi verir.</summary>
        public static string Yukle(string yol)
        {
            ProfilerDriver.enabled = false;
            bool ok = ProfilerDriver.LoadProfile(yol, false);
            return ok ? $"yüklendi, kare {ProfilerDriver.firstFrameIndex}-{ProfilerDriver.lastFrameIndex}" : "yüklenemedi";
        }

        /// <summary>Thread listesi (yüklenen profilde iş parçacığı numaraları için).</summary>
        public static string Threadler()
        {
            int f = ProfilerDriver.lastFrameIndex;
            var sb = new StringBuilder();
            for (int t = 0; t < 64; t++)
            {
                using var v = ProfilerDriver.GetHierarchyFrameDataView(f, t, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnTotalTime, false);
                if (v == null || !v.valid) break;
                sb.Append($"{t}:{v.threadGroupName}/{v.threadName} ");
            }
            return sb.ToString();
        }

        public static string YukleDerleme() => Yukle("D:/OyunGelistirme/Proje/KulSunagi/Build/profil.raw");
        public static string RaporDerin() => RaporYaz(120, 9, 0.08f, 0);
        public static string RaporRenderDerin() => RaporYaz(120, 8, 0.08f, 1);

        public static string Durdur() { ProfilerDriver.enabled = false; return "profiler durdu"; }

        /// <summary>Son 'kare' karenin ortalaması: derinlik 5'e kadar, 0,15 ms üstündeki kalemler.</summary>
        public static string Rapor() => RaporYaz(120, 6, 0.15f, 0);

        /// <summary>Render iş parçacığı (thread 1).</summary>
        public static string RaporRender() => RaporYaz(120, 5, 0.15f, 1);

        static string RaporYaz(int kare, int derinlik, float esik, int thread)
        {
            int last = ProfilerDriver.lastFrameIndex;
            int first = System.Math.Max(ProfilerDriver.firstFrameIndex, last - kare + 1);
            if (last < 0) return "kare yok";
            var top = new Dictionary<string, float>();
            var order = new List<string>();
            int n = 0;
            for (int f = first; f <= last; f++)
            {
                using var v = ProfilerDriver.GetHierarchyFrameDataView(f, thread, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                    HierarchyFrameDataView.columnTotalTime, false);
                if (v == null || !v.valid) continue;
                n++;
                Gez(v, v.GetRootItemID(), "", 0, derinlik, top, order);
            }
            if (n == 0) return "geçerli kare yok";
            var sb = new StringBuilder($"{n} kare ortalaması (thread {thread}):\n");
            foreach (var k in order)
            {
                float ms = top[k] / n;
                if (ms < esik) continue;
                int d = k.Count(c => c == '/');
                sb.Append(new string(' ', d * 2)).Append(k.Substring(k.LastIndexOf('/') + 1)).Append($" {ms:0.00}\n");
            }
            return sb.ToString();
        }

        static void Gez(HierarchyFrameDataView v, int id, string path, int d, int max, Dictionary<string, float> top, List<string> order)
        {
            if (d >= max) return;
            var kids = new List<int>();
            v.GetItemChildren(id, kids);
            foreach (var c in kids)
            {
                string p = path + "/" + v.GetItemName(c);
                float ms = v.GetItemColumnDataAsFloat(c, HierarchyFrameDataView.columnTotalTime);
                if (!top.ContainsKey(p)) { top[p] = 0f; order.Add(p); }
                top[p] += ms;
                if (ms > 0.05f) Gez(v, c, p, d + 1, max, top, order);
            }
        }
    }
}
