using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Düşmanların attığı büyü küreleri (iskelet büyücü).</summary>
    public sealed class EnemyProjectiles : MonoBehaviour
    {
        public const float Speed = 9f;
        public const float Damage = 10f;
        const float Life = 4f;
        static readonly Color Purple = new Color(0.75f, 0.35f, 1f);

        public static EnemyProjectiles Instance { get; private set; }

        sealed class Orb
        {
            public Transform t;
            public TrailRenderer trail;
            public Vector3 velocity;
            public float life, damage;
            public Color color;
            public MeshRenderer renderer;
            public Light light;
            // Spor kesesi: yay çizerek hedef noktaya düşer
            public bool spor;
            public Vector3 bas, hedef;
            public float yas;
        }

        sealed class Bulut { public Vector3 merkez; public float kalan, tik, hasar; }
        readonly List<Bulut> bulutlar = new List<Bulut>();

        readonly List<Orb> live = new List<Orb>();
        readonly Stack<Orb> pool = new Stack<Orb>();
        Transform root;

        void Awake()
        {
            Instance = this;
            root = new GameObject("DusmanBuyuleri").transform;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Uçan bütün büyüleri kaldırır (bölge geçişi).</summary>
        public void Clear()
        {
            foreach (var o in live) { o.t.gameObject.SetActive(false); pool.Push(o); }
            live.Clear();
            bulutlar.Clear();
        }

        static readonly Color ArrowColor = new Color(0.75f, 1f, 0.55f);
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), EmissionId = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock mpb;

        public void Fire(Vector3 from, Vector3 target) => Fire(from, target, Speed, Damage, false);

        /// <summary>Uçan mermi sayısı ve konum/hızları (Oto Oyuncu kaçmak için okur).</summary>
        public int Count => live.Count;
        public void Get(int i, out Vector3 pos, out Vector3 velocity) { pos = live[i].t.position; velocity = live[i].velocity; }

        /// <summary>Ok: hızlı, ince uzun, yeşilimsi; küre: yavaş mor büyü.</summary>
        /// <summary>Verilen renkte büyü küresi (Kor Ruhu ateş topu).</summary>
        public void Fire(Vector3 from, Vector3 target, Color tint) => Fire(from, target, Speed, Damage, false, tint);

        public void Fire(Vector3 from, Vector3 target, float speed, float damage, bool arrow, Color? tint = null)
        {
            GameAudio.Play(arrow ? "dagger" : "enemy_shot", 0.25f, 0.1f, 0.12f, arrow ? 0.7f : 0.8f);
            var o = pool.Count > 0 ? pool.Pop() : Create();
            var dir = target - from;
            dir.y = 0f;
            o.velocity = dir.normalized * speed;
            o.damage = damage;
            o.color = tint ?? (arrow ? ArrowColor : Purple);
            o.t.localScale = arrow ? new Vector3(0.16f, 0.16f, 0.95f) : Vector3.one * 0.45f;
            o.t.rotation = Quaternion.LookRotation(o.velocity.sqrMagnitude > 0.01f ? o.velocity : Vector3.forward, Vector3.up);
            mpb ??= new MaterialPropertyBlock();
            o.renderer.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColorId, o.color);
            mpb.SetColor(EmissionId, o.color * 2.5f);
            o.renderer.SetPropertyBlock(mpb);
            o.trail.startColor = o.color;
            o.trail.endColor = new Color(o.color.r, o.color.g, o.color.b, 0f);
            o.light.color = o.color;
            o.life = Life;
            o.t.position = from;
            o.trail.Clear();
            o.t.gameObject.SetActive(true);
            live.Add(o);
        }

        /// <summary>
        /// Orman Mantarı'nın vuruşu: oyuncunun durduğu yere yay çizen bir spor kesesi atar; düştüğü yer önceden işaretlenir.
        /// Düşünce patlar (tam hasar) ve yerinde kısa süre spor bulutu kalır (içinde durana az hasar).
        /// </summary>
        public void FireSpore(Vector3 from, Vector3 target, float damage)
        {
            GameAudio.Play("enemy_shot", 0.22f, 0.1f, 0.12f, 0.6f);
            var o = pool.Count > 0 ? pool.Pop() : Create();
            target.y = Zemin.Yukseklik(target.x, target.z);
            o.spor = true;
            o.bas = from;
            o.hedef = target;
            o.yas = 0f;
            o.damage = damage;
            o.velocity = Vector3.zero;
            o.color = SporKesesi.Renk;
            o.t.localScale = Vector3.one * 0.55f;
            o.t.rotation = Quaternion.identity;
            mpb ??= new MaterialPropertyBlock();
            o.renderer.GetPropertyBlock(mpb);
            mpb.SetColor(BaseColorId, o.color);
            mpb.SetColor(EmissionId, o.color * 1.6f);
            o.renderer.SetPropertyBlock(mpb);
            o.trail.startColor = o.color;
            o.trail.endColor = new Color(o.color.r, o.color.g, o.color.b, 0f);
            o.light.color = o.color;
            o.life = SporKesesi.Ucus + 0.5f;
            o.t.position = from;
            o.trail.Clear();
            o.t.gameObject.SetActive(true);
            live.Add(o);
            if (Effects.Instance) Effects.Instance.Warn(target, SporKesesi.Yaricap, SporKesesi.Renk, SporKesesi.Ucus);
        }

        void SporDustu(Orb o, RunManager run, Vector3 player)
        {
            var c = o.hedef;
            if (SporKesesi.Icinde(c, player)) run.DamagePlayer(o.damage);
            if (Effects.Instance)
            {
                Effects.Instance.Burst(c + Vector3.up * 0.3f, SporKesesi.Renk, 16);
                Effects.Instance.Ring(c, SporKesesi.Yaricap, SporKesesi.Renk, 0.35f);
                Effects.Instance.Smoke(c, SporKesesi.BulutRengi, 10, 1.5f, SporKesesi.Yaricap * 0.55f);
                // Bulutun kapladığı yer zeminde yeşil bir spor lekesi olarak görünür, bulut bitince solar
                Effects.Instance.Scorch(c, SporKesesi.Yaricap, SporKesesi.LekeRengi, SporKesesi.Renk * 0.6f, SporKesesi.BulutSure + 0.5f);
            }
            bulutlar.Add(new Bulut { merkez = c, kalan = SporKesesi.BulutSure, tik = SporKesesi.BulutAralik, hasar = o.damage * SporKesesi.BulutOrani });
        }

        void BulutlariIslet(float dt, RunManager run, Vector3 player)
        {
            for (int i = bulutlar.Count - 1; i >= 0; i--)
            {
                var b = bulutlar[i];
                b.kalan -= dt;
                b.tik -= dt;
                if (b.tik <= 0f)
                {
                    b.tik += SporKesesi.BulutAralik;
                    if (Effects.Instance) Effects.Instance.Smoke(b.merkez, SporKesesi.BulutRengi, 4, 1.2f, SporKesesi.Yaricap * 0.6f);
                    if (SporKesesi.Icinde(b.merkez, player)) run.DamagePlayer(b.hasar);
                }
                if (b.kalan <= 0f || run.IsOver) bulutlar.RemoveAt(i);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            if (dt <= 0f || run == null) return;
            var player = run.Player.transform.position;
            BulutlariIslet(dt, run, player);
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var o = live[i];
                if (o.spor)
                {
                    o.yas += dt;
                    float t = Mathf.Clamp01(o.yas / SporKesesi.Ucus);
                    o.t.position = SporKesesi.Konum(o.bas, o.hedef, t);
                    bool dustu = t >= 1f;
                    if (dustu) SporDustu(o, run, player);
                    if (dustu || run.IsOver) { o.spor = false; o.t.gameObject.SetActive(false); live.RemoveAt(i); pool.Push(o); }
                    continue;
                }
                // Mermi araziyi izler: yerden sabit yükseklikte uçar; isabet XZ düzleminde
                var np = o.t.position + o.velocity * dt;
                np.y = Zemin.Yukseklik(np.x, np.z) + 1.2f;
                o.t.position = np;
                o.life -= dt;
                float hx = np.x - player.x, hz = np.z - player.z;
                bool hit = hx * hx + hz * hz < 0.9f * 0.9f;
                if (hit)
                {
                    run.DamagePlayer(o.damage);
                    if (Effects.Instance) Effects.Instance.Sparks(o.t.position, o.color, 12);
                }
                if (hit || o.life <= 0f || run.IsOver)
                {
                    o.t.gameObject.SetActive(false);
                    live.RemoveAt(i);
                    pool.Push(o);
                }
            }
        }

        Orb Create()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "BuyuKuresi";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(root);
            go.transform.localScale = Vector3.one * 0.45f;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = RunManager.Instance.Config.enemyOrbMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = RunManager.Instance.Config.trailMaterial;
            trail.time = 0.25f;
            trail.widthCurve = AnimationCurve.EaseInOut(0f, 0.35f, 1f, 0f);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(0.9f, 0.6f, 1f), 0f), new GradientColorKey(Purple, 1f) },
                      new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = g;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Purple;
            light.range = 3f;
            light.intensity = 1.5f;
            go.AddComponent<KucukIsik>();
            return new Orb { t = go.transform, trail = trail, renderer = r, light = light };
        }
    }

    /// <summary>Spor kesesinin ölçüleri (Orman Mantarı).</summary>
    public static class SporKesesi
    {
        public const float Ucus = 1.1f, Tepe = 2.6f, Yaricap = 1.6f;
        public const float BulutSure = 2.5f, BulutAralik = 0.5f, BulutOrani = 0.25f;
        public static readonly Color Renk = new Color(0.86f, 0.9f, 0.32f);
        public static readonly Color BulutRengi = new Color(0.7f, 0.82f, 0.3f, 0.75f);
        public static readonly Color LekeRengi = new Color(0.38f, 0.5f, 0.12f);

        /// <summary>t (0-1) anında kesenin yeri: düz çizgi üstüne yay; t=1'de tam hedefte.</summary>
        public static Vector3 Konum(Vector3 bas, Vector3 hedef, float t) => Vector3.Lerp(bas, hedef, t) + Vector3.up * (4f * Tepe * t * (1f - t));

        /// <summary>Oyuncu patlama/bulut alanında mı (yatay uzaklık).</summary>
        public static bool Icinde(Vector3 merkez, Vector3 oyuncu)
        {
            float x = oyuncu.x - merkez.x, z = oyuncu.z - merkez.z;
            return x * x + z * z <= Yaricap * Yaricap;
        }
    }
}
