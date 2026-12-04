using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Oyuncu ayarları: PlayerPrefs'te saklanır, Apply ile motora uygulanır.</summary>
    public static class GameSettings
    {
        public static float MasterVolume = 0.8f, MusicVolume = 0.7f, SfxVolume = 0.8f;
        /// <summary>0 kapalı, 1 az, 2 normal.</summary>
        public static int Shake = 2;
        /// <summary>Fare ile kamera döndürme hassasiyeti (çarpan, 0.25-3).</summary>
        public static float MouseSens = 1f;
        public const float MouseSensMin = 0.1f, MouseSensMax = 10f;
        /// <summary>0,05'lik adım; tuş 1,2 sn'den uzun basılı tutulursa 0,25'lik adım.</summary>
        public static float StepMouseSens(float v, int dir, float held = 0f)
        {
            float step = held >= 1.2f ? 0.25f : 0.05f;
            return Mathf.Clamp(Mathf.Round((v + dir * step) * 20f) / 20f, MouseSensMin, MouseSensMax);
        }
        public static string SensLabel(float v) => v.ToString("0.00", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));
        /// <summary>Grafik kalitesi (<see cref="KaliteSeviyesi"/>): 0 düşük … 3 ultra.</summary>
        public static int Graphics = (int)KaliteSeviyesi.Ultra;
        public static bool DamageNumbers = true, Minimap = true, Fullscreen = true, VSync = true, ShowFps;

        /// <summary>Seçilen çözünürlük; 0 = monitörün yerel çözünürlüğü.</summary>
        public static int ResW, ResH;

        /// <summary>Sunulan standart çözünürlükler (en fazla 4K).</summary>
        public static readonly Vector2Int[] StandardResolutions =
        {
            new Vector2Int(1280, 720), new Vector2Int(1600, 900), new Vector2Int(1920, 1080),
            new Vector2Int(2560, 1440), new Vector2Int(3200, 1800), new Vector2Int(3840, 2160),
        };
        public static readonly Vector2Int MaxResolution = new Vector2Int(3840, 2160);

        /// <summary>Monitöre sığan standart çözünürlükler + (4K'yı aşmıyorsa) yerel çözünürlük, piksel sayısına göre sıralı.</summary>
        public static List<Vector2Int> ResolutionOptions(int nativeW, int nativeH)
        {
            var list = StandardResolutions.Where(r => r.x <= nativeW && r.y <= nativeH).ToList();
            if (nativeW <= MaxResolution.x && nativeH <= MaxResolution.y)
            {
                var native = new Vector2Int(nativeW, nativeH);
                if (!list.Contains(native)) list.Add(native);
            }
            if (list.Count == 0) list.Add(new Vector2Int(Mathf.Min(nativeW, MaxResolution.x), Mathf.Min(nativeH, MaxResolution.y)));
            return list.OrderBy(r => r.x * r.y).ToList();
        }

        /// <summary>Kayıtlı değer seçeneklerde varsa o, yoksa (ilk açılış ya da monitör değişti) en büyük seçenek.</summary>
        public static Vector2Int ResolveResolution(int w, int h, int nativeW, int nativeH)
        {
            var o = ResolutionOptions(nativeW, nativeH);
            var want = new Vector2Int(w, h);
            return o.Contains(want) ? want : o[o.Count - 1];
        }

        public static Vector2Int StepResolution(Vector2Int current, int dir, int nativeW, int nativeH)
        {
            var o = ResolutionOptions(nativeW, nativeH);
            int i = Mathf.Max(0, o.IndexOf(current));
            return o[Cycle(i, o.Count, dir)];
        }

        static int NativeW => Display.main != null && Display.main.systemWidth > 0 ? Display.main.systemWidth : Screen.currentResolution.width;
        static int NativeH => Display.main != null && Display.main.systemHeight > 0 ? Display.main.systemHeight : Screen.currentResolution.height;

        public static Vector2Int Resolution => ResolveResolution(ResW, ResH, NativeW, NativeH);
        public static string ResolutionName => $"{Resolution.x} × {Resolution.y}";

        public static void CycleResolution(int dir)
        {
            var r = StepResolution(Resolution, dir, NativeW, NativeH);
            ResW = r.x; ResH = r.y;
        }

        public static readonly string[] ShakeNames = { "Kapalı", "Az", "Normal" };
        public static readonly string[] GraphicsNames = { "Düşük", "Orta", "Yüksek", "Ultra" };

        /// <summary>Kayıtlı grafik değeri: yeni kayıt varsa o (sınırlanmış), yoksa eski iki seçenekli kayıttan (0 → Düşük, diğerleri → Ultra).</summary>
        public static int MigrateGraphics(int? saved, int? legacy, KaliteSeviyesi firstRun = KaliteSeviyesi.Ultra)
        {
            if (saved.HasValue) return Mathf.Clamp(saved.Value, 0, (int)KaliteSeviyesi.Ultra);
            if (legacy.HasValue) return legacy.Value == 0 ? (int)KaliteSeviyesi.Dusuk : (int)KaliteSeviyesi.Ultra;
            return (int)firstRun;
        }

        /// <summary>Unity kalite profili: Düşük hafif (Mobile) profili, diğerleri PC profili.</summary>
        public static int QualityLevelFor(KaliteSeviyesi k) => k == KaliteSeviyesi.Dusuk ? 0 : 1;

        public static KaliteSeviyesi Quality => (KaliteSeviyesi)Mathf.Clamp(Graphics, 0, (int)KaliteSeviyesi.Ultra);

        public static float ShakeScale => Shake <= 0 ? 0f : Shake == 1 ? 0.45f : 1f;

        /// <summary>Sesi %10'luk adımlarla değiştirir, 0–1 aralığında tutar.</summary>
        public static float StepVolume(float v, int dir) => Mathf.Clamp01(Mathf.Round(v * 10f + dir) / 10f);

        /// <summary>Seçenekler arasında başa/sona sararak döner.</summary>
        public static int Cycle(int v, int count, int dir) => ((v + dir) % count + count) % count;

        static bool loaded;

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            MasterVolume = PlayerPrefs.GetFloat("Ayar.AnaSes", MasterVolume);
            MusicVolume = PlayerPrefs.GetFloat("Ayar.Muzik", MusicVolume);
            SfxVolume = PlayerPrefs.GetFloat("Ayar.Efekt", SfxVolume);
            Shake = PlayerPrefs.GetInt("Ayar.Sarsinti", Shake);
            MouseSens = Mathf.Clamp(PlayerPrefs.GetFloat("Ayar.FareHassasiyeti", MouseSens), MouseSensMin, MouseSensMax);
            Graphics = MigrateGraphics(PlayerPrefs.HasKey("Ayar.Grafik2") ? PlayerPrefs.GetInt("Ayar.Grafik2") : (int?)null,
                                       PlayerPrefs.HasKey("Ayar.Grafik") ? PlayerPrefs.GetInt("Ayar.Grafik") : (int?)null,
                                       GorselAyarlar.Recommended(SystemInfo.graphicsMemorySize, SystemInfo.processorCount, SystemInfo.graphicsDeviceName));
            DamageNumbers = PlayerPrefs.GetInt("Ayar.HasarSayilari", 1) == 1;
            Minimap = PlayerPrefs.GetInt("Ayar.MiniHarita", 1) == 1;
            Fullscreen = PlayerPrefs.GetInt("Ayar.TamEkran", 1) == 1;
            VSync = PlayerPrefs.GetInt("Ayar.VSync", 1) == 1;
            ShowFps = PlayerPrefs.GetInt("Ayar.Fps", 0) == 1;
            ResW = PlayerPrefs.GetInt("Ayar.CozunurlukG", 0);
            ResH = PlayerPrefs.GetInt("Ayar.CozunurlukY", 0);
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("Ayar.AnaSes", MasterVolume);
            PlayerPrefs.SetFloat("Ayar.Muzik", MusicVolume);
            PlayerPrefs.SetFloat("Ayar.Efekt", SfxVolume);
            PlayerPrefs.SetInt("Ayar.Sarsinti", Shake);
            PlayerPrefs.SetFloat("Ayar.FareHassasiyeti", MouseSens);
            PlayerPrefs.SetInt("Ayar.Grafik2", Graphics);
            PlayerPrefs.SetInt("Ayar.HasarSayilari", DamageNumbers ? 1 : 0);
            PlayerPrefs.SetInt("Ayar.MiniHarita", Minimap ? 1 : 0);
            PlayerPrefs.SetInt("Ayar.TamEkran", Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt("Ayar.VSync", VSync ? 1 : 0);
            PlayerPrefs.SetInt("Ayar.Fps", ShowFps ? 1 : 0);
            PlayerPrefs.SetInt("Ayar.CozunurlukG", ResW);
            PlayerPrefs.SetInt("Ayar.CozunurlukY", ResH);
            PlayerPrefs.Save();
        }

        public static void Apply()
        {
            AudioListener.volume = MasterVolume;
            int q = Mathf.Clamp(QualityLevelFor(Quality), 0, QualitySettings.names.Length - 1);
            if (QualitySettings.GetQualityLevel() != q) QualitySettings.SetQualityLevel(q, true);
            GorselYoneticisi.Uygula(Quality);
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = VSync ? -1 : 240;
#if !UNITY_EDITOR
            // Pencere/tam ekran ile birlikte çözünürlük: yalnızca değiştiyse uygula (her Apply'da ekran titremesin)
            var res = Resolution;
            var mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (Screen.width != res.x || Screen.height != res.y || Screen.fullScreenMode != mode)
                Screen.SetResolution(res.x, res.y, mode);
#endif
        }
    }
}
