namespace KulSunagi
{
    /// <summary>Grafik kalite seviyesi (Ayarlar menüsü).</summary>
    public enum KaliteSeviyesi { Dusuk, Orta, Yuksek, Ultra }

    /// <summary>Görsel kalitenin tek kaynağı: URP varlığı, kamera ve ışık bu değerlerden kurulur.</summary>
    public static class GorselAyarlar
    {
        public const int Msaa = 4;
        public const int ShadowResolution = 4096;
        public const float ShadowDistance = 70f;
        public const int ShadowCascades = 4;
        public const float SsaoIntensity = 0.9f, SsaoRadius = 0.6f, SsaoFalloff = 60f;
        public const float BloomThreshold = 1.1f, BloomIntensity = 0.55f;
        /// <summary>ACES ton eğrisinin koyulaştırmasını dengeleyen pozlama (EV).</summary>
        public const float PostExposure = 1.1f;
        /// <summary>Sahne merkezindeki yansıma sondasının kenarı (m); büyütülmüş haritayı da kapsar.</summary>
        public const float ReflectionProbeSize = 320f;
        public const int ReflectionProbeResolution = 128;
        public const float RenderScale = 1f;
        public const float FarClip = 260f;
        public const float SunShadowStrength = 0.85f, SunBias = 0.05f, SunNormalBias = 0.3f;

        public static int MsaaFor(KaliteSeviyesi k) => k switch
        {
            KaliteSeviyesi.Dusuk => 1,
            KaliteSeviyesi.Orta => 2,
            _ => 4,
        };

        public static int ShadowResFor(KaliteSeviyesi k) => k switch
        {
            KaliteSeviyesi.Dusuk => 1024,
            KaliteSeviyesi.Orta => 2048,
            _ => 4096,
        };

        public static bool SsaoFor(KaliteSeviyesi k) => k != KaliteSeviyesi.Dusuk;

        public static string Name(KaliteSeviyesi k) => k switch
        {
            KaliteSeviyesi.Dusuk => "Düşük",
            KaliteSeviyesi.Orta => "Orta",
            KaliteSeviyesi.Yuksek => "Yüksek",
            _ => "Ultra",
        };
    }
}
