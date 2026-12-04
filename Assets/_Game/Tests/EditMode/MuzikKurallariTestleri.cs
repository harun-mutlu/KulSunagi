using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class MuzikKurallariTestleri
    {
        [Test]
        public void DurumaGoreParca()
        {
            Assert.AreEqual("menu", MuzikKurallari.Track(false, false, false, false, false, false, 0));
            Assert.AreEqual("zafer", MuzikKurallari.Track(true, true, true, false, false, false, 0));
            Assert.AreEqual("olum", MuzikKurallari.Track(true, true, false, true, true, true, 0));
            Assert.AreEqual("ejderha", MuzikKurallari.Track(true, false, false, true, true, true, 0));
            Assert.AreEqual("lord", MuzikKurallari.Track(true, false, false, true, false, true, 0));
            Assert.AreEqual("gokkizar", MuzikKurallari.Track(true, false, false, false, false, true, 0));
        }

        [Test]
        public void SavasParcalariSirayla()
        {
            Assert.AreEqual("savas", MuzikKurallari.Track(true, false, false, false, false, false, 0));
            Assert.AreEqual("savas2", MuzikKurallari.Track(true, false, false, false, false, false, 1));
            Assert.AreEqual("savas3", MuzikKurallari.Track(true, false, false, false, false, false, 2));
            Assert.AreEqual("savas", MuzikKurallari.Track(true, false, false, false, false, false, 3));
        }

        [Test]
        public void SadeceSavasParcasiBitinceIlerler()
        {
            Assert.IsFalse(MuzikKurallari.ShouldAdvance("savas2", 50f, 63f));
            Assert.IsTrue(MuzikKurallari.ShouldAdvance("savas2", 61.5f, 63f));
            Assert.IsFalse(MuzikKurallari.ShouldAdvance("lord", 105f, 106f));
            Assert.IsFalse(MuzikKurallari.ShouldAdvance("menu", 197f, 198f));
        }
    }
}
