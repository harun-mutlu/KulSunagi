using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    public class HataTestleri
    {
        [Test]
        public void OluAnimasyonuDirilinceKapanir()
        {
            Assert.IsTrue(PlayerAnimRules.DeadFlag(true));
            Assert.IsFalse(PlayerAnimRules.DeadFlag(false), "dirilince ayağa kalkar");
        }

        [Test]
        public void MeteorKameraninArkasindanDuser()
        {
            var t = new Vector3(10f, 0f, 10f);
            var a = MeteorStats.FallOrigin(t, Vector3.forward, 2f);
            Assert.AreEqual(12f, a.x, 1e-4f); Assert.AreEqual(16f, a.y, 1e-4f); Assert.AreEqual(5f, a.z, 1e-4f); // eski davranış (yaw 0)
            var b = MeteorStats.FallOrigin(t, Vector3.right, 0f);
            Assert.AreEqual(5f, b.x, 1e-4f); Assert.AreEqual(16f, b.y, 1e-4f); Assert.AreEqual(10f, b.z, 1e-4f);
            var c = MeteorStats.FallOrigin(t, new Vector3(0f, -1f, 0f), 0f); // tam tepeden bakan kamera
            Assert.IsFalse(float.IsNaN(c.x));
        }

        [Test]
        public void OluncePromptCikar()
        {
            Assert.AreEqual(DeathOutcome.Prompt, DeathRules.Outcome(revivesLeft: 1, botPlaying: false), "hak varsa oyuncu seçer");
            Assert.AreEqual(DeathOutcome.End, DeathRules.Outcome(0, false));
            Assert.AreEqual(DeathOutcome.AutoRevive, DeathRules.Outcome(1, true), "test botu tıklayamaz, eskisi gibi dirilir");
            Assert.AreEqual(DeathOutcome.End, DeathRules.Outcome(0, true));
        }

        [Test]
        public void DiriltmeYazisiKalanHakkiGosterir()
        {
            StringAssert.Contains("2", DeathRules.ReviveLabel(2));
            StringAssert.Contains("Diril", DeathRules.ReviveLabel(1));
        }
    }
}
