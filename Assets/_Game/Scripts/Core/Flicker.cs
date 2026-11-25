using UnityEngine;

namespace KulSunagi
{
    /// <summary>Meşale ışığının titremesi.</summary>
    public sealed class Flicker : MonoBehaviour
    {
        Light lightSource;
        float baseIntensity, seed;

        void Awake()
        {
            lightSource = GetComponentInChildren<Light>();
            if (lightSource) baseIntensity = lightSource.intensity;
            seed = Random.value * 50f;
        }

        void Update()
        {
            if (!lightSource) return;
            float n = Mathf.PerlinNoise(seed, Time.time * 6f);
            lightSource.intensity = baseIntensity * (0.75f + n * 0.5f);
        }
    }
}
