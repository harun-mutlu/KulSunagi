using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Haritada 1 mıknatıs sunağı (düz zeminde, platolardan ve öbür sunaklardan uzak); Kayıp Ruh her bölgede.</summary>
    public class MiknatisSunagiTestleri
    {
        [Test]
        public void BirMiknatisSunagiVar()
        {
            Assert.AreEqual(1, Zemin.MiknatisSayisi);
            Assert.AreEqual(Zemin.MiknatisSayisi, Zemin.MiknatisYerleri().Length);
        }

        [Test]
        public void DuzZemindeVeUzakta()
        {
            var s = Zemin.SunakYerleri(1);
            foreach (var p in Zemin.MiknatisYerleri())
            {
                Assert.Less(p.magnitude, RunConfig.ArenaRadius - 20f, "arena içinde");
                Assert.Greater(Vector2.Distance(p, Zemin.Baslangic), 40f, "başlangıç meydanında değil");
                Assert.Less(Zemin.Egim(p.x, p.y), 8f, "düzlükte");
                Assert.IsTrue(Zemin.PlatoDisinda(p, 6f), "platoya çıkmadan alınır");
                Assert.IsTrue(s.All(q => Vector2.Distance(p, q) > 35f), "öbür sunaklara uzak");
            }
        }

        [Test]
        public void MiknatisSunagiUyanmaSirasinaGirmez()
        {
            Assert.IsFalse(Altar.SirayaGirer(Altar.AltarType.Miknatis));
            Assert.IsTrue(Altar.SirayaGirer(Altar.AltarType.Guc));
            Assert.IsTrue(Altar.SirayaGirer(Altar.AltarType.Silah));
        }

        [Test]
        public void KayipRuhHerBolgede()
        {
            foreach (RegionId r in System.Enum.GetValues(typeof(RegionId)))
                Assert.IsTrue(KayipRuhRules.Bolgede(r), r.ToString());
        }
    }
}
