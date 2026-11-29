using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace KulSunagi.Kopru
{
    /// <summary>
    /// Açık editöre dışarıdan komut göndermek için: D:/OyunGelistirme/Proje/komut/komut.txt dosyasına
    /// "&lt;id&gt; &lt;komut&gt; [argüman]" yazılır, sonuç sonuc.txt'ye "&lt;id&gt; TAMAM|HATA" başlığıyla düşer.
    /// Komutlar: yenile, durum, metot Tip.Metot, test, play, dur, ekran dosya.png
    /// </summary>
    [InitializeOnLoad]
    public static class KomutKoprusu
    {
        const string Dir = "D:/OyunGelistirme/Proje/komut";
        static readonly string CommandFile = Dir + "/komut.txt";
        static readonly string ResultFile = Dir + "/sonuc.txt";
        static readonly string ConsoleFile = Dir + "/konsol.log";
        const string PendingKey = "kopru.bekleyen";
        const string ErrorsKey = "kopru.hatalar";

        static double nextPoll;

        static KomutKoprusu()
        {
            Directory.CreateDirectory(Dir);
            EditorApplication.update += Poll;
            CompilationPipeline.compilationStarted += _ => SessionState.SetString(ErrorsKey, "");
            CompilationPipeline.assemblyCompilationFinished += OnAssemblyCompiled;
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
        }

        static void OnAssemblyCompiled(string assembly, CompilerMessage[] messages)
        {
            var errors = messages.Where(m => m.type == CompilerMessageType.Error).Select(m => m.message).ToArray();
            if (errors.Length == 0) return;
            SessionState.SetString(ErrorsKey, SessionState.GetString(ErrorsKey, "") + string.Join("\n", errors) + "\n");
        }

        static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log) return;
            try
            {
                var first = stack?.Split('\n').FirstOrDefault(l => l.Contains("KulSunagi")) ?? "";
                File.AppendAllText(ConsoleFile, $"[{DateTime.Now:HH:mm:ss}] {type}: {message} {first}\n");
            }
            catch { /* günlük yazılamazsa oyunu bozmasın */ }
        }

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 0.4;

            var pending = SessionState.GetString(PendingKey, "");
            if (pending.Length > 0)
            {
                if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                SessionState.SetString(PendingKey, "");
                var errs = SessionState.GetString(ErrorsKey, "");
                Write(pending, errs.Length == 0, errs.Length == 0 ? "Derleme temiz." : "Derleme hataları:\n" + errs);
                return;
            }

            if (!File.Exists(CommandFile)) return;
            string line;
            try { line = File.ReadAllText(CommandFile).Trim(); File.Delete(CommandFile); }
            catch (IOException) { return; }
            if (line.Length == 0) return;

            var parts = line.Split(new[] { ' ' }, 3);
            string id = parts[0], cmd = parts.Length > 1 ? parts[1] : "", arg = parts.Length > 2 ? parts[2] : "";
            try { Run(id, cmd, arg); }
            catch (Exception e) { Write(id, false, e.ToString()); }
        }

        static void Run(string id, string cmd, string arg)
        {
            switch (cmd)
            {
                case "yenile":
                    SessionState.SetString(PendingKey, id);
                    AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                    if (!EditorApplication.isCompiling) CompilationPipeline.RequestScriptCompilation();
                    break;

                case "durum":
                    var errs = SessionState.GetString(ErrorsKey, "");
                    Write(id, errs.Length == 0, $"derleniyor={EditorApplication.isCompiling} oynatiliyor={EditorApplication.isPlaying}\n{errs}");
                    break;

                case "metot":
                    int dot = arg.LastIndexOf('.');
                    var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(arg.Substring(0, dot))).FirstOrDefault(t => t != null);
                    if (type == null) { Write(id, false, "Tip bulunamadı: " + arg); break; }
                    var method = type.GetMethod(arg.Substring(dot + 1), System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                    if (method == null) { Write(id, false, "Metot bulunamadı: " + arg); break; }
                    var ret = method.Invoke(null, null);
                    Write(id, true, ret?.ToString() ?? "Çalıştı.");
                    break;

                case "test":
                    var api = ScriptableObject.CreateInstance<TestRunnerApi>();
                    api.RegisterCallbacks(new TestCallbacks(id, api));
                    api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode }));
                    break;

                case "play":
                    File.WriteAllText(ConsoleFile, "");
                    Write(id, true, "Play moduna geçiliyor (" + PlayUnfocused() + ").");
                    EditorApplication.isPlaying = true;
                    break;

                case "dur":
                    EditorApplication.isPlaying = false;
                    Write(id, true, "Play modu kapatıldı.");
                    break;

                case "ekran":
                    var path = string.IsNullOrEmpty(arg) ? Dir + "/ekran.png" : arg;
                    if (File.Exists(path)) File.Delete(path);
                    ScreenCapture.CaptureScreenshot(path);
                    Write(id, true, path);
                    break;

                case "kamera":
                    Write(id, true, KameraCek(string.IsNullOrEmpty(arg) ? Dir + "/kamera.png" : arg));
                    break;

                case "arayuz":
                    Write(id, true, KameraCek(string.IsNullOrEmpty(arg) ? Dir + "/arayuz.png" : arg, true));
                    break;
                case "arayuz4k":   // 4K keskinlik kontrolü: arayüz 2 kat ölçekle çizilir
                    Write(id, true, KameraCek(string.IsNullOrEmpty(arg) ? Dir + "/arayuz4k.png" : arg, true, 3840, 2160));
                    break;

                default:
                    Write(id, false, "Bilinmeyen komut: " + cmd);
                    break;
            }
        }

        /// <summary>Ana kamerayı doğrudan dosyaya çizer (arayüz yok). Unity arka plandayken Game penceresi çizilmediği için ekran yerine bu kullanılır.</summary>
        /// <summary>Ana kamerayı dosyaya çizer. arayuz=true ise üstteki tuvaller geçici olarak kameraya bağlanır (pencere çizilmese de arayüz görünür).</summary>
        static string KameraCek(string path, bool arayuz = false, int w = 0, int h = 0)
        {
            var cam = Camera.main;
            if (cam == null) return "Kamera yok.";
            if (w <= 0) { w = arayuz ? 1920 : 1600; h = arayuz ? 1080 : 900; }
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            var old = cam.targetTexture;
            var oldActive = RenderTexture.active;
            var degisen = new System.Collections.Generic.List<Canvas>();
            try
            {
                cam.targetTexture = rt;
                if (arayuz)
                {
                    foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                    {
                        if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                        c.renderMode = RenderMode.ScreenSpaceCamera;
                        c.worldCamera = cam;
                        c.planeDistance = cam.nearClipPlane + 0.05f + degisen.Count * 0.001f;
                        degisen.Add(c);
                    }
                    Canvas.ForceUpdateCanvases();
                }
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                return path;
            }
            finally
            {
                foreach (var c in degisen) { c.renderMode = RenderMode.ScreenSpaceOverlay; c.worldCamera = null; }
                cam.targetTexture = old;
                RenderTexture.active = oldActive;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        /// <summary>Game penceresini "Play Unfocused" yapar: play'e geçince Unity öne gelip başka uygulamayı (oyunu) alta düşürmesin.</summary>
        static string PlayUnfocused()
        {
            try
            {
                var gv = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                var prop = gv?.GetProperty("enterPlayModeBehavior", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (prop == null) return "odak ayarı yok";
                var value = Enum.Parse(prop.PropertyType, "PlayUnfocused");
                int n = 0;
                foreach (var w in Resources.FindObjectsOfTypeAll(gv)) { prop.SetValue(w, value); n++; }
                return "odaksız, " + n + " pencere";
            }
            catch (Exception e) { return "odak ayarlanamadı: " + e.GetType().Name; }
        }

        static void Write(string id, bool ok, string body)
        {
            File.WriteAllText(ResultFile, $"{id} {(ok ? "TAMAM" : "HATA")}\n{body}\n", Encoding.UTF8);
        }

        sealed class TestCallbacks : ICallbacks
        {
            readonly string id;
            readonly TestRunnerApi api;
            public TestCallbacks(string id, TestRunnerApi api) { this.id = id; this.api = api; }

            public void RunStarted(ITestAdaptor testsToRun) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }

            public void RunFinished(ITestResultAdaptor result)
            {
                var sb = new StringBuilder();
                sb.AppendLine($"toplam {result.PassCount + result.FailCount + result.SkipCount + result.InconclusiveCount}, gecen {result.PassCount}, kalan {result.FailCount}, atlanan {result.SkipCount}");
                Collect(result, sb);
                Write(id, result.FailCount == 0, sb.ToString());
                api.UnregisterCallbacks(this);
            }

            static void Collect(ITestResultAdaptor r, StringBuilder sb)
            {
                if (!r.HasChildren && r.TestStatus == TestStatus.Failed) sb.AppendLine($"KALDI: {r.FullName}\n  {r.Message}");
                if (r.HasChildren) foreach (var c in r.Children) Collect(c, sb);
            }
        }
    }
}
