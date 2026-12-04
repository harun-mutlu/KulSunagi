using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class EjderhaHareketTestleri
    {
        [Test]
        public void HizOraniTabanHizaGore()
        {
            Assert.AreEqual(0f, DragonRules.YurumeOrani(0f, 3f), 1e-5f);
            Assert.AreEqual(1f, DragonRules.YurumeOrani(3f, 3f), 1e-5f);
            Assert.AreEqual(DragonRules.YurumeOraniTavan, DragonRules.YurumeOrani(100f, 3f), 1e-5f);
            Assert.AreEqual(1f, DragonRules.YurumeOrani(0.5f, 0f), 1e-5f);
        }

        [Test]
        public void YagmurdaHavalanirSonraIner()
        {
            Assert.AreEqual(DragonRules.UcusYuksekligi, DragonRules.UcusHedefi(0.2f));
            Assert.AreEqual(0f, DragonRules.UcusHedefi(0f));
            Assert.Greater(DragonRules.YagmurUcusSuresi, DragonRules.RainWindup);
        }
    }
}
