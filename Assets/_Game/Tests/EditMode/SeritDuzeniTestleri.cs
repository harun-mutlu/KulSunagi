using System.Collections.Generic;
using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class SeritDuzeniTestleri
    {
        static readonly SeritDuzeni L = SeritDuzeni.Varsayilan;

        [Test]
        public void SilahlarUstteAltindaPasiflerEnAltaEsyalar()
        {
            Assert.Greater(L.SilahY, L.PasifY);
            Assert.Greater(L.PasifY, L.EsyaY);
            Assert.GreaterOrEqual(L.PasifY, L.EsyaY + L.Esya);
            Assert.GreaterOrEqual(L.SilahY, L.PasifY + L.Pasif);
        }

        [Test]
        public void SimgelerEskisindenKucukSeritAlanaSigar()
        {
            Assert.Less(L.Silah, 70f);
            Assert.Greater(L.Silah, 50f);
            Assert.LessOrEqual(L.Yukseklik, 160f);
        }

        [Test]
        public void EvrimdeRozetEvr()
        {
            Assert.AreEqual("EVR", SeritDuzeni.Rozet(6, true));
            Assert.AreEqual("6", SeritDuzeni.Rozet(6, false));
        }

        static long A(Dictionary<SkillId, int> s, HashSet<SkillId> evo, Dictionary<PassiveId, int> p, int esya = 0)
            => SeritDuzeni.Anahtar(s, evo.Contains, p, _ => false, esya, esya);

        [Test]
        public void SeviyeEvrimPasifVeEsyaAnahtariDegistirir()
        {
            var s = new Dictionary<SkillId, int> { [SkillId.Kivilcim] = 5 };
            var evo = new HashSet<SkillId>();
            var p = new Dictionary<PassiveId, int>();
            long a = A(s, evo, p);
            s[SkillId.Kivilcim] = 6;
            long b = A(s, evo, p);
            Assert.AreNotEqual(a, b);
            evo.Add(SkillId.Kivilcim);
            long c = A(s, evo, p);
            Assert.AreNotEqual(b, c);
            p[PassiveId.Guc] = 1;
            long d = A(s, evo, p);
            Assert.AreNotEqual(c, d);
            Assert.AreNotEqual(d, A(s, evo, p, 1));
            Assert.AreEqual(d, A(s, evo, p));
        }

        [Test]
        public void BitisEkraniHasarListesiBesSatirVeAlanaSigar()
        {
            Assert.AreEqual(5, GameUI.HasarSatiri);
            // Liste başlığın altından (-50) başlar, alan 300 px: düğmelere taşmaz
            Assert.LessOrEqual(50f + GameUI.HasarListesiBoyu, 300f);
        }
    }
}
