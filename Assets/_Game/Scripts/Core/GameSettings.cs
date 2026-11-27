using UnityEngine;

namespace KulSunagi
{
    /// <summary>Oyuncu ayarları: PlayerPrefs'te saklanır, Apply ile motora uygulanır.</summary>
    public static class GameSettings
    {
        public static float MasterVolume = 0.8f, MusicVolume = 0.7f, SfxVolume = 0.8f;
        /// <summary>0 kapalı, 1 az, 2 normal.</summary>
        public static int Shake = 2;
        /// <summary>Grafik kalitesi (<see cref="KaliteSeviyesi"/>): 0 düşük … 3 ultra.</summary>
        public static int Graphics = (int)KaliteSeviyesi.Ultra;
        public static bool DamageNumbers = true, Minimap = true, Fullscreen = true, VSync = true, ShowFps;

        public static readonly string[] ShakeNames = { "Kapalı", "Az", "Normal" };
        public static readonly string[] GraphicsNames = { "Düşük", "Orta", "Yüksek", "Ultra" };

        /// <summary>Kayıtlı grafik değeri: yeni kayıt varsa o (sınırlanmış), yoksa eski iki seçenekli kayıttan (0 → Düşük, diğerleri → Ultra).</summary>
        public static int MigrateGraphics(int? saved, int? legacy)
        {
            if (saved.HasValue) return Mathf.Clamp(saved.Value, 0, (int)KaliteSeviyesi.Ultra);
            return legacy.HasValue && legacy.Value == 0 ? (int)KaliteSeviyesi.Dusuk : (int)KaliteSeviyesi.Ultra;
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
            Graphics = MigrateGraphics(PlayerPrefs.HasKey("Ayar.Grafik2") ? PlayerPrefs.GetInt("Ayar.Grafik2") : (int?)null,
                                       PlayerPrefs.HasKey("Ayar.Grafik") ? PlayerPrefs.GetInt("Ayar.Grafik") : (int?)null);
            DamageNumbers = PlayerPrefs.GetInt("Ayar.HasarSayilari", 1) == 1;
            Minimap = PlayerPrefs.GetInt("Ayar.MiniHarita", 1) == 1;
            Fullscreen = PlayerPrefs.GetInt("Ayar.TamEkran", 1) == 1;
            VSync = PlayerPrefs.GetInt("Ayar.VSync", 1) == 1;
            ShowFps = PlayerPrefs.GetInt("Ayar.Fps", 0) == 1;
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("Ayar.AnaSes", MasterVolume);
            PlayerPrefs.SetFloat("Ayar.Muzik", MusicVolume);
            PlayerPrefs.SetFloat("Ayar.Efekt", SfxVolume);
            PlayerPrefs.SetInt("Ayar.Sarsinti", Shake);
            PlayerPrefs.SetInt("Ayar.Grafik2", Graphics);
            PlayerPrefs.SetInt("Ayar.HasarSayilari", DamageNumbers ? 1 : 0);
            PlayerPrefs.SetInt("Ayar.MiniHarita", Minimap ? 1 : 0);
            PlayerPrefs.SetInt("Ayar.TamEkran", Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt("Ayar.VSync", VSync ? 1 : 0);
            PlayerPrefs.SetInt("Ayar.Fps", ShowFps ? 1 : 0);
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
            Screen.fullScreenMode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
#endif
        }
    }
}
