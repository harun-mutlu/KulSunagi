using System;
using System.Linq;
using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class ZorlukTestleri
    {
        static readonly Zorluk[] Hepsi = { Zorluk.Kolay, Zorluk.Normal, Zorluk.Zor, Zorluk.Kabus };
        static T[] Each<T>(Func<Zorluk, T> f) => Hepsi.Select(f).ToArray();

        [Test]
        public void ZorlukTablosu()
        {
            Assert.AreEqual(new[] { 0.7f, 1f, 1.2f, 1.5f }, Each(z => ZorlukKurallari.HpMul(z, 0f)), "başlangıç canı");
            Assert.AreEqual(new[] { 0.7f, 1f, 2f, 3.5f }, Each(z => ZorlukKurallari.HpMul(z, 900f)), "15. dakika canı");
            Assert.AreEqual(new[] { 0.75f, 1f, 1.15f, 1.3f }, Each(z => ZorlukKurallari.SpawnMul(z, 0f)), "başlangıç kalabalığı");
            Assert.AreEqual(new[] { 0.75f, 1f, 1.5f, 2f }, Each(z => ZorlukKurallari.SpawnMul(z, 900f)), "15. dakika kalabalığı");
            Assert.AreEqual(new[] { 1.3f, 1f, 0.75f, 0.55f }, Each(ZorlukKurallari.EliteIntervalMul));
            Assert.AreEqual(new[] { 78f, 60f, 45f, 33f }, Each(ZorlukKurallari.IlkElit), "ilk elit de zorlukla gelir");
            Assert.AreEqual(new[] { 0, 0, 1, 2 }, Each(ZorlukKurallari.ExtraAffixes));
            Assert.AreEqual(new[] { 0.6f, 1f, 1.5f, 2.2f }, Each(ZorlukKurallari.KulMul));
            Assert.AreEqual("Kâbus", ZorlukKurallari.Ad(Zorluk.Kabus));
            Assert.AreEqual("Kolay", ZorlukKurallari.Ad(Zorluk.Kolay));
        }

        [Test]
        public void HasarZorluklaDegismez()
        {
            var uyeler = typeof(ZorlukKurallari).GetMembers().Select(m => m.Name);
            Assert.IsFalse(uyeler.Any(n => n.Contains("Damage") || n.Contains("Hasar")), "canavar hasarı zorlukla değişmez");
        }

        [Test]
        public void ZorVeKabusZamanlaTirmanir()
        {
            Assert.AreEqual(2.5f, ZorlukKurallari.HpMul(Zorluk.Kabus, 450f), 1e-4f, "yarı yolda yarı artış");
            Assert.Less(ZorlukKurallari.HpMul(Zorluk.Zor, 300f), ZorlukKurallari.HpMul(Zorluk.Zor, 600f));
            Assert.AreEqual(3.5f, ZorlukKurallari.HpMul(Zorluk.Kabus, 2000f), 1e-4f, "15. dakikadan sonra sabit (Sonsuz kendi artışını ekler)");
            Assert.AreEqual(1f, ZorlukKurallari.HpMul(Zorluk.Normal, 600f), 1e-4f, "Normal hiç değişmez");
            Assert.AreEqual(0.7f, ZorlukKurallari.HpMul(Zorluk.Kolay, 600f), 1e-4f);
            Assert.AreEqual(1.5f, ZorlukKurallari.HpMul(Zorluk.Kabus, -5f), 1e-4f);
        }

        [Test]
        public void CanliSinirZorlukla()
        {
            Assert.AreEqual((int)(SpawnSchedule.MaxAliveAt(0f) * 1.3f), ZorlukKurallari.MaxAlive(0f, Zorluk.Kabus));
            Assert.AreEqual(ZorlukKurallari.MaxAliveCap, ZorlukKurallari.MaxAlive(900f, Zorluk.Kabus), "×2 = 1216 değil, üst sınır");
            Assert.AreEqual(896, ZorlukKurallari.MaxAliveCap);
            Assert.AreEqual(SpawnSchedule.MaxAliveAt(0f), ZorlukKurallari.MaxAlive(0f, Zorluk.Normal));
            Assert.AreEqual(SpawnSchedule.MaxAliveAt(900f), ZorlukKurallari.MaxAlive(900f, Zorluk.Normal));
        }

        [Test]
        public void KulZorlukCarpani()
        {
            Assert.AreEqual(150, ZorlukKurallari.Kul(100, Zorluk.Zor));
            Assert.AreEqual(100, ZorlukKurallari.Kul(100, Zorluk.Normal));
            Assert.AreEqual(60, ZorlukKurallari.Kul(100, Zorluk.Kolay));
        }

        [Test]
        public void KartAciklamalari()
        {
            foreach (var z in Hepsi)
            {
                StringAssert.Contains("Kül ×", ZorlukKurallari.Aciklama(z));
                Assert.IsNotEmpty(ZorlukKurallari.Ad(z));
            }
            StringAssert.Contains("1,5", ZorlukKurallari.Aciklama(Zorluk.Zor));
            StringAssert.Contains("2,2", ZorlukKurallari.Aciklama(Zorluk.Kabus));
            StringAssert.Contains("ek özellik", ZorlukKurallari.Aciklama(Zorluk.Kabus));
            StringAssert.Contains("zamanla", ZorlukKurallari.Aciklama(Zorluk.Kabus).ToLower());
            StringAssert.Contains("zamanla", ZorlukKurallari.Aciklama(Zorluk.Zor).ToLower());

        }

        [Test]
        public void HudEtiketiNormaldeGizli()
        {
            Assert.AreEqual("Normal", ZorlukKurallari.HudLabel(Zorluk.Normal), "her zorlukta yazar");
            Assert.AreEqual("Kâbus", ZorlukKurallari.HudLabel(Zorluk.Kabus));
            Assert.AreEqual("Kolay", ZorlukKurallari.HudLabel(Zorluk.Kolay));
        }

        [Test]
        public void KayitliZorlukOkunur()

        {
            Assert.AreEqual(Zorluk.Zor, ZorlukKurallari.FromSaved(2));
            Assert.AreEqual(Zorluk.Normal, ZorlukKurallari.FromSaved(-5), "bozuk kayıt → Normal");
            Assert.AreEqual(Zorluk.Normal, ZorlukKurallari.FromSaved(99));
        }
    }
}
