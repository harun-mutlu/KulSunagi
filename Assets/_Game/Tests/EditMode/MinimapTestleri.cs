using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    public class MinimapTestleri
    {
        [Test]
        public void KapaliSunakAcigindanBelirginSonuk()
        {
            foreach (Altar.AltarType t in System.Enum.GetValues(typeof(Altar.AltarType)))
            {
                var acik = Minimap.AltarColor(t);
                var kapali = Minimap.SonukRenk(acik);
                Assert.Less(kapali.maxColorComponent, acik.maxColorComponent * 0.5f, t.ToString());
                Assert.Less(kapali.a, 0.8f);
            }
        }

        [Test]
        public void PortalSimgesiAtlasta()
        {
            Assert.Greater(MinimapIkonlari.Girdap, MinimapIkonlari.Rozet);
            Assert.AreEqual(MinimapIkonlari.Girdap + 1, MinimapIkonlari.Sayi);
        }
    }
}
