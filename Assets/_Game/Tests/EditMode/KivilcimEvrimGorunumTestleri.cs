using NUnit.Framework;

namespace KulSunagi.Tests
{
    /// <summary>Evrimli Kıvılcım Oku daha çok ok atar; her ok biraz küçük ve sönük olmalı (Harun 2026-12-06).</summary>
    public class KivilcimEvrimGorunumTestleri
    {
        [Test]
        public void EvrimliOkKucukVeSonuk()
        {
            Assert.Less(SparkBoltStats.Olcek(true), SparkBoltStats.Olcek(false));
            Assert.Greater(SparkBoltStats.Olcek(true), SparkBoltStats.Olcek(false) * 0.7f, "çok küçülmesin");
            Assert.Less(SparkBoltStats.IsikGucu(true), SparkBoltStats.IsikGucu(false));
            Assert.Less(SparkBoltStats.Parlaklik(true), 1f);
            Assert.AreEqual(1f, SparkBoltStats.Parlaklik(false));
        }
    }
}
