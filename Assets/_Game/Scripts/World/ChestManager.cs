using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Elitlerden düşen hazine sandıkları: zıplayarak belirir, ışık sütunuyla yerini belli eder, yanına gelince açılıp eşya verir.</summary>
    public sealed class ChestManager : MonoBehaviour
    {
        const float OpenDistance = 2.4f;
        const float PopDuration = 0.55f;
        const float LidDuration = 0.5f;
        static readonly Color Gold = new Color(1f, 0.78f, 0.32f);

        public static ChestManager Instance { get; private set; }

        sealed class Chest
        {
            public Transform t, lid;
            public LineRenderer beam;
            public Light light;
            public float age, openTime = -1f;
            public Vector3 home;
        }

        readonly List<Chest> live = new List<Chest>();

        public int Waiting
        {
            get { int n = 0; foreach (var c in live) if (c.openTime < 0f) n++; return n; }
        }

        /// <summary>Henüz açılmamış sandıkların konumları (minimap için).</summary>
        public void WaitingPositions(List<Vector3> results)
        {
            results.Clear();
            foreach (var c in live) if (c.openTime < 0f) results.Add(c.home);
        }

        /// <summary>Harita değişti: açılmamış sandıklar aynı yerde yeni zemine oturur (lavdaysa başlangıca doğru kayar).</summary>
        public void HaritaDegisti()
        {
            var b = Zemin.Baslangic;
            foreach (var c in live)
            {
                if (c.t == null) continue;
                var p = c.home;
                for (int i = 0; i < 20 && Zemin.LavdaMi(p.x, p.z); i++)
                    p = Vector3.MoveTowards(p, new Vector3(b.x, p.y, b.y), 4f);
                c.home = Zemin.Yere(p);
                c.t.position = c.home;
            }
        }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Drop(Vector3 pos)
        {
            var run = RunManager.Instance;
            if (run == null || run.Config.chestPrefab == null) return;
            pos = Zemin.Yere(RunConfig.ClampToArena(new Vector3(pos.x, 0f, pos.z), 2.5f));
            var go = Instantiate(run.Config.chestPrefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            var c = new Chest { t = go.transform, home = pos, lid = go.transform.Find("Kapak") };
            c.light = go.GetComponentInChildren<Light>();

            var beamGo = new GameObject("IsikSutunu");
            beamGo.transform.SetParent(go.transform, false);
            c.beam = beamGo.AddComponent<LineRenderer>();
            c.beam.sharedMaterial = run.Config.trailMaterial;
            c.beam.useWorldSpace = true;
            c.beam.positionCount = 2;
            c.beam.widthCurve = AnimationCurve.Linear(0f, 0.7f, 1f, 0.1f);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Gold, 0f), new GradientColorKey(Gold, 1f) },
                      new[] { new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0f, 1f) });
            c.beam.colorGradient = g;
            c.beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.localScale = Vector3.zero;
            live.Add(c);
            if (Effects.Instance) Effects.Instance.Ring(pos + Vector3.up * 0.1f, 5f, Gold, 0.5f, 0.5f);
        }

        /// <summary>Kapanmamış sandığın üstündeki parıltının boyu (m).</summary>
        public const float BeamHeight = 2.8f;

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            if (dt <= 0f || run == null) return;
            var player = run.Player.transform.position;
            float time = Time.time;

            for (int i = live.Count - 1; i >= 0; i--)
            {
                var c = live[i];
                c.age += dt;
                // Belirme: küçükten büyüyüp hafifçe zıplar
                float k = Mathf.Clamp01(c.age / PopDuration);
                float s = k < 1f ? 1f + Mathf.Sin(k * Mathf.PI) * 0.35f : 1f;
                c.t.localScale = Vector3.one * Mathf.Min(1f, k * 1.6f) * s * 1.4f;
                c.t.position = c.home + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 1.2f);

                if (c.openTime < 0f)
                {
                    c.beam.SetPosition(0, c.home + Vector3.up * 0.5f);
                    // Kısa parıltı (Harun 2026-12-06): 9 m'lik sütun yukarıdan bakan kamerada ekranı boydan boya kesiyordu
                    c.beam.SetPosition(1, c.home + Vector3.up * (BeamHeight + Mathf.Sin(time * 3f) * 0.25f));
                    if (c.light) c.light.intensity = 3f + Mathf.Sin(time * 4f) * 1f;
                    float dx = player.x - c.home.x, dz = player.z - c.home.z;
                    if (k >= 1f && dx * dx + dz * dz < OpenDistance * OpenDistance && !run.IsOver) Open(c, run);
                    continue;
                }

                float o = (c.age - c.openTime) / LidDuration;
                if (c.lid) c.lid.localRotation = Quaternion.Euler(Mathf.Lerp(0f, -105f, EaseOutBack(Mathf.Clamp01(o))), 0f, 0f);
                if (c.light) c.light.intensity = Mathf.Lerp(9f, 0f, Mathf.Clamp01(o / 4f));
                if (o > 4f)
                {
                    // Açılmış sandık yere gömülüp kaybolur
                    c.t.position = c.home + Vector3.down * ((o - 4f) * 0.8f);
                    if (o > 6f) { Destroy(c.t.gameObject); live.RemoveAt(i); }
                }
            }
        }

        void Open(Chest c, RunManager run)
        {
            c.openTime = c.age;
            c.beam.positionCount = 0;
            var top = c.home + Vector3.up * 1.2f;
            var fx = Effects.Instance;
            if (fx)
            {
                fx.SparkCircle(top, 1f, Gold, 36);
                fx.Burst(top, Gold, 30);
                fx.LightFlash(top, Gold, 10f, 12f, 0.5f);
                fx.Ring(c.home + Vector3.up * 0.1f, 6f, Gold, 0.5f, 0.6f);
            }
            FollowCamera.Shake(0.2f);
            GameAudio.Play("chest_open", 0.8f, 0.05f);
            GameAudio.Play("coins", 0.8f, 0.05f);
            run.QueueReward(ChoiceSource.Treasure, run.RollItem());
        }

        static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }
    }
}
