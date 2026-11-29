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

        public static bool SsaoFor(KaliteSeviyesi k) => k >= KaliteSeviyesi.Yuksek;

        /// <summary>İç çözünürlük oranı: zayıf ekran kartında pikselleri azaltır.</summary>
        public static float RenderScaleFor(KaliteSeviyesi k) => k switch
        {
            KaliteSeviyesi.Dusuk => 0.75f,
            KaliteSeviyesi.Orta => 0.9f,
            _ => RenderScale,
        };

        public static float ShadowDistanceFor(KaliteSeviyesi k) => k switch
        {
            KaliteSeviyesi.Dusuk => 40f,
            KaliteSeviyesi.Orta => 55f,
            _ => ShadowDistance,
        };

        public static int CascadesFor(KaliteSeviyesi k) => k switch
        {
            KaliteSeviyesi.Dusuk => 1,
            KaliteSeviyesi.Orta => 2,
            _ => ShadowCascades,
        };

        public static bool SoftShadowsFor(KaliteSeviyesi k) => k >= KaliteSeviyesi.Orta;

        /// <summary>Sürü canavarları gölge düşürsün mü (bosslar her zaman düşürür).</summary>
        public static bool EnemyShadowsFor(KaliteSeviyesi k) => k != KaliteSeviyesi.Dusuk;

        /// <summary>Mermi, bıçak ve kıvılcımların küçük nokta ışıkları.</summary>
        public static bool SmallLightsFor(KaliteSeviyesi k) => k != KaliteSeviyesi.Dusuk;

        /// <summary>Mesh LOD eşiği: büyüdükçe modeller daha erken sadeleşir.</summary>
        public static float MeshLodThresholdFor(KaliteSeviyesi k) => k switch
        {
            KaliteSeviyesi.Dusuk => 3f,
            KaliteSeviyesi.Orta => 2f,
            KaliteSeviyesi.Yuksek => 1.5f,
            _ => 1f,
        };

        /// <summary>Çalışma anında geçerli olan seçimler (kalite uygulanınca güncellenir).</summary>
        public static bool EnemyShadows = true, SmallLights = true;

        /// <summary>İlk açılışta donanıma göre önerilen kalite (ekran belleği MB, işlemci çekirdeği, ekran kartı adı).</summary>
        public static KaliteSeviyesi Recommended(int vramMb, int cores, string gpu)
        {
            string g = (gpu ?? "").ToLowerInvariant();
            bool integrated = (g.Contains("intel") && !g.Contains("arc")) || g.Contains("vega 8") || g.Contains("radeon graphics") || g.Contains("uhd") || g.Contains("iris");
            if (vramMb < 2000 || cores <= 2 || integrated) return KaliteSeviyesi.Dusuk;
            if (vramMb < 4000 || cores <= 4) return KaliteSeviyesi.Orta;
            if (vramMb < 7000) return KaliteSeviyesi.Yuksek;
            return KaliteSeviyesi.Ultra;
        }

        public static string Name(KaliteSeviyesi k) => k switch
        {
            KaliteSeviyesi.Dusuk => "Düşük",
            KaliteSeviyesi.Orta => "Orta",
            KaliteSeviyesi.Yuksek => "Yüksek",
            _ => "Ultra",
        };
    }
}
