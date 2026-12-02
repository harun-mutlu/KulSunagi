using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Tecrübe kristalleri: düşer, mıknatıs mesafesine girince oyuncuya uçar, toplanınca tecrübe verir.</summary>
    public sealed class GemManager : MonoBehaviour
    {
        const float CollectDistance = 0.9f;
        const float FlyMinSpeed = 14f;

        public static GemManager Instance { get; private set; }

        sealed class Gem
        {
            public Transform t;
            public MeshRenderer r;
            public int value;
            public bool flying;
            public float phase;
        }

        readonly List<Gem> live = new List<Gem>();
        readonly Stack<Gem> pool = new Stack<Gem>();
        Transform root;

        void Awake()
        {
            Instance = this;
            root = new GameObject("Kristaller").transform;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Drop(Vector3 pos, int value)
        {
            var run = RunManager.Instance;
            var g = pool.Count > 0 ? pool.Pop() : Create();
            bool big = value >= 4;
            g.r.sharedMaterial = big ? run.Config.gemBigMaterial : run.Config.gemMaterial;
            g.t.localScale = Vector3.one * (big ? 1.6f : 1.1f);
            g.t.position = Zemin.Yere(pos, 0.45f);
            g.value = value;
            g.flying = false;
            g.phase = pos.x;
            g.t.gameObject.SetActive(true);
            live.Add(g);
        }

        /// <summary>Haritadaki bütün kristalleri oyuncuya uçurur.</summary>
        public void AttractAll()
        {
            foreach (var g in live) g.flying = true;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            if (dt <= 0f || run == null || run.IsOver) return;

            var player = run.Player.transform.position;
            float magnet = run.Stats.MagnetRadius;
            float fly = Mathf.Max(FlyMinSpeed, run.Stats.MoveSpeed * 2.2f);
            float time = Time.time;

            for (int i = live.Count - 1; i >= 0; i--)
            {
                var g = live[i];
                var p = g.t.position;
                float dx = player.x - p.x, dz = player.z - p.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < magnet) g.flying = true;
                if (g.flying && d > 0.0001f)
                {
                    p.x += dx / d * fly * dt;
                    p.z += dz / d * fly * dt;
                }
                p.y = Zemin.Yukseklik(p.x, p.z) + 0.35f + Mathf.Sin(time * 4f + g.phase) * 0.1f;
                g.t.SetPositionAndRotation(p, Quaternion.Euler(0f, time * 170f + g.phase * 10f, 0f));

                if (d < CollectDistance)
                {
                    run.AddXp(run.Stats.GemDoubleChance > 0f && Random.value < run.Stats.GemDoubleChance ? g.value * 2 : g.value);
                GameAudio.Play("gem", 0.22f, 0.15f, 0.03f, 1.2f);
                    g.t.gameObject.SetActive(false);
                    live.RemoveAt(i);
                    pool.Push(g);
                }
            }
        }

        Gem Create()
        {
            var go = new GameObject("Kristal", typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = RunManager.Instance.Config.gemMesh;
            go.transform.SetParent(root);
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return new Gem { t = go.transform, r = r };
        }
    }
}
