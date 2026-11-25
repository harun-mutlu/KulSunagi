using UnityEngine;

namespace KulSunagi
{
    /// <summary>Oyuncu ayarları: PlayerPrefs'te saklanır, Apply ile motora uygulanır.</summary>
    public static class GameSettings
    {
        public static float MasterVolume = 0.8f, MusicVolume = 0.7f, SfxVolume = 0.8f;
        /// <summary>0 kapalı, 1 az, 2 normal.</summary>
        public static int Shake = 2;
        /// <summary>Kalite seviyesi: 0 düşük, 1 yüksek.</summary>
        public static int Graphics = 1;
        public static bool DamageNumbers = true, Minimap = true, Fullscreen = true, VSync = true, ShowFps;

        public static readonly string[] ShakeNames = { "Kapalı", "Az", "Normal" };
        public static readonly string[] GraphicsNames = { "Düşük", "Yüksek" };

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
            Graphics = PlayerPrefs.GetInt("Ayar.Grafik", Graphics);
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
            PlayerPrefs.SetInt("Ayar.Grafik", Graphics);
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
            int q = Mathf.Clamp(Graphics, 0, QualitySettings.names.Length - 1);
            if (QualitySettings.GetQualityLevel() != q) QualitySettings.SetQualityLevel(q, true);
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = VSync ? -1 : 240;
#if !UNITY_EDITOR
            Screen.fullScreenMode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
#endif
        }
    }
}
