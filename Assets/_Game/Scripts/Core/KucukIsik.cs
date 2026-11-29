using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Mermi ve bıçak gibi küçük nokta ışıkları: düşük kalitede kapanır.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class KucukIsik : MonoBehaviour
    {
        static readonly List<KucukIsik> all = new List<KucukIsik>();
        Light lt;

        void Awake() => lt = GetComponent<Light>();

        void OnEnable()
        {
            all.Add(this);
            lt.enabled = GorselAyarlar.SmallLights;
        }

        void OnDisable() => all.Remove(this);

        /// <summary>Kalite değişince açık olan bütün küçük ışıkları günceller.</summary>
        public static void Guncelle()
        {
            foreach (var k in all) if (k.lt != null) k.lt.enabled = GorselAyarlar.SmallLights;
        }
    }
}
