using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace KulSunagi.Tests
{
    /// <summary>Son kod incelemesinin bulguları.</summary>
    public class SonIncelemeTestleri
    {
        // Blok renkleri doğrusal uzaya çevrilip geri okunur: küçük yuvarlama farkı olur
        static void Yakin(Color a, Color b, string m = null) => Assert.Less(Vector4.Distance(a, b), 1e-3f, $"{m} beklenen {a}, gelen {b}");

        [Test]
        public void LavAraBossuKulOfkesiDoldurur()
        {
            Assert.AreEqual(150f, KulOfkesiRules.Gain(EnemyKind.MagmaGiant, true));
            Assert.AreEqual(0f, KulOfkesiRules.Gain(EnemyKind.MagmaGiant, false));
        }

        [Test]
        public void PortaldaAraBossSilinirBuyukBossKalir()
        {
            Assert.IsFalse(EnemyManager.SurvivesDespawn(EnemyKind.MagmaGiant, true));
            Assert.IsTrue(EnemyManager.SurvivesDespawn(EnemyKind.MagmaGiant, false));
            Assert.IsFalse(EnemyManager.SurvivesDespawn(EnemyKind.Minion, false));
        }

        [Test]
        public void KarsilasmaBasladiysaBossTuruSabit()
        {
            Assert.AreEqual(BossKind.KemikLordu, BossDirector.KindShown(true, BossKind.KemikLordu, BossKind.MagmaDevi));
            Assert.AreEqual(BossKind.MagmaDevi, BossDirector.KindShown(false, BossKind.KemikLordu, BossKind.MagmaDevi));
        }

        [Test]
        public void RenklendirmeParcaRenkleriniKorur()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var root = new GameObject("dusman");
            try
            {
                var renk = new[] { new Color(0.2f, 0.3f, 0.4f), new Color(0.9f, 0.1f, 0.1f) };
                var isik = new[] { Color.black, new Color(2f, 1f, 0.5f) };
                for (int i = 0; i < 2; i++)
                {
                    var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    c.transform.SetParent(root.transform);
                    var m = new Material(shader);
                    m.SetColor("_BaseColor", renk[i]);
                    m.SetColor("_EmissionColor", isik[i]);
                    c.GetComponent<Renderer>().sharedMaterial = m;
                }
                var e = root.AddComponent<Enemy>();
                typeof(Enemy).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(e, null);
                var rs = root.GetComponentsInChildren<Renderer>();
                var b = new MaterialPropertyBlock();

                Color Base(int i) { rs[i].GetPropertyBlock(b, 0); return b.HasColor("_BaseColor") ? b.GetColor("_BaseColor") : rs[i].sharedMaterial.GetColor("_BaseColor"); }
                Color Emis(int i) { rs[i].GetPropertyBlock(b, 0); return b.HasColor("_EmissionColor") ? b.GetColor("_EmissionColor") : rs[i].sharedMaterial.GetColor("_EmissionColor"); }

                e.Flash(); e.Tick(1f);
                Yakin(isik[1], Emis(1), "vuruş parlaması sonrası her parça kendi ışımasına döner");
                Yakin(isik[0], Emis(0));

                var t = new Color(0.5f, 0.5f, 1f);
                e.SetTint(t);
                Yakin(renk[0] * t, Base(0));
                Yakin(renk[1] * t, Base(1));

                e.ClearTint();
                Yakin(renk[0], Base(0), "renk temizlenince parça rengi geri gelir, beyaz olmaz");
                Yakin(renk[1], Base(1));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
