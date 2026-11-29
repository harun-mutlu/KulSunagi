using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>
    /// Oyun boyutunu küçülten içe aktarma ayarları. Kurucu betikler (zemin, canavar, kahraman, VAT) ayarları geri yazabildiği için
    /// her derlemeden önce çalışır; değişmeyen varlığı yeniden içe aktarmaz.
    /// Kamera yukarıdan ve uzak: karakter dokuları 1024, zemin normal/maske 1024, ikonlar 256 yeter.
    /// </summary>
    public static class BoyutKucult
    {
        /// <summary>Ejderhada oyunun kullandığı animasyonlar (SahneKurucuDusman); öbürleri (sinematikler) çıkarılır.</summary>
        static readonly string[] EjderhaKliplari = { "Qishilong_walk", "Qishilong_stand", "Qishilong_fly2", "Qishilong_attack01", "Qishilong_die" };

        public static string Uygula()
        {
            int doku = 0, model = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Game" }))
                {
                    var yol = AssetDatabase.GUIDToAssetPath(guid);
                    if (AssetImporter.GetAtPath(yol) is TextureImporter imp && Doku(yol, imp)) { imp.SaveAndReimport(); doku++; }
                }
                foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Game/Art" }))
                {
                    var yol = AssetDatabase.GUIDToAssetPath(guid);
                    if (AssetImporter.GetAtPath(yol) is ModelImporter imp && Model(yol, imp)) { imp.SaveAndReimport(); model++; }
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            return $"küçültme: {doku} doku, {model} model yeniden içe aktarıldı";
        }

        /// <summary>İstenen en büyük doku boyu (0: dokunma).</summary>
        public static int AzamiBoy(string yol, TextureImporterType tur)
        {
            yol = yol.Replace('\\', '/');
            if (yol.Contains("/Data/UI/Ikonlar/")) return 256;
            if (yol.Contains("/Art/Characters/Dokular/") || yol.Contains("/Art/Monsters/Dokular/")) return 1024;
            if (yol.Contains("/Data/Textures/Zemin_"))
                return yol.Contains("_Renk") ? 2048 : 1024;
            return 0;
        }

        static bool Doku(string yol, TextureImporter imp)
        {
            bool degisti = false;
            int azami = AzamiBoy(yol, imp.textureType);
            if (azami > 0 && imp.maxTextureSize > azami) { imp.maxTextureSize = azami; degisti = true; }
            foreach (var plat in new[] { "Standalone" })
            {
                var ps = imp.GetPlatformTextureSettings(plat);
                if (ps.overridden && azami > 0 && ps.maxTextureSize > azami) { ps.maxTextureSize = azami; imp.SetPlatformTextureSettings(ps); degisti = true; }
            }
            // VAT normal/teğet: sıkıştırılmamış RGBA8 yerine BC7 (konum dokusu yarım duyarlıkta kalır)
            var ad = Path.GetFileNameWithoutExtension(yol);
            if (yol.Contains("/Data/Meshes/Vat_") && (ad.EndsWith("_Nrm") || ad.EndsWith("_Teg")))
            {
                var ps = imp.GetPlatformTextureSettings("Standalone");
                if (!ps.overridden || ps.format != TextureImporterFormat.BC7)
                {
                    ps.overridden = true;
                    ps.format = TextureImporterFormat.BC7;
                    ps.maxTextureSize = Mathf.Max(ps.maxTextureSize, 4096);
                    imp.SetPlatformTextureSettings(ps);
                    degisti = true;
                }
            }
            // Arayüz parıltısı gibi sıkıştırılmamış büyük dokular
            if (yol.Contains("/Data/UI/") && imp.textureCompression == TextureImporterCompression.Uncompressed && !yol.Contains("/Data/Meshes/"))
            {
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                degisti = true;
            }
            return degisti;
        }

        static bool Model(string yol, ModelImporter imp)
        {
            bool degisti = false;
            if (imp.importAnimation && imp.animationCompression != ModelImporterAnimationCompression.Optimal)
            {
                imp.animationCompression = ModelImporterAnimationCompression.Optimal;
                degisti = true;
            }
            if (Path.GetFileNameWithoutExtension(yol) == "KulEjderhasi")
            {
                var klipler = imp.clipAnimations;
                if (klipler.Length == 0) klipler = imp.defaultClipAnimations;
                var kalan = klipler.Where(c => EjderhaKliplari.Any(n => c.name.EndsWith(n))).ToArray();
                if (kalan.Length > 0 && kalan.Length < klipler.Length) { imp.clipAnimations = kalan; degisti = true; }
                // Boss tek tane, Animator ile çizilir (VAT değil): ağ sıkıştırması güvenli
                if (imp.meshCompression != ModelImporterMeshCompression.Medium) { imp.meshCompression = ModelImporterMeshCompression.Medium; degisti = true; }
            }
            return degisti;
        }
    }
}
