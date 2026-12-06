using UnityEngine;

namespace KulSunagi
{
    public enum RegionId { KulluOrman, DonmusMezarlik, LavSunagi }

    /// <summary>Bir bölgenin ışık ve renk düzeni (sahne kurucudaki ışıklarla aynı alanlar).</summary>
    public struct RegionPalette
    {
        public Color sun, fill, ambientSky, ambientEquator, ambientGround, fog;
        public float sunIntensity, fillIntensity;
        /// <summary>Üstel-kare sis yoğunluğu ve zemine yakın sis katmanının yüksekliği (m).</summary>
        public float fogDensity, fogHeight;
        /// <summary>Zemin ve dünya nesnelerinin rengiyle çarpılır.</summary>
        public Color groundTint, propTint, grassTint;
        /// <summary>Son işlemde tüm görüntüye uygulanan renk filtresi ve sıcaklık.</summary>
        public Color colorFilter;
        public float temperature, saturation;
        /// <summary>Portal ve başlık rengi.</summary>
        public Color accent;
        // Sinematik görüntü: bloom, gölge/parlak ton süzgeci, kontrast, alan derinliği odağı (kameraya uzaklık)
        public float bloomThreshold, bloomIntensity;
        public Color shadowsTint, highlightsTint;
        public float contrast, dofFocus;
    }

    /// <summary>
    /// Bölgeler: Küllü Orman → Donmuş Mezarlık → Lav Sunağı. Ara boss ölünce portal açılır, içine girince sıradaki bölgeye geçilir.
    /// Bölüm modunda üç bölge (5:00 ve 10:00 ara bossları), Kemik Lordu Lav Sunağı'nda. Sonsuz modda her boss ve ara boss sonrası portal, bölgeler döngüyle tekrarlar.
    /// </summary>
    public static class RegionInfo
    {
        public const int Count = 3;

        public static string Name(RegionId r) => r switch
        {
            RegionId.DonmusMezarlik => "Donmuş Mezarlık",
            RegionId.LavSunagi => "Lav Sunağı",
            _ => "Küllü Orman",
        };

        /// <summary>Başlık kartında büyük harfle (Türkçe İ/I doğru).</summary>
        public static string UpperName(RegionId r) => r switch
        {
            RegionId.DonmusMezarlik => "DONMUŞ MEZARLIK",
            RegionId.LavSunagi => "LAV SUNAĞI",
            _ => "KÜLLÜ ORMAN",
        };

        public static string Tagline(RegionId r) => r switch
        {
            RegionId.DonmusMezarlik => "Ayaz kemiklere işledi. Düşmanlar yavaş ama daha dayanıklı",
            RegionId.LavSunagi => "Toprak kaynıyor, kızaran halkalardan uzak dur",
            _ => "Kül yağıyor, ölüler uyanıyor",
        };

        public static float HealthMul(RegionId r) => r switch
        {
            RegionId.DonmusMezarlik => 1.15f,
            RegionId.LavSunagi => 1.25f,
            _ => 1f,
        };

        public static float DamageMul(RegionId r) => r == RegionId.LavSunagi ? 1.15f : 1f;
        public static float SpeedMul(RegionId r) => r == RegionId.DonmusMezarlik ? 0.88f : 1f;

        public static string MiniBossName(RegionId r) => r switch
        {
            RegionId.DonmusMezarlik => "Ayaz Örümcek Anası",
            RegionId.LavSunagi => "Magma Devi",
            _ => "Ruh Ayısı Devi",
        };

        /// <summary>Her bölgenin kendi ara bossu: orman ayısı, mezarlık örümcek anası, lavda Magma Devi'nin zayıf hali.</summary>
        public static EnemyKind MiniBossKind(RegionId r) => r switch
        {
            RegionId.DonmusMezarlik => EnemyKind.Spider,
            RegionId.LavSunagi => EnemyKind.MagmaGiant,
            _ => EnemyKind.Elite,
        };

        /// <summary>Ara bossun rengi (beyaz = modelin kendi rengi).</summary>
        public static Color MiniBossTint(RegionId r) => r switch
        {
            RegionId.DonmusMezarlik => new Color(0.6f, 0.85f, 1.25f),
            _ => Color.white,
        };

        /// <summary>Kaçıncı portaldan sonra hangi bölgedeyiz.</summary>
        public static RegionId At(RunMode mode, int portalsTaken) => mode == RunMode.Sonsuz
            ? (RegionId)(portalsTaken % Count)
            : (RegionId)Mathf.Min(portalsTaken, Count - 1);

