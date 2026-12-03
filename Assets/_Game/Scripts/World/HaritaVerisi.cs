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

        public enum SimgeTuru
        {
            KulAgaci, DikiliTaslar, OduncuKoyu,
            Sapel, Kriptalar, MezarSirasi, BuzKristal, DonmusGol,
            AtesTapinagi, ObsidyenDiken, Baca,
        }

        public readonly struct Simge
        {
            public readonly SimgeTuru tur;
            public readonly string ad;
            /// <summary>r: düzleşen çevrenin yarıçapı. rx, rz: elips ya da dikdörtgen yapıların yarı boyları (yoksa r).</summary>
            public readonly float x, z, r, rx, rz;
            public Simge(SimgeTuru tur, string ad, float x, float z, float r) : this(tur, ad, x, z, r, r, r) { }
            public Simge(SimgeTuru tur, string ad, float x, float z, float r, float rx, float rz)
            { this.tur = tur; this.ad = ad; this.x = x; this.z = z; this.r = r; this.rx = rx; this.rz = rz; }
            public Vector2 Merkez => new Vector2(x, z);
        }

        /// <summary>Minimap renkleri (taslaktaki gibi).</summary>
        public struct Renkler
        {
            public Color disari, zemin1, zemin2, plato, platoKenar, rampa, dereKoyu, dereYatak, agac, agacOlu;
        }

        static Color C(int hex) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f, 1f);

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
        public RegionId bolge;
        public Vector2 baslangic;
        public float baslangicYaricapi = 16f;
        public Plato[] platolar;
        public Simge[] simgeler;
        /// <summary>Dere (ya da lav nehri) orta çizgileri; yoksa boş.</summary>
        public Vector2[][] dereler = new Vector2[0][];
        public float dereGen = 16f, dereDerinlik = 2.2f;
        /// <summary>Derelerin içi lav: basan oyuncu yanar.</summary>
        public bool lav;
        /// <summary>Köprüler: (x dere sırası, y parça; parça i = dereler[x][i-1]..[i] arasının ortası).</summary>
        public Vector2Int[] kopruler = new Vector2Int[0];
        /// <summary>Köprünün dere boyunca genişliği (m): altı dolu kalır.</summary>
        public float kopruGen = 7f;
        public SunakYeri[] sunaklar;
        public Renkler renk;

        /// <summary>i. köprünün ortası, dere yönü (birim) ve köprü yönü (dereye dik).</summary>
        public void Kopru(int i, out Vector2 orta, out Vector2 dereYonu)
        {
            var d = dereler[kopruler[i].x];
            var a = d[kopruler[i].y - 1];
            var b = d[kopruler[i].y];
            orta = (a + b) * 0.5f;
            dereYonu = (b - a).normalized;
        }

        public static HaritaVerisi[] Hepsi => new[] { KulluOrman, DonmusMezarlik, LavSunagi };

        public static HaritaVerisi For(RegionId r) => r switch
        {
            RegionId.DonmusMezarlik => DonmusMezarlik,
            RegionId.LavSunagi => LavSunagi,
            _ => KulluOrman,
        };

        public static readonly HaritaVerisi KulluOrman = new HaritaVerisi
        {
            ad = "Küllü Orman",
            bolge = RegionId.KulluOrman,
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
            dereler = new[]
            {
                new[]
                {
                    new Vector2(-330f, -125f), new Vector2(-215f, -128f), new Vector2(-120f, -128f), new Vector2(-20f, -160f),
                    new Vector2(90f, -150f), new Vector2(200f, -178f), new Vector2(330f, -195f),
                },
            },
            kopruler = new[] { new Vector2Int(0, 2), new Vector2Int(0, 4) },
            renk = new Renkler
            {
                disari = C(0x1c241a), zemin1 = C(0x2b2826), zemin2 = C(0x34302c), plato = C(0x5c564e), platoKenar = C(0xd8cfbd),
                rampa = C(0x8a8478), dereKoyu = C(0x1d1b19), dereYatak = C(0x4a4036), agac = C(0x5d6b45), agacOlu = C(0x3e3a35),
            },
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
    
        /// <summary>Donmuş Mezarlık: ortada şapel, buzlu göl, kripta öbeği, mezar sıraları, buz kristalleri.</summary>
        public static readonly HaritaVerisi DonmusMezarlik = new HaritaVerisi
        {
            ad = "Donmuş Mezarlık",
            bolge = RegionId.DonmusMezarlik,
            baslangic = new Vector2(0f, -48f),
            platolar = new[]
            {
                new Plato("Batı Kurganı", -205f, 15f, 38f, 10f, 0f, 90f, -90f),
                new Plato("Çan Tepesi", 45f, 185f, 40f, 12f, -90f, 180f, 0f),
                new Plato("Güney Yükseltisi", 110f, -230f, 30f, 8f, 120f, 180f, 30f),
            },
            simgeler = new[]
            {
                new Simge(SimgeTuru.Sapel, "Şapel", 0f, 12f, 18f),
                new Simge(SimgeTuru.DonmusGol, "Donmuş göl", 155f, -80f, 78f, 78f, 52f),
                new Simge(SimgeTuru.Kriptalar, "Kriptalar", -150f, 140f, 42f),
                new Simge(SimgeTuru.MezarSirasi, "Mezar sıraları", -130f, -135f, 62f, 55f, 40f),
                new Simge(SimgeTuru.BuzKristal, "Buz kristali", 165f, 135f, 14f),
                new Simge(SimgeTuru.BuzKristal, "Buz kristali", -40f, -235f, 12f),
                new Simge(SimgeTuru.BuzKristal, "Buz kristali", 250f, 55f, 12f),
                new Simge(SimgeTuru.BuzKristal, "Buz kristali", -255f, -120f, 11f),
            },
            sunaklar = new[]
            {
                new SunakYeri(Altar.AltarType.Sinav, 155f, -80f),
                new SunakYeri(Altar.AltarType.Sinav, -150f, 140f),
                new SunakYeri(Altar.AltarType.Sinav, 45f, 185f),
                new SunakYeri(Altar.AltarType.Hazine, -205f, 15f),
                new SunakYeri(Altar.AltarType.Hazine, -130f, -135f),
                new SunakYeri(Altar.AltarType.Hazine, 225f, 150f),
                new SunakYeri(Altar.AltarType.Silah, 110f, -230f),
                new SunakYeri(Altar.AltarType.Silah, -70f, 235f),
                new SunakYeri(Altar.AltarType.Guc, 45f, -15f),
                new SunakYeri(Altar.AltarType.Guc, 165f, 135f),
                new SunakYeri(Altar.AltarType.Guc, -40f, -235f),
                new SunakYeri(Altar.AltarType.Guc, 250f, 55f),
                new SunakYeri(Altar.AltarType.Miknatis, -205f, -190f),
            },
            renk = new Renkler
            {
                disari = C(0x18202a), zemin1 = C(0x26303a), zemin2 = C(0x2d3945), plato = C(0x4f5d6c), platoKenar = C(0xdce9f3),
                rampa = C(0x7f8d9b), dereKoyu = C(0x1b232c), dereYatak = C(0x3a4a5a), agac = C(0xcfe3f0), agacOlu = C(0x5e7487),
            },
        };

        /// <summary>Lav Sunağı: ortada sekizgen ateş tapınağı, iki lav nehri ve köprüleri, bazalt platolar, obsidyen dikenler, bacalar.</summary>
        public static readonly HaritaVerisi LavSunagi = new HaritaVerisi
        {
            ad = "Lav Sunağı",
            bolge = RegionId.LavSunagi,
            baslangic = new Vector2(0f, -50f),
            platolar = new[]
            {
                new Plato("Bazalt Basamakları", -130f, -140f, 36f, 12f, 0f, 90f, 180f, -90f, 45f, 135f, -45f, -135f),
                new Plato("Kara Sütunlar", 115f, -160f, 32f, 10f, 0f, 90f, 180f, -90f, 45f, 135f, -45f, -135f),
                new Plato("Kül Eşiği", 15f, 185f, 34f, 14f, 0f, 90f, 180f, -90f, 45f, 135f, -45f, -135f),
            },
            simgeler = new[]
            {
                new Simge(SimgeTuru.AtesTapinagi, "Ateş tapınağı", 0f, 0f, 20f),
                new Simge(SimgeTuru.ObsidyenDiken, "Obsidyen dikenler", -60f, -230f, 13f),
                new Simge(SimgeTuru.ObsidyenDiken, "Obsidyen dikenler", 200f, -60f, 12f),
                new Simge(SimgeTuru.ObsidyenDiken, "Obsidyen dikenler", -200f, 90f, 11f),
                new Simge(SimgeTuru.ObsidyenDiken, "Obsidyen dikenler", 60f, 95f, 10f),
                new Simge(SimgeTuru.Baca, "Baca", -40f, 60f, 4f),
                new Simge(SimgeTuru.Baca, "Baca", 80f, -70f, 4f),
                new Simge(SimgeTuru.Baca, "Baca", -170f, -60f, 4f),
                new Simge(SimgeTuru.Baca, "Baca", 150f, 90f, 4f),
                new Simge(SimgeTuru.Baca, "Baca", -90f, -250f, 4f),
                new Simge(SimgeTuru.Baca, "Baca", 30f, -260f, 4f),
                new Simge(SimgeTuru.Baca, "Baca", 205f, -190f, 4f),
            },
            dereler = new[]
            {
                new[]
                {
                    new Vector2(-55f, 330f), new Vector2(-80f, 240f), new Vector2(-110f, 150f), new Vector2(-170f, 60f),
                    new Vector2(-225f, -40f), new Vector2(-270f, -150f), new Vector2(-305f, -260f),
                },
                new[]
                {
                    new Vector2(85f, 330f), new Vector2(110f, 240f), new Vector2(130f, 150f), new Vector2(190f, 60f),
                    new Vector2(235f, -40f), new Vector2(265f, -140f), new Vector2(300f, -250f),
                },
            },
            dereGen = 13f,
            dereDerinlik = 2.2f,
            lav = true,
            kopruler = new[] { new Vector2Int(0, 2), new Vector2Int(0, 4), new Vector2Int(1, 2), new Vector2Int(1, 4), new Vector2Int(1, 5) },
            kopruGen = 12f,
            sunaklar = new[]
            {
                new SunakYeri(Altar.AltarType.Sinav, -130f, -140f),
                new SunakYeri(Altar.AltarType.Sinav, 115f, -160f),
                new SunakYeri(Altar.AltarType.Sinav, 15f, 185f),
                new SunakYeri(Altar.AltarType.Hazine, -60f, -230f),
                new SunakYeri(Altar.AltarType.Hazine, 200f, -60f),
                new SunakYeri(Altar.AltarType.Hazine, -215f, 170f),
                new SunakYeri(Altar.AltarType.Silah, -200f, 90f),
                new SunakYeri(Altar.AltarType.Silah, 220f, 130f),
                new SunakYeri(Altar.AltarType.Guc, 45f, -25f),
                new SunakYeri(Altar.AltarType.Guc, 60f, 95f),
                new SunakYeri(Altar.AltarType.Guc, -95f, 30f),
                new SunakYeri(Altar.AltarType.Guc, -10f, -280f),
                new SunakYeri(Altar.AltarType.Miknatis, -165f, -20f),
            },
            renk = new Renkler
            {
                disari = C(0x150e0c), zemin1 = C(0x231c1b), zemin2 = C(0x2c2220), plato = C(0x4a3d38), platoKenar = C(0xc9a68a),
                rampa = C(0x75625a), dereKoyu = C(0xff5a2a), dereYatak = C(0xffa040), agac = C(0x3a302c), agacOlu = C(0x2a2220),
            },
        };
    }
}
