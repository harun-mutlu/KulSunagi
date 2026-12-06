using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Orman Mantarı'nın spor kesesi (Harun 2026-12-06: "kendine has bir vuruş").</summary>
    public class SporKesesiTestleri
    {
        [Test]
        public void YalnizOrmandakiMantarOkcuSporAtar()
        {
            Assert.IsTrue(EnemyRules.SporAtar(EnemyKind.Archer, 1));
            Assert.IsFalse(EnemyRules.SporAtar(EnemyKind.Archer, 0), "Mezarlıktaki iskelet okçu ok atmaya devam eder");
            Assert.IsFalse(EnemyRules.SporAtar(EnemyKind.Mage, 1));
        }

        [Test]
        public void KeseYayCizipTamHedefeDuser()
        {
            var a = new Vector3(0f, 1.2f, 0f);
            var b = new Vector3(8f, 0f, 2f);
            Assert.That(Vector3.Distance(SporKesesi.Konum(a, b, 0f), a), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(SporKesesi.Konum(a, b, 1f), b), Is.LessThan(1e-4f));
            var orta = SporKesesi.Konum(a, b, 0.5f);
            Assert.That(orta.y, Is.EqualTo(0.6f + SporKesesi.Tepe).Within(1e-4f), "Yolun ortasında tepe yüksekliğinde");
        }

        [Test]
        public void AlanYatayUzaklikla()
        {
            var c = new Vector3(5f, 0f, 5f);
            Assert.IsTrue(SporKesesi.Icinde(c, c + new Vector3(SporKesesi.Yaricap * 0.9f, 3f, 0f)), "Yükseklik sayılmaz");
            Assert.IsFalse(SporKesesi.Icinde(c, c + new Vector3(SporKesesi.Yaricap * 1.1f, 0f, 0f)));
        }

        [Test]
        public void BulutPatlamadanAzVurur()
        {
            float bulutToplam = SporKesesi.BulutOrani * (SporKesesi.BulutSure / SporKesesi.BulutAralik);
            Assert.That(SporKesesi.BulutOrani, Is.LessThan(0.5f));
            Assert.That(bulutToplam, Is.LessThanOrEqualTo(1.5f), "Bulutta sonuna kadar duran en çok 1.5 kese hasarı alır");
        }
    }
}
