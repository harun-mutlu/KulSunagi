using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    public class EmegiGecenlerTestleri
    {
        [Test]
        public void DosyaResourcesIcindeVeTelifliModelYok()
        {
            var t = Resources.Load<TextAsset>("Emegi_Gecenler");
            Assert.IsNotNull(t);
            StringAssert.Contains("CC-BY", t.text);
        }

        [Test]
        public void BasliklarAltinGirintililerDuz()
        {
            string s = EmegiGecenlerPaneli.Bicimle("BAŞLIK\n\nKahramanlar\n  wizard - x\n");
            StringAssert.Contains("<b>Kahramanlar</b>", s);
            StringAssert.Contains("\nwizard - x", s);
            StringAssert.DoesNotContain("BAŞLIK", s);
        }
    }
}
