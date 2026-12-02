using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class KontrolTestleri
    {
        [Test]
        public void VarsayilanTuslar()
        {
            Assert.AreEqual("<Keyboard>/w", Kontroller.Varsayilan(Eylem.Ileri));
            Assert.AreEqual("<Keyboard>/space", Kontroller.Varsayilan(Eylem.Zipla));
            Assert.AreEqual("<Keyboard>/leftShift", Kontroller.Varsayilan(Eylem.Atil));
            Assert.AreEqual("<Keyboard>/f", Kontroller.Varsayilan(Eylem.KulOfkesi));
            Assert.AreEqual("<Keyboard>/q", Kontroller.Varsayilan(Eylem.KameraSola));
            Assert.AreEqual("<Keyboard>/tab", Kontroller.Varsayilan(Eylem.Karakter));
            Assert.AreEqual("<Keyboard>/p", Kontroller.Varsayilan(Eylem.Duraklat));
            Assert.AreEqual("<Keyboard>/r", Kontroller.Varsayilan(Eylem.Etkilesim));
            Assert.AreEqual(12, Kontroller.Hepsi.Length);
        }

        [Test]
        public void TusAdlariOkunur()
        {
            Assert.AreEqual("W", Kontroller.TusAdi("<Keyboard>/w"));
            Assert.AreEqual("Boşluk", Kontroller.TusAdi("<Keyboard>/space"));
            Assert.AreEqual("Sol Shift", Kontroller.TusAdi("<Keyboard>/leftShift"));
            Assert.AreEqual("Tab", Kontroller.TusAdi("<Keyboard>/tab"));
            Assert.AreEqual("Orta tık", Kontroller.TusAdi("<Mouse>/middleButton"));
            Assert.AreEqual("5", Kontroller.TusAdi("<Keyboard>/digit5"));
            Assert.AreEqual("Yok", Kontroller.TusAdi(""));
        }

        [Test]
        public void AyniTusIkiIseAtanincaYerDegistirir()
        {
            var map = Kontroller.VarsayilanHarita();
            var eski = Kontroller.Ata(map, Eylem.Atil, "<Keyboard>/space");
            Assert.AreEqual(Eylem.Zipla, eski, "Boşluk zıplamadaydı");
            Assert.AreEqual("<Keyboard>/space", map[(int)Eylem.Atil]);
            Assert.AreEqual("<Keyboard>/leftShift", map[(int)Eylem.Zipla], "zıplama atılmanın eski tuşunu aldı");
        }

        [Test]
        public void BosTusaAtamaCakismasiz()
        {
            var map = Kontroller.VarsayilanHarita();
            Assert.IsNull(Kontroller.Ata(map, Eylem.KulOfkesi, "<Keyboard>/g"));
            Assert.AreEqual("<Keyboard>/g", map[(int)Eylem.KulOfkesi]);
            Assert.AreEqual("<Keyboard>/space", map[(int)Eylem.Zipla]);
        }

        [Test]
        public void KayitliTusOkunurBozukVarsayilan()
        {
            Assert.AreEqual("<Keyboard>/g", Kontroller.KayittanOku("<Keyboard>/g", Eylem.KulOfkesi));
            Assert.AreEqual("<Keyboard>/f", Kontroller.KayittanOku("", Eylem.KulOfkesi));
            Assert.AreEqual("<Keyboard>/f", Kontroller.KayittanOku("<Gamepad>/buttonNorth", Eylem.KulOfkesi), "yalnız klavye/fare");
            Assert.AreEqual("<Keyboard>/f", Kontroller.KayittanOku("<Keyboard>/escape", Eylem.KulOfkesi), "Esc menüye ayrılmış");
        }

        [Test]
        public void EscAtanamaz()
        {
            Assert.IsFalse(Kontroller.Atanabilir("<Keyboard>/escape"));
            Assert.IsTrue(Kontroller.Atanabilir("<Keyboard>/g"));
            Assert.IsTrue(Kontroller.Atanabilir("<Mouse>/middleButton"));
            Assert.IsFalse(Kontroller.Atanabilir("<Mouse>/leftButton"), "sol tık arayüz ve kamera için");
        }
    }
}
