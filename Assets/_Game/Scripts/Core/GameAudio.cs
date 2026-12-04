using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Efekt ve müzik çalar. Sesler Resources/Ses altından adla yüklenir; "hit" gibi bir ad hit_1, hit_2… varyantlarından rastgele seçer.
    /// Aynı ses çok sık tetiklenince (yüzlerce düşman) kısılır: ses başına en az aralık ve eşzamanlı sınır var.
    /// Müzik duruma göre kendiliğinden değişir (MuzikKurallari): menü, sırayla savaş parçaları, Kan Ayı, büyük bosslar, zafer ve ölüm.
    /// </summary>
    public sealed class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }

        const int Voices = 16;
        const float MusicLevel = 0.5f;

        readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>();
        readonly Dictionary<AudioClip, float> clipGain = new Dictionary<AudioClip, float>();
        readonly Dictionary<string, float> lastPlay = new Dictionary<string, float>();
        readonly AudioSource[] voices = new AudioSource[Voices];
        readonly string[] voiceId = new string[Voices];
        readonly float[] nominal = new float[Voices];
        float sfxGain = 1f, lastImportant = -10f;
        readonly bool[] crowd = new bool[Voices];
        AudioSource musicA, musicB;
        AudioListener listener;
        string currentTrack;
        float fade = 1f;
        int next, battle;

        // Teşhis sayaçları: en çok eşzamanlı ses, toplam efekt düzeyi tepesi, kesilen ses sayısı
        public static int PeakVoices, Steals, Played;
        public static float PeakSum;
        public string GainSummary()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var kv in clipGain) sb.Append(kv.Key.name).Append(' ').Append(kv.Value.ToString("F2")).Append(' ');
            return sb.ToString();
        }
        public static void ResetStats() { PeakVoices = Steals = Played = 0; PeakSum = 0f; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("Ses");
            DontDestroyOnLoad(go);
            go.AddComponent<GameAudio>();
        }

        void Awake()
        {
            Instance = this;
            for (int i = 0; i < Voices; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].spatialBlend = 0f;
            }
            musicA = MakeMusic();
            musicB = MakeMusic();
        }

        AudioSource MakeMusic()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.ignoreListenerPause = true;
            s.priority = 0;
            s.volume = 0f;
            return s;
        }

        AudioClip[] Get(string id)
        {
            if (clips.TryGetValue(id, out var c)) return c;
            var one = Resources.Load<AudioClip>("Ses/" + id);
            if (one != null) c = new[] { one };
            else
            {
                var list = new List<AudioClip>();
                for (int i = 1; i < 10; i++)
                {
                    var v = Resources.Load<AudioClip>($"Ses/{id}_{i}");
                    if (v == null) break;
                    list.Add(v);
                }
                c = list.ToArray();
                // Sürümler arası yükseklik farkını eşitle (ölçümde hit sürümleri arasında ~14 dB vardı)
                if (c.Length > 1)
                {
                    var loud = new float[c.Length];
                    for (int i = 0; i < c.Length; i++)
                    {
                        var d = new float[c[i].samples * c[i].channels];
                        loud[i] = c[i].GetData(d, 0) ? SesKarisim.Loudness(d, c[i].frequency * c[i].channels) : 0f;
                    }
                    var g = SesKarisim.VariantGains(loud);
                    for (int i = 0; i < c.Length; i++) clipGain[c[i]] = g[i];
                }
            }
            clips[id] = c;
            return c;
        }

        /// <summary>Efekt çalar. pitch: ±rastgele perde, gap: aynı sesin en kısa tekrar aralığı (sn).</summary>
        public static void Play(string id, float volume = 1f, float pitch = 0.08f, float gap = 0.04f, float basePitch = 1f)
        {
            if (Instance != null) Instance.PlayInternal(id, volume, pitch, gap, basePitch);
        }

        void PlayInternal(string id, float volume, float pitch, float gap, float basePitch)
        {
            float now = Time.unscaledTime;
            if (lastPlay.TryGetValue(id, out var last) && now - last < SesKarisim.MinGap(id, gap)) return;
            var c = Get(id);
            if (c.Length == 0) return;
            bool isCrowd = SesKarisim.IsCrowd(id);
            int same = 0, crowdN = 0;
            for (int i = 0; i < Voices; i++)
            {
                if (!voices[i].isPlaying) continue;
                if (voiceId[i] == id) same++;
                if (crowd[i]) crowdN++;
            }
            if (same >= SesKarisim.MaxSame(id)) return;
            if (isCrowd && !SesKarisim.CrowdRoom(crowdN)) return;
            if (SesKarisim.IsImportant(id, volume)) lastImportant = now;
            lastPlay[id] = now;

            // Boş ses bul; yoksa yalnız önemli ses en kısık çalanı keser, kalabalık sesi düşer
            int v = -1;
            for (int i = 0; i < Voices; i++)
            {
                int k = (next + i) % Voices;
                if (!voices[k].isPlaying) { v = k; break; }
            }
            if (v < 0)
            {
                if (!SesKarisim.Steals(volume)) return;
                v = 0;
                for (int i = 1; i < Voices; i++) if (nominal[i] < nominal[v]) v = i;
                Steals++;
            }
            Played++;
            next = (v + 1) % Voices;

            var s = voices[v];
            s.clip = c[Random.Range(0, c.Length)];
            if (clipGain.TryGetValue(s.clip, out var cg)) volume *= cg;
            s.pitch = basePitch * (1f + Random.Range(-pitch, pitch));
            nominal[v] = volume * GameSettings.SfxVolume;
            crowd[v] = isCrowd;
            s.volume = nominal[v] * sfxGain * (isCrowd ? SesKarisim.CrowdDuck(now - lastImportant) : 1f);
            voiceId[v] = id;
            s.Play();
        }

        void Update()
        {
            int n = 0; float sum = 0f, outSum = 0f;
            for (int i = 0; i < Voices; i++) if (voices[i].isPlaying) { n++; sum += nominal[i]; }
            sfxGain = SesKarisim.Smooth(sfxGain, SesKarisim.Gain(sum), Time.unscaledDeltaTime);
            float crowdDuck = SesKarisim.CrowdDuck(Time.unscaledTime - lastImportant);
            for (int i = 0; i < Voices; i++)
                if (voices[i].isPlaying) { voices[i].volume = nominal[i] * sfxGain * (crowd[i] ? crowdDuck : 1f); outSum += voices[i].volume; }
            if (n > PeakVoices) PeakVoices = n;
            if (outSum > PeakSum) PeakSum = outSum;
            if (listener == null)
            {
                listener = FindAnyObjectByType<AudioListener>();
                if (listener != null && !listener.GetComponent<SesSinirlayici>()) listener.gameObject.AddComponent<SesSinirlayici>();
            }
            if (musicA.clip != null && MuzikKurallari.IsBattle(currentTrack)
                && (MuzikKurallari.ShouldAdvance(currentTrack, musicA.time, musicA.clip.length) || (!musicA.isPlaying && fade >= 1f))) battle++;
            string want = DesiredTrack(out float duck);
            if (want != currentTrack)
            {
                currentTrack = want;
                var clip = want != null ? Resources.Load<AudioClip>("Ses/Muzik/" + want) : null;
                // B'ye yeni parça, sonra roller değişir: A her zaman çalan
                (musicA, musicB) = (musicB, musicA);
                musicA.clip = clip;
                musicA.loop = !MuzikKurallari.IsBattle(want);
                musicA.volume = 0f;
                if (clip != null) musicA.Play();
                fade = 0f;
            }
            fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime / 1.6f);
            float target = MusicLevel * GameSettings.MusicVolume * duck;
            musicA.volume = target * fade;
            musicB.volume = Mathf.MoveTowards(musicB.volume, 0f, Time.unscaledDeltaTime * 0.6f);
            if (musicB.isPlaying && musicB.volume <= 0f) musicB.Stop();
        }

        string DesiredTrack(out float duck)
        {
            duck = 1f;
            var run = RunManager.Instance;
            if (run != null && run.Started && !run.IsOver && run.IsPaused) duck = 0.45f;
            var bd = BossDirector.Instance;
            bool started = run != null && run.Started;
            bool big = bd != null && bd.Boss != null;
            return MuzikKurallari.Track(started, started && run.IsOver, started && run.Won, big,
                big && bd.CurrentKind == BossKind.KulEjderhasi, KanAyi.Active, battle);
        }
    }
}
