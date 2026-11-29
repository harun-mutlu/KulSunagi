using System;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Pişirilmiş animasyonun bir klibi: dokudaki ilk kare, kare sayısı, oynama süresi.</summary>
    [Serializable]
    public struct VatKlip
    {
        public int bas, kare;
        /// <summary>Bir tam oynatmanın saniyesi (klip uzunluğu / durum hızı).</summary>
        public float sure;
        public bool dongu;
        /// <summary>Koşuya dönüş anı (0-1); eksi ise son karede bekler.</summary>
        public float cikis;
        public bool Var => kare > 0;
    }

    /// <summary>
    /// Bir düşman türünün pişirilmiş animasyonu: birleştirilmiş mesh, her alt mesh için VatLit malzemesi,
    /// köşe konum/normal/teğet dokuları. Klipler: 0 koşu, 1 saldırı, 2 ölüm, 3 doğuş.
    /// </summary>
    public sealed class VatVeri : ScriptableObject
    {
        public const int Kos = 0, Saldiri = 1, Olum = 2, Dogus = 3;

        public Mesh mesh;
        public Material[] malzemeler;
        public VatKlip[] klipler = new VatKlip[4];
        /// <summary>Animasyonun tamamını kapsayan yarıçap (çizim kesmesi için).</summary>
        public float yaricap = 1.5f;
        public Vector3 merkez;
    }

    /// <summary>VAT için saf hesaplar.</summary>
    public static class VatKurallari
    {
        /// <summary>Vuruş parlamasının eklenen parlaklığı; kalan süre oranı (1 = yeni vuruş, 0 = bitti) ile doğrusal söner.</summary>
        public const float ParlamaTepe = 0.45f;
        public static float Parlama(float kalanOran) => ParlamaTepe * Mathf.Clamp01(kalanOran);

        /// <summary>Klibin t saniyesindeki kareler: x = A karesi, y = B karesi, z = aradeğer.</summary>
        public static Vector3 Kare(VatKlip k, float t)
        {
            if (k.kare <= 1 || k.sure <= 0f) return new Vector3(k.bas, k.bas, 0f);
            float u = t / k.sure;
            if (k.dongu)
            {
                float f = Mathf.Repeat(u * k.kare, k.kare);
                int a = Mathf.Min((int)f, k.kare - 1);
                return new Vector3(k.bas + a, k.bas + (a + 1) % k.kare, f - a);
            }
            float g = Mathf.Clamp01(u) * (k.kare - 1);
            int b = Mathf.Min((int)g, k.kare - 1);
            return new Vector3(k.bas + b, k.bas + Mathf.Min(b + 1, k.kare - 1), g - b);
        }

        /// <summary>Tek seferlik klip çıkış anına geldi mi (döngü ve bekleyen klip hiç bitmez).</summary>
        public static bool Bitti(VatKlip k, float t) => !k.dongu && k.cikis >= 0f && k.sure > 0f && t / k.sure >= k.cikis;

        /// <summary>Doku genişliği ve bir karenin kapladığı satır sayısı.</summary>
        public static Vector2Int Yerlesim(int kose)
        {
            int w = Mathf.Clamp(kose, 1, 2048);
            return new Vector2Int(w, (kose + w - 1) / w);
        }

        public static Vector2Int Texel(int vid, int frame, int width, int rows) => new Vector2Int(vid % width, frame * rows + vid / width);

        /// <summary>
        /// Ekranda kapladığı boy oranına göre LOD: her seviye eşiği yarıya iner.
        /// esik büyüdükçe (düşük kalite) kaba seviyeye daha erken geçilir.
        /// </summary>
        public static int Lod(float ekranOrani, float esik, int lodSayisi)
        {
            int l = 0;
            float lim = 0.15f * Mathf.Max(0.01f, esik);
            while (l < lodSayisi - 1 && ekranOrani < lim) { l++; lim *= 0.5f; }
            return l;
        }
    }
}
