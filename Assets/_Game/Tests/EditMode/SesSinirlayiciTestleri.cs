using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class SesSinirlayiciTestleri
    {
        [Test]
        public void SessizSeseDokunmaz()
        {
            var d = new[] { 0.3f, -0.4f, 0.5f, 0.2f };
            float g = 1f;
            SinirlayiciKurallari.Process(d, 2, 48000, ref g);
            Assert.AreEqual(0.5f, d[2], 1e-6f);
            Assert.AreEqual(1f, g);
        }

        [Test]
        public void TepeTavaniAsmaz()
        {
            var d = new float[2000];
            for (int i = 0; i < d.Length; i++) d[i] = (i % 2 == 0 ? 1f : -1f) * (1.5f + (i % 7) * 0.3f);
            float g = 1f;
            SinirlayiciKurallari.Process(d, 2, 48000, ref g);
            foreach (var x in d) Assert.LessOrEqual(System.Math.Abs(x), SinirlayiciKurallari.Ceiling + 1e-5f);
        }

        [Test]
        public void KismaYavasCozulur()
        {
            var d = new float[] { 2f, 2f };
            float g = 1f;
            SinirlayiciKurallari.Process(d, 2, 48000, ref g);
            float low = g;
            var quiet = new float[200];
            SinirlayiciKurallari.Process(quiet, 2, 48000, ref g);
            Assert.Greater(g, low);
            Assert.Less(g, 1f);
        }
    }
}
