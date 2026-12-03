using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Tests
{
    public class IsimaMalzemeTestleri
    {
        /// <summary>
        /// URP, malzemeyi her yüklediğinde _EMISSION anahtarını GI bayrağından yeniden hesaplar (AnyEmissive yoksa kapatır).
        /// Işıması olan malzemenin bayrağı None kalırsa çatlaklar ve vuruş parlaması her derlemeden sonra söner.
        /// </summary>
        [Test]
        public void IsimaliMalzemelerinGIBayragiAcik()
        {
            var bozuk = new System.Collections.Generic.List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Game/Data/Materials" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m == null || m.shader == null || !m.shader.name.StartsWith("Universal Render Pipeline/Lit") || !m.HasProperty("_EmissionColor")) continue;
                if (m.GetColor("_EmissionColor").maxColorComponent < 0.002f) continue;
                if ((m.globalIlluminationFlags & MaterialGlobalIlluminationFlags.AnyEmissive) == 0) bozuk.Add(m.name);
            }
            Assert.IsEmpty(bozuk, "GI bayrağı None olan ışımalı malzemeler: " + string.Join(", ", bozuk));
        }
    }
}