        /// <summary>Sonsuz modda kaçıncı tur (1'den).</summary>
        public static int Loop(int portalsTaken) => portalsTaken / Count + 1;

        /// <summary>Bu ölüm portal açar mı: bölümde yalnız ara bosslar (son bölgeye kadar), sonsuzda her boss.</summary>
        public static bool OpensPortal(RunMode mode, int portalsTaken, bool isBoss) => mode == RunMode.Sonsuz || (!isBoss && portalsTaken < Count - 1);

        public static RegionPalette Palette(RegionId r)
        {
            switch (r)
            {
                case RegionId.DonmusMezarlik:
                    return new RegionPalette
                    {
                        sun = new Color(0.78f, 0.88f, 1f), sunIntensity = 1.55f,
                        fill = new Color(0.35f, 0.55f, 0.95f), fillIntensity = 0.5f,
                        ambientSky = new Color(0.55f, 0.66f, 0.88f), ambientEquator = new Color(0.38f, 0.45f, 0.58f), ambientGround = new Color(0.2f, 0.23f, 0.3f),
                        fog = new Color(0.5f, 0.6f, 0.74f), fogDensity = 0.016f, fogHeight = 1.4f,
                        groundTint = new Color(1f, 1.1f, 1.3f), propTint = new Color(0.82f, 0.9f, 1.08f), grassTint = new Color(0.95f, 1.1f, 1.3f),
                        colorFilter = new Color(0.92f, 0.96f, 1.03f), temperature = -12f, saturation = -28f,
                        accent = new Color(0.45f, 0.85f, 1f),
                        bloomThreshold = 1.15f, bloomIntensity = 0.45f,
                        shadowsTint = new Color(0.97f, 0.99f, 1.03f), highlightsTint = new Color(0.99f, 1f, 1.01f),
                        contrast = 4f, dofFocus = 18f,
                    };
                case RegionId.LavSunagi:
                    return new RegionPalette
                    {
                        sun = new Color(1f, 0.58f, 0.36f), sunIntensity = 1.65f, // 2026-12-06: Harun "çok karanlık", az aydınlatıldı (eski 1.45)
                        fill = new Color(0.55f, 0.2f, 0.35f), fillIntensity = 0.5f,
                        ambientSky = new Color(0.53f, 0.38f, 0.41f), ambientEquator = new Color(0.38f, 0.25f, 0.24f), ambientGround = new Color(0.19f, 0.1f, 0.07f),
                        fog = new Color(0.2f, 0.09f, 0.08f), fogDensity = 0.014f, fogHeight = 0.8f,
                        groundTint = new Color(0.69f, 0.58f, 0.55f), propTint = new Color(0.7f, 0.62f, 0.62f), grassTint = new Color(0.85f, 0.45f, 0.28f),
                        colorFilter = new Color(1.03f, 0.96f, 0.92f), temperature = 12f, saturation = -4f,
                        accent = new Color(1f, 0.45f, 0.15f),
                        bloomThreshold = 1.4f, bloomIntensity = 0.7f,
                        shadowsTint = new Color(1.03f, 0.98f, 0.97f), highlightsTint = new Color(1.02f, 1f, 0.97f),
                        contrast = 6f, dofFocus = 18f,
                    };
                default:
                    // Sahne kurucudaki özgün değerler
                    return new RegionPalette
                    {
                        sun = new Color(1f, 0.66f, 0.42f), sunIntensity = 1.9f,
                        fill = new Color(0.45f, 0.4f, 0.75f), fillIntensity = 0.35f,
                        ambientSky = new Color(0.56f, 0.52f, 0.74f), ambientEquator = new Color(0.42f, 0.36f, 0.42f), ambientGround = new Color(0.21f, 0.18f, 0.17f),
                        fog = new Color(0.30f, 0.26f, 0.36f), fogDensity = 0.012f, fogHeight = 1f,
                        // Küllü Orman: toprak kül grisine çekilir (sıcak güneş altında pembeleşmesin)
                        groundTint = new Color(0.8f, 0.78f, 0.84f), propTint = Color.white, grassTint = Color.white,
                        colorFilter = Color.white, temperature = 4f, saturation = 10f,
                        accent = new Color(0.65f, 1f, 0.55f),
                        bloomThreshold = 1.1f, bloomIntensity = 0.55f,
                        shadowsTint = new Color(1.01f, 0.99f, 0.98f), highlightsTint = new Color(1.02f, 1f, 0.96f),
                        contrast = 6f, dofFocus = 18f,
                    };
            }
        }
    }
}
