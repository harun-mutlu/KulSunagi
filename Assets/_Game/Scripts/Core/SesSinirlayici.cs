using UnityEngine;

namespace KulSunagi
{
    /// <summary>Ana çıkış sınırlayıcısı: bütün sesler toplanınca tepe -1 dBFS'yi aşmaz, %100 seste de çatlamaz.</summary>
    public static class SinirlayiciKurallari
    {
        public const float Ceiling = 0.89f;
        /// <summary>Kısma anında olur; çözülme yaklaşık 0,3 sn'de tamamlanır.</summary>
        public const float ReleasePerSecond = 3f;

        /// <summary>Araya eklenmiş (interleaved) örnekleri yerinde işler; gain kareler arası taşınır.</summary>
        public static void Process(float[] data, int channels, int sampleRate, ref float gain)
        {
            float rel = ReleasePerSecond / Mathf.Max(1, sampleRate);
            for (int i = 0; i + channels <= data.Length; i += channels)
            {
                float peak = 0f;
                for (int c = 0; c < channels; c++) { float a = Mathf.Abs(data[i + c]); if (a > peak) peak = a; }
                float need = peak * gain > Ceiling ? Ceiling / peak : 1f;
                gain = need < gain ? need : Mathf.Min(1f, gain + rel);
                if (peak * gain > Ceiling) gain = Ceiling / peak;
                for (int c = 0; c < channels; c++) data[i + c] *= gain;
            }
        }
    }

    /// <summary>AudioListener'ın olduğu nesneye eklenir (GameAudio ekler).</summary>
    [RequireComponent(typeof(AudioListener))]
    public sealed class SesSinirlayici : MonoBehaviour
    {
        float gain = 1f;
        int rate;

        void Awake() => rate = AudioSettings.outputSampleRate;

        void OnAudioFilterRead(float[] data, int channels) => SinirlayiciKurallari.Process(data, channels, rate, ref gain);
    }
}
