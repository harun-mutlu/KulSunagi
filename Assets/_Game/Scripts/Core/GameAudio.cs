using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Efekt ve müzik çalar. Sesler Resources/Ses altından adla yüklenir; "hit" gibi bir ad hit_1, hit_2… varyantlarından rastgele seçer.
    /// Aynı ses çok sık tetiklenince (yüzlerce düşman) kısılır: ses başına en az aralık ve eşzamanlı sınır var.
    /// Müzik duruma göre kendiliğinden değişir: seçim ekranı → menü, koşu → savaş, boss sahada → boss.
    /// </summary>
    public sealed class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }

        const int Voices = 28;
        const int MaxSame = 4;
        const float MusicLevel = 0.5f;

        readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>();
        readonly Dictionary<string, float> lastPlay = new Dictionary<string, float>();
        readonly AudioSource[] voices = new AudioSource[Voices];
        readonly string[] voiceId = new string[Voices];
        AudioSource musicA, musicB;
        string currentTrack;
        float fade = 1f;
        int next;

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
            if (lastPlay.TryGetValue(id, out var last) && now - last < gap) return;
            var c = Get(id);
            if (c.Length == 0) return;
            int same = 0;
            for (int i = 0; i < Voices; i++) if (voices[i].isPlaying && voiceId[i] == id) same++;
            if (same >= MaxSame) return;
            lastPlay[id] = now;

            // Boş ses bul; yoksa sıradakini kes
            int v = -1;
            for (int i = 0; i < Voices; i++)
            {
                int k = (next + i) % Voices;
                if (!voices[k].isPlaying) { v = k; break; }
            }
            if (v < 0) v = next;
            next = (v + 1) % Voices;

            var s = voices[v];
            s.clip = c[Random.Range(0, c.Length)];
            s.pitch = basePitch * (1f + Random.Range(-pitch, pitch));
            s.volume = volume * GameSettings.SfxVolume;
            voiceId[v] = id;
            s.Play();
        }

        void Update()
        {
            string want = DesiredTrack(out float duck);
            if (want != currentTrack)
            {
                currentTrack = want;
                var clip = want != null ? Resources.Load<AudioClip>("Ses/Muzik/" + want) : null;
                // B'ye yeni parça, sonra roller değişir: A her zaman çalan
                (musicA, musicB) = (musicB, musicA);
                musicA.clip = clip;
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

        static string DesiredTrack(out float duck)
        {
            duck = 1f;
            var run = RunManager.Instance;
            if (run == null || !run.Started) return "menu";
            if (run.IsOver) { duck = 0.35f; return run.Won ? "menu" : "menu"; }
            if (run.IsPaused) duck = 0.45f;
            var bd = BossDirector.Instance;
            if (bd != null && bd.Boss != null) return "boss";
            return "savas";
        }
    }
}
