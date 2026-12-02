using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Bir haritanın elle yerleştirilen yapısı: platolar, rampalar, dere, simge yapılar, sunaklar.
    /// Zemin yüksekliği, dünya kurucu ve minimap aynı veriden okur; üstten taslak da bu değerlerle çizildi.
    /// Koordinatlar dünya XZ (m): +x doğu, +z kuzey.
    /// </summary>
    public sealed class HaritaVerisi
    {
        /// <summary>Üstü düz, kenarı uçurumlu plato; rampalar kenardan dışarı, düz iner.</summary>
        public readonly struct Plato
        {
            public readonly string ad;
            public readonly float x, z, r, h;
            /// <summary>Rampaların yönü (derece, 0 doğu, 90 kuzey): rampa bu yöne doğru alçalır.</summary>
            public readonly float[] rampalar;
            public Plato(string ad, float x, float z, float r, float h, params float[] rampalar)
            { this.ad = ad; this.x = x; this.z = z; this.r = r; this.h = h; this.rampalar = rampalar; }
            public Vector2 Merkez => new Vector2(x, z);
            /// <summary>Rampanın yatay uzunluğu (m): eğim <see cref="RampaEgimi"/> olacak şekilde.</summary>
            public float RampaBoyu => h / RampaEgimi;
        }

        public enum SimgeTuru { KulAgaci, DikiliTaslar, OduncuKoyu }

        public readonly struct Simge
        {
            public readonly SimgeTuru tur;
            public readonly string ad;
            public readonly float x, z, r;
            public Simge(SimgeTuru tur, string ad, float x, float z, float r) { this.tur = tur; this.ad = ad; this.x = x; this.z = z; this.r = r; }
            public Vector2 Merkez => new Vector2(x, z);
        }

        public readonly struct SunakYeri
        {
            public readonly Altar.AltarType tur;
            public readonly float x, z;
            public SunakYeri(Altar.AltarType tur, float x, float z) { this.tur = tur; this.x = x; this.z = z; }
            public Vector2 Konum => new Vector2(x, z);
        }

        /// <summary>Rampa eğimi (metre başına yükselme, ≈17°): moblar yavaşlamadan çıkar.</summary>
        public const float RampaEgimi = 0.3f;
        /// <summary>Rampa genişliği (m).</summary>
        public const float RampaGen = 12f;

        public string ad;
        public Vector2 baslangic;
        public float baslangicYaricapi = 16f;
        public Plato[] platolar;
        public Simge[] simgeler;
        /// <summary>Kuru dere orta çizgisi (yoksa boş).</summary>
        public Vector2[] dere = new Vector2[0];
        public float dereGen = 16f, dereDerinlik = 2.2f;
        /// <summary>Köprülerin bulunduğu dere parçaları (i: dere[i-1]..dere[i] arasının ortası).</summary>
        public int[] kopruler = new int[0];
        public const float KopruGen = 7f;
        public SunakYeri[] sunaklar;

        /// <summary>i. köprünün ortası, dere yönü (birim) ve köprü yönü (dereye dik).</summary>
        public void Kopru(int i, out Vector2 orta, out Vector2 dereYonu)
        {
            var a = dere[kopruler[i] - 1];
            var b = dere[kopruler[i]];
            orta = (a + b) * 0.5f;
            dereYonu = (b - a).normalized;
        }

        public static readonly HaritaVerisi KulluOrman = new HaritaVerisi
        {
            ad = "Küllü Orman",
            baslangic = new Vector2(0f, -48f),
            platolar = new[]
            {
                new Plato("Kor Yaylası", -170f, -30f, 42f, 10f, 90f, 0f, -90f),
                new Plato("Yanık Sırt", 140f, -5f, 34f, 8f, 180f, 90f, -45f),
                new Plato("Kuzey Platosu", -35f, 190f, 40f, 12f, -90f, 0f, 180f, 60f),
                new Plato("Kütük Tepesi", -160f, -190f, 32f, 9f, 20f, 160f, -60f),
            },
            simgeler = new[]
            {
                new Simge(SimgeTuru.KulAgaci, "Kül Ağacı", 0f, 0f, 15f),
                new Simge(SimgeTuru.DikiliTaslar, "Dikili taşlar", -150f, 110f, 22f),
                new Simge(SimgeTuru.OduncuKoyu, "Oduncu köyü", 160f, 125f, 34f),
            },
            dere = new[]
            {
                new Vector2(-330f, -125f), new Vector2(-215f, -128f), new Vector2(-120f, -128f), new Vector2(-20f, -160f),
                new Vector2(90f, -150f), new Vector2(200f, -178f), new Vector2(330f, -195f),
            },
            kopruler = new[] { 2, 4 },
            sunaklar = new[]
            {
                new SunakYeri(Altar.AltarType.Sinav, -150f, 110f),
                new SunakYeri(Altar.AltarType.Sinav, 160f, 170f),
                new SunakYeri(Altar.AltarType.Sinav, -35f, 190f),
                new SunakYeri(Altar.AltarType.Hazine, -170f, -30f),
                new SunakYeri(Altar.AltarType.Hazine, 140f, -5f),
                new SunakYeri(Altar.AltarType.Hazine, 180f, -215f),
                new SunakYeri(Altar.AltarType.Silah, -160f, -190f),
                new SunakYeri(Altar.AltarType.Silah, 95f, 215f),
                new SunakYeri(Altar.AltarType.Guc, 40f, 25f),
                new SunakYeri(Altar.AltarType.Guc, -235f, 60f),
                new SunakYeri(Altar.AltarType.Guc, 60f, -110f),
                new SunakYeri(Altar.AltarType.Guc, -60f, -260f),
                new SunakYeri(Altar.AltarType.Miknatis, 245f, 30f),
            },
        };
    }
}
