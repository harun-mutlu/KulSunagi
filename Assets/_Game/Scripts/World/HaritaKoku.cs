using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Bir haritanın dünya kökü (arazi, dekor, sunaklar, otlar). Sahnede her bölgenin ayrı kökü durur; yalnız etkin
    /// bölgeninki açıktır. Portal geçişinde beyaz ekranın arkasında kökler değişir ve <see cref="Zemin.Harita"/> o haritaya döner.
    /// </summary>
    public sealed class HaritaKoku : MonoBehaviour
    {
        public RegionId bolge;

        static readonly List<HaritaKoku> tum = new List<HaritaKoku>();

        /// <summary>Şu an açık olan haritanın kökü (yoksa null).</summary>
        public static Transform Etkin
        {
            get
            {
                Topla();
                foreach (var k in tum) if (k != null && k.gameObject.activeSelf) return k.transform;
                return null;
            }
        }

        /// <summary>Sahnedeki bütün harita kökleri (kapalılar dahil).</summary>
        public static IReadOnlyList<HaritaKoku> Hepsi { get { Topla(); return tum; } }

        static void Topla()
        {
            tum.RemoveAll(k => k == null);
            if (tum.Count > 0) return;
            tum.AddRange(FindObjectsByType<HaritaKoku>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Sifirla() => tum.Clear();

        /// <summary>
        /// Bölgenin haritasını açar: önce zemin verisi değişir (yeni kökün otları ve nesneleri doğru yüksekliği okusun),
        /// sonra eski kök kapanır, yenisi açılır. Kökü olmayan bölgede yalnız veri değişir. Değiştiyse true.
        /// </summary>
        public static bool Etkinlestir(RegionId r)
        {
            Topla();
            HaritaKoku hedef = null;
            foreach (var k in tum) if (k != null && k.bolge == r) hedef = k;
            var veri = HaritaVerisi.For(r);
            bool degisti = Zemin.Harita != veri;
            if (hedef == null) { Zemin.Harita = veri; return degisti; }
            if (hedef.gameObject.activeSelf && !degisti) return false;
            Zemin.Harita = veri;
            foreach (var k in tum) if (k != null && k != hedef && k.gameObject.activeSelf) k.gameObject.SetActive(false);
            hedef.gameObject.SetActive(true);
            return true;
        }
    }
}
