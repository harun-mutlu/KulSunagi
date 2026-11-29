using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Haritada 3 mıknatıs sunağı (düz zeminde, tepelerden ve öbür sunaklardan uzak); Kayıp Ruh her bölgede.</summary>
    public class MiknatisSunagiTestleri
    {
        [Test]
        public void UcMiknatisSunagiVar()
        {
            Assert.AreEqual(3, Zemin.MiknatisYerleri().Length);
            CollectionAssert.AreEqual(Zemin.MiknatisYerleri(), Zemin.MiknatisYerleri(), "tohumdan bağımsız, hep aynı");
        }

        [Test]
        public void DuzZemindeVeUzakta()
        {
            var m = Zemin.MiknatisYerleri();
            var s = Zemin.SunakYerleri(1);
            for (int i = 0; i < m.Length; i++)
            {
                var p = m[i];
                Assert.Less(p.magnitude, RunConfig.ArenaRadius - 20f, $"{i} arena içinde");
                Assert.Greater(p.magnitude, 40f, $"{i} başlangıç meydanında değil");
                Assert.Less(Zemin.Egim(p.x, p.y), 8f, $"{i} düzlükte");
                Assert.IsTrue(Zemin.TepeDisinda(p, 6f), $"{i} tepeye çıkmadan alınır");
                Assert.IsTrue(s.All(q => Vector2.Distance(p, q) > 35f), $"{i} öbür sunaklara uzak");
                for (int j = 0; j < i; j++) Assert.Greater(Vector2.Distance(p, m[j]), 50f, $"{i}-{j} birbirine uzak");
            }
        }

        [Test]
        public void MiknatisSunagiUyanmaSirasinaGirmez()
        {
            Assert.IsFalse(Altar.SirayaGirer(Altar.AltarType.Miknatis));
            Assert.IsTrue(Altar.SirayaGirer(Altar.AltarType.Guc));
            Assert.IsTrue(Altar.SirayaGirer(Altar.AltarType.Hazine));
        }

        [Test]
        public void KayipRuhHerBolgede()
        {
            foreach (RegionId r in System.Enum.GetValues(typeof(RegionId)))
                Assert.IsTrue(KayipRuhRules.Bolgede(r), r.ToString());
        }
    }
}
