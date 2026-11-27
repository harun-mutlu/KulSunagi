using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Teşhis: son birkaç saniyenin kare sürelerini tutar (fps ölçümü için).</summary>
    public sealed class KareOlcer : MonoBehaviour
    {
        const float Window = 5f;
        readonly Queue<(float t, float dt)> frames = new Queue<(float, float)>();

        void Update()
        {
            float now = Time.realtimeSinceStartup;
            frames.Enqueue((now, Time.unscaledDeltaTime));
            while (frames.Count > 0 && now - frames.Peek().t > Window) frames.Dequeue();
        }

        /// <summary>Ortalama fps, en kötü kare (ms) ve 33 ms'yi aşan kare sayısı.</summary>
        public (float avgFps, float worstMs, int spikes, int count) Rapor()
        {
            float sum = 0f, worst = 0f;
            int spikes = 0;
            foreach (var (_, dt) in frames)
            {
                sum += dt;
                worst = Mathf.Max(worst, dt);
                if (dt > 0.0333f) spikes++;
            }
            return (frames.Count > 0 ? frames.Count / Mathf.Max(sum, 1e-4f) : 0f, worst * 1000f, spikes, frames.Count);
        }
    }
}
