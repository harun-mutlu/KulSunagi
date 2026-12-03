using System.IO;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>İndirilen canavar dokularını piksel piksel yeniden renklendirir (ton, doygunluk, ışıma haritası).</summary>
    public static class DokuIsleme
    {
        /// <summary>
        /// <paramref name="kaynak"/> dokusunu okuyup her piksele <paramref name="f"/> uygular, yanına "&lt;ad&gt;&lt;ek&gt;.png" yazar ve döndürür.
        /// Kaynak her zaman özgün dosyadır; çıktı üstüne yazılır, tekrar çalıştırmak tonu katlamaz.
        /// </summary>
        public static Texture2D Isle(string kaynak, System.Func<Color, Color> f, string ek = "_islenmis", int enBuyuk = 1024)
        {
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!src.LoadImage(File.ReadAllBytes(kaynak))) throw new System.Exception("Doku okunamadı: " + kaynak);
            var px = src.GetPixels();
            for (int i = 0; i < px.Length; i++)
            {
                var c = f(px[i]);
                c.a = px[i].a;
                px[i] = c;
            }
            src.SetPixels(px);
            string hedef = $"{Path.GetDirectoryName(kaynak).Replace('\\', '/')}/{Path.GetFileNameWithoutExtension(kaynak)}{ek}.png";
            File.WriteAllBytes(hedef, src.EncodeToPNG());
            Object.DestroyImmediate(src);
            AssetDatabase.ImportAsset(hedef, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(hedef);
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = true;
            imp.maxTextureSize = enBuyuk;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(hedef);
        }

        /// <summary>Kaynak PNG'yi yerinde <paramref name="enBuyuk"/> piksele küçültür (ham veri, renk uzayı dönüşümü yok). Küçükse dokunmaz.</summary>
        public static bool Kucult(string yol, int enBuyuk)
        {
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            if (!src.LoadImage(File.ReadAllBytes(yol))) throw new System.Exception("Doku okunamadı: " + yol);
            if (src.width <= enBuyuk && src.height <= enBuyuk) { Object.DestroyImmediate(src); return false; }
            float k = enBuyuk / (float)Mathf.Max(src.width, src.height);
            int w = Mathf.RoundToInt(src.width * k), h = Mathf.RoundToInt(src.height * k);
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            src.filterMode = FilterMode.Bilinear;
            Graphics.Blit(src, rt);
            var onceki = RenderTexture.active;
            RenderTexture.active = rt;
            var dst = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            dst.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            dst.Apply();
            RenderTexture.active = onceki;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(yol, dst.EncodeToPNG());
            Object.DestroyImmediate(src);
            Object.DestroyImmediate(dst);
            AssetDatabase.ImportAsset(yol, ImportAssetOptions.ForceUpdate);
            return true;
        }

        /// <summary>Gri ile renk arasında: 0 tamamen gri, 1 aynı renk.</summary>
        public static Color Doygunluk(Color c, float k)
        {
            float g = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
            return new Color(Mathf.Lerp(g, c.r, k), Mathf.Lerp(g, c.g, k), Mathf.Lerp(g, c.b, k), c.a);
        }

        public static Color Carp(Color c, Color t) => new Color(Mathf.Clamp01(c.r * t.r), Mathf.Clamp01(c.g * t.g), Mathf.Clamp01(c.b * t.b), c.a);

        public static float Parlaklik(Color c) => c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
    }
}
