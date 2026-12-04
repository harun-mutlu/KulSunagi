using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class FareHassasiyetiTestleri
    {
        [Test]
        public void AralikVeAdim()
        {
            Assert.AreEqual(0.1f, GameSettings.MouseSensMin, 1e-6f);
            Assert.AreEqual(10f, GameSettings.MouseSensMax, 1e-6f);
            Assert.AreEqual(1.05f, GameSettings.StepMouseSens(1f, 1), 1e-4f);
            Assert.AreEqual(0.95f, GameSettings.StepMouseSens(1f, -1), 1e-4f);
            Assert.AreEqual(0.1f, GameSettings.StepMouseSens(0.1f, -1), 1e-4f);
            Assert.AreEqual(10f, GameSettings.StepMouseSens(10f, 1), 1e-4f);
        }

        [Test]
        public void BasiliTutuncaHizlanir()
        {
            Assert.AreEqual(1.25f, GameSettings.StepMouseSens(1f, 1, 2f), 1e-4f);
            Assert.AreEqual(3.25f, GameSettings.StepMouseSens(3.27f, 0), 1e-4f, "0,05 ızgarasına oturur");
        }

        [Test]
        public void VirgulluGosterilir()
        {
            Assert.AreEqual("3,25", GameSettings.SensLabel(3.25f));
            Assert.AreEqual("1,00", GameSettings.SensLabel(1f));
        }
    }
}
