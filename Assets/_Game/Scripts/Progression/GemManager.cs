using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Tecrübe kristalleri: düşer, mıknatıs mesafesine girince oyuncuya uçar, toplanınca tecrübe verir.
    /// Her kristal ayrı bir nesne değil; hepsi tür başına toplu çizilir (GPU instancing). Yerdeki kristalin zemin yüksekliği
    /// düşerken bir kez hesaplanır. Çok kristal birikince küçükler yakındakiyle birleşip tek, çok parçalı bir küme olur.
    /// </summary>
    public sealed class GemManager : MonoBehaviour
    {
        const float CollectDistance = 0.9f;
        const float FlyMinSpeed = 14f;
        const int Batch = 1023;

        public static GemManager Instance { get; private set; }

        struct Gem
        {
            public Vector3 pos;
            public float groundY, phase;
            public int value;
            public bool flying;
            public KristalTuru tur;
        }

        readonly List<Gem> live = new List<Gem>();
        readonly Matrix4x4[][] mats = { new Matrix4x4[Batch], new Matrix4x4[Batch], new Matrix4x4[Batch] };
        readonly int[] counts = new int[3];
        Material[] materials;
        Mesh gemMesh, kumeMesh;

        public int Count => live.Count;

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (kumeMesh != null) Destroy(kumeMesh);
            if (materials != null) foreach (var m in materials) if (m != null) Destroy(m);
        }

        void Hazirla(RunConfig cfg)
        {
            gemMesh = cfg.gemMesh;
            var kucuk = new Material(cfg.gemMaterial) { enableInstancing = true };
            var buyuk = new Material(cfg.gemBigMaterial) { enableInstancing = true };
            materials = new[] { kucuk, buyuk, kucuk };
            kumeMesh = KumeMeshi(gemMesh);
        }

        /// <summary>Beş küçük kristal parçası, ortada biri dik, çevresinde eğik duranlar.</summary>
        static Mesh KumeMeshi(Mesh m)
        {
            var parca = new[]
            {
                (new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f), 1f),
                (new Vector3(0.32f, -0.08f, 0.1f), new Vector3(0f, 30f, -28f), 0.7f),
                (new Vector3(-0.3f, -0.1f, 0.14f), new Vector3(0f, 110f, 30f), 0.65f),
                (new Vector3(0.05f, -0.1f, -0.33f), new Vector3(25f, 200f, 0f), 0.7f),
                (new Vector3(-0.12f, -0.14f, 0.36f), new Vector3(-25f, 300f, 0f), 0.55f),
            };
            var ci = new CombineInstance[parca.Length];
            for (int i = 0; i < parca.Length; i++)
                ci[i] = new CombineInstance { mesh = m, transform = Matrix4x4.TRS(parca[i].Item1, Quaternion.Euler(parca[i].Item2), Vector3.one * parca[i].Item3) };
            var k = new Mesh { name = "KristalKume" };
            k.CombineMeshes(ci, true, true);
            k.RecalculateBounds();
            return k;
        }

        public void Drop(Vector3 pos, int value)
        {
            var run = RunManager.Instance;
            if (materials == null) Hazirla(run.Config);
            var tur = KristalKurallari.Tur(value);
            if (live.Count >= KristalKurallari.BirlesmeEsigi && tur == KristalTuru.Kucuk)
            {
                int best = -1;
                float bestD = float.MaxValue;
                for (int i = 0; i < live.Count; i++)
                {
                    var o = live[i];
                    float dx = o.pos.x - pos.x, dz = o.pos.z - pos.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d < bestD && KristalKurallari.Birlesebilir(live.Count, tur, o.tur, o.flying, d)) { best = i; bestD = d; }
                }
                if (best >= 0)
                {
                    var o = live[best];
                    o.value += value;
                    o.tur = KristalTuru.Kume;
                    live[best] = o;
                    return;
                }
            }
            float gy = Zemin.Yukseklik(pos.x, pos.z);
            live.Add(new Gem { pos = new Vector3(pos.x, gy + 0.35f, pos.z), groundY = gy, value = value, flying = false, phase = pos.x, tur = tur });
        }

        /// <summary>Haritadaki bütün kristalleri oyuncuya uçurur.</summary>
        public void AttractAll()
        {
            for (int i = 0; i < live.Count; i++) { var g = live[i]; g.flying = true; live[i] = g; }
        }

        /// <summary>Teşhis için yerdeki kristallerin konumları.</summary>
        public void Positions(List<Vector3> into)
        {
            into.Clear();
            foreach (var g in live) into.Add(g.pos);
        }

        static float Scale(KristalTuru t) => t == KristalTuru.Buyuk ? 1.6f : t == KristalTuru.Kume ? 1.25f : 1.1f;

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            if (run == null || materials == null) return;
            bool play = dt > 0f && !run.IsOver;

            var player = run.Player.transform.position;
            float magnet = run.Stats.MagnetRadius;
            float fly = Mathf.Max(FlyMinSpeed, run.Stats.MoveSpeed * 2.2f);
            float time = Time.time;
            counts[0] = counts[1] = counts[2] = 0;

            for (int i = live.Count - 1; i >= 0; i--)
            {
                var g = live[i];
                if (play)
                {
                    float dx = player.x - g.pos.x, dz = player.z - g.pos.z;
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d < magnet) g.flying = true;
                    if (g.flying && d > 0.0001f)
                    {
                        g.pos.x += dx / d * fly * dt;
                        g.pos.z += dz / d * fly * dt;
                        g.groundY = Zemin.Yukseklik(g.pos.x, g.pos.z);
                    }
                    if (d < CollectDistance)
                    {
                        run.AddXp(run.Stats.GemDoubleChance > 0f && Random.value < run.Stats.GemDoubleChance ? g.value * 2 : g.value);
                        GameAudio.Play("gem", 0.22f, 0.15f, 0.03f, 1.2f);
                        int last = live.Count - 1;
                        live[i] = live[last];
                        live.RemoveAt(last);
                        continue;
                    }
                }
                g.pos.y = g.groundY + 0.35f + Mathf.Sin(time * 4f + g.phase) * 0.1f;
                live[i] = g;
                Ekle((int)g.tur, Matrix4x4.TRS(g.pos, Quaternion.Euler(0f, time * 170f + g.phase * 10f, 0f), Vector3.one * Scale(g.tur)));
            }
            for (int k = 0; k < 3; k++) Ciz(k);
        }

        void Ekle(int k, Matrix4x4 m)
        {
            if (counts[k] == Batch) Ciz(k);
            mats[k][counts[k]++] = m;
        }

        void Ciz(int k)
        {
            if (counts[k] == 0) return;
            var rp = new RenderParams(materials[k])
            {
                shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
                receiveShadows = false,
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 2000f),
            };
            Graphics.RenderMeshInstanced(rp, k == (int)KristalTuru.Kume ? kumeMesh : gemMesh, 0, mats[k], counts[k]);
            counts[k] = 0;
        }
    }
}
