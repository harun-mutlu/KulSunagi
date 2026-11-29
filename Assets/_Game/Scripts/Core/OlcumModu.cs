using System.Collections;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Derlenmiş oyunda fps ölçümü: oyun "-olcum &lt;dosya&gt;" ile açılırsa Büyücü ile koşu başlatır, ölümsüz yapar,
    /// 10. dakikaya sarar, seviye kartlarını kapatarak Ultra ve Düşük kalitede ölçer, sonucu dosyaya yazıp kapanır.
    /// Bu argüman olmadan hiçbir şey yapmaz.
    /// </summary>
    public sealed class OlcumModu : MonoBehaviour
    {
        string dosya, profil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Baslat()
        {
            if (Application.isEditor) return;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-olcum")
                {
                    var go = new GameObject("OlcumModu");
                    DontDestroyOnLoad(go);
                    var om = go.AddComponent<OlcumModu>();
                    om.dosya = args[i + 1];
                    for (int j = 0; j < args.Length - 1; j++) if (args[j] == "-profil") om.profil = args[j + 1];
                }
        }

        IEnumerator Start()
        {
            AudioListener.volume = 0f;
            var sb = new StringBuilder();
            sb.AppendLine($"{SystemInfo.graphicsDeviceName} | {SystemInfo.processorType} | {Screen.width}x{Screen.height} | {SystemInfo.graphicsDeviceType}");
            yield return new WaitForSecondsRealtime(3f);

            var ui = FindFirstObjectByType<GameUI>();
            const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
            var select = typeof(GameUI).GetField("select", F).GetValue(ui);
            select.GetType().GetMethod("Pick", F).Invoke(select, new object[] { CharacterId.Buyucu });
            yield return new WaitForSecondsRealtime(0.5f);
            var giris = typeof(GameUI).GetField("giris", F).GetValue(ui);
            giris.GetType().GetField("active", F).SetValue(giris, true);
            yield return new WaitForSecondsRealtime(2f);

            var run = RunManager.Instance;
            typeof(Health).GetProperty("Max").SetValue(run.PlayerHealth, 100000f);
            typeof(Health).GetProperty("Current").SetValue(run.PlayerHealth, 100000f);
            typeof(RunManager).GetProperty("Elapsed").SetValue(run, 605f);
            var olcer = run.GetComponent<KareOlcer>();
            if (olcer == null) olcer = run.gameObject.AddComponent<KareOlcer>();
            yield return Bekle(run, 8f);

            int eski = GameSettings.Graphics;
            foreach (var k in new[] { KaliteSeviyesi.Ultra, KaliteSeviyesi.Dusuk })
            {
                GameSettings.Graphics = (int)k;
                GameSettings.Apply();
                AudioListener.volume = 0f; // Apply ses seviyesini geri açar
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                yield return Bekle(run, 3f);
                for (int tur = 0; tur < 3; tur++)
                {
                    olcer.Sayaclar();
                    yield return Bekle(run, 5.5f);
                    var (fps, worst, spikes, n) = olcer.Rapor();
                    int dusman = EnemyManager.Instance ? EnemyManager.Instance.Active.Count : 0;
                    sb.AppendLine($"{k} | fps {fps:0.0}, en kötü {worst:0.0} ms, takılma {spikes}/{n}, düşman {dusman}, süre {run.Elapsed:0}, ts {Time.timeScale:0.#} bitti {run.IsOver} duraklama {run.IsPaused} seçim {run.IsChoosing}/{run.CanChoose} | {olcer.Sayaclar()}");
                }
            }
            // Geliştirici derlemesinde ölçümlerin sonunda Ultra'da 5 sn'lik profiler kaydı (editörde ProfilerAnaliz.Yukle ile açılır)
            if (!string.IsNullOrEmpty(profil) && Debug.isDebugBuild)
            {
                GameSettings.Graphics = (int)KaliteSeviyesi.Ultra;
                GameSettings.Apply();
                AudioListener.volume = 0f; // Apply ses seviyesini geri açar
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                yield return Bekle(run, 2f);
                UnityEngine.Profiling.Profiler.maxUsedMemory = 256 * 1024 * 1024;
                UnityEngine.Profiling.Profiler.logFile = profil;
                UnityEngine.Profiling.Profiler.enableBinaryLog = true;
                UnityEngine.Profiling.Profiler.enabled = true;
                yield return Bekle(run, 5f);
                UnityEngine.Profiling.Profiler.enabled = false;
                UnityEngine.Profiling.Profiler.enableBinaryLog = false;
                UnityEngine.Profiling.Profiler.logFile = "";
            }

            GameSettings.Graphics = eski;
            System.IO.File.WriteAllText(dosya, sb.ToString());
            Application.Quit();
        }

        /// <summary>Gerçek zamanla bekler; bu arada çıkan seviye kartlarını ilk seçenekle kapatır.</summary>
        static IEnumerator Bekle(RunManager run, float sn)
        {
            float bit = Time.realtimeSinceStartup + sn;
            while (Time.realtimeSinceStartup < bit)
            {
                AudioListener.volume = 0f;
                if (run.CanChoose) run.Choose(0);
                // Seviye atlayınca can sınırı yeniden hesaplanabiliyor: ölümsüzlüğü her adımda tazele
                if (run.PlayerHealth.Current < 50000f)
                {
                    typeof(Health).GetProperty("Max").SetValue(run.PlayerHealth, 100000f);
                    typeof(Health).GetProperty("Current").SetValue(run.PlayerHealth, 100000f);
                }
                yield return new WaitForSecondsRealtime(0.05f);
            }
        }
    }
}
