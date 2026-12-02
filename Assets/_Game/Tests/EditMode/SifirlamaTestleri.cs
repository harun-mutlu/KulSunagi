using NUnit.Framework;

namespace KulSunagi.Tests
{
    public class SifirlamaTestleri
    {
        [Test]
        public void KulGelistirmeVeBasarimlarSilinir()
        {
            var store = new MemoryKulStore();
            var bank = new KulBank(store);
            bank.Add(5000);
            Assert.IsTrue(bank.TryBuy(KulUpgrade.Guc));
            store.SetInt("Basarim." + AchievementInfo.All[0], 1);
            store.SetInt("Basarim.Zafer." + CharacterId.Buyucu, 1);
            store.SetInt("Ayar.Sarsinti", 1);

            IlerlemeSifirlama.Sifirla(store);

            Assert.AreEqual(0, bank.Balance);
            Assert.AreEqual(0, bank.Rank(KulUpgrade.Guc));
            var book = new AchievementBook(store);
            Assert.AreEqual(0, book.UnlockedCount);
            Assert.AreEqual(0, book.CharactersWon);
            Assert.AreEqual(1, store.GetInt("Ayar.Sarsinti", 0), "ayarlar kalır");
        }

        [Test]
        public void OnayDugmesiBekletir()
        {
            Assert.AreEqual("Sıfırla (3)", IlerlemeSifirlama.OnayYazisi(0f));
            Assert.AreEqual("Sıfırla (1)", IlerlemeSifirlama.OnayYazisi(2.5f));
            Assert.AreEqual("Sıfırla", IlerlemeSifirlama.OnayYazisi(3f));
        }
    }
}
