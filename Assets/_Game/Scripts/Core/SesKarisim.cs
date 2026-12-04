using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Efekt karışımı kuralları. Klipler 0 dB tepeye normalize olduğundan kalabalıkta toplam düzey taşıp cızırdıyordu (ölçüm: ~6 kat).
    /// Toplam düzey bütçeyi aşınca tüm efektler birlikte kısılır; taşma anında hemen, geri açılma yavaş.
    /// </summary>
    public static class SesKarisim
    {
        public const float Budget = 1.4f;
        const float ReleasePerSec = 3f;
        const float StealVolume = 0.6f;

        /// <summary>Çalan efektlerin nominal düzey toplamına göre ortak kazanç.</summary>
        public static float Gain(float sum) => sum <= Budget ? 1f : Budget / sum;

        public static float Smooth(float current, float target, float dt) =>
            target < current ? target : Mathf.MoveTowards(current, target, dt * ReleasePerSec);

        /// <summary>Tüm sesler doluyken yeni ses çalan bir sesi kesebilir mi (kesmek tık sesi yapar; kalabalık sesleri düşer).</summary>
        public static bool Steals(float volume) => volume >= StealVolume;

        public const float MaxVariantGain = 3f;

        // Yoğunluk dengesi: kalabalıkta sürekli tıkırtı kafa ağırtır; sık sesler seyrek ve az, önemli sesler öne çıkar.
        public const float CrowdGap = 0.09f, DuckLevel = 0.45f;
        public const int CrowdVoices = 6;
        const float DuckHold = 0.35f, DuckRelease = 0.45f;
        static readonly System.Collections.Generic.HashSet<string> Crowd =
            new System.Collections.Generic.HashSet<string> { "hit", "death", "gem", "dagger", "axe", "enemy_shot", "zap" };

        public static bool IsCrowd(string id) => Crowd.Contains(id);
        public static int MaxSame(string id) => IsCrowd(id) ? 2 : 3;
        public static float MinGap(string id, float requested) => IsCrowd(id) ? Mathf.Max(requested, CrowdGap) : requested;
        /// <summary>Çalan kalabalık sesi sayısına göre yenisine yer var mı.</summary>
        public static bool CrowdRoom(int playingCrowd) => playingCrowd < CrowdVoices;
        /// <summary>Kalabalığı kısan önemli ses: kalabalık sesi olmayan ve yüksek çalınan.</summary>
        public static bool IsImportant(string id, float volume) => !IsCrowd(id) && volume >= StealVolume;
        /// <summary>Önemli sesten bu yana geçen süreye göre kalabalık seslerinin kazancı.</summary>
        public static float CrowdDuck(float sinceImportant)
        {
            if (sinceImportant <= DuckHold) return DuckLevel;
            float t = Mathf.Clamp01((sinceImportant - DuckHold) / DuckRelease);
            return Mathf.Lerp(DuckLevel, 1f, t);
        }

        /// <summary>Klibin algılanan yüksekliği: 50 ms'lik pencereler içindeki en yüksek RMS (sessiz kuyruk ölçümü düşürmez).</summary>
        public static float Loudness(float[] samples, int rate)
        {
            int w = Mathf.Max(1, rate / 20);
            float best = 0f;
            for (int start = 0; start < samples.Length; start += w / 2)
            {
                int end = Mathf.Min(samples.Length, start + w);
                double sq = 0;
                for (int i = start; i < end; i++) sq += samples[i] * samples[i];
                float rms = (float)System.Math.Sqrt(sq / Mathf.Max(1, end - start));
                if (rms > best) best = rms;
                if (end == samples.Length) break;
            }
            return best;
        }

        /// <summary>Aynı sesin sürümlerini ortanca yükseklikte buluşturan kazançlar (sınırlı; sessiz klip 1).</summary>
        public static float[] VariantGains(float[] loudness)
        {
            var g = new float[loudness.Length];
            var live = new System.Collections.Generic.List<float>();
            foreach (var l in loudness) if (l > 1e-6f) live.Add(l);
            live.Sort();
            float median = live.Count == 0 ? 0f
                : live.Count % 2 == 1 ? live[live.Count / 2] : 0.5f * (live[live.Count / 2 - 1] + live[live.Count / 2]);
            for (int i = 0; i < g.Length; i++)
                g[i] = loudness[i] > 1e-6f ? Mathf.Clamp(median / loudness[i], 1f / MaxVariantGain, MaxVariantGain) : 1f;
            return g;
        }
    }
}
