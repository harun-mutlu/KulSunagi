using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Düşmanları doğurur, havuzda tutar, hepsini tek döngüde hareket ettirir; ölümleri ve hasarı yönetir.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class EnemyManager : MonoBehaviour
    {
        public struct EnemyType
        {
            public float hp, speed, damage, radius, sinkStart, removeAt;
            public int xp;
            public float knockbackMul;
        }

        public static readonly EnemyType[] Types =
        {
            new EnemyType { hp = 7f, speed = 3.4f, damage = 6f, radius = 0.6f, xp = 1, knockbackMul = 1f, sinkStart = 1.1f, removeAt = 1.9f },
            new EnemyType { hp = 320f, speed = 2.7f, damage = 22f, radius = 0.9f, xp = 25, knockbackMul = 0.3f, sinkStart = 1.6f, removeAt = 2.6f },
            new EnemyType { hp = 2600f, speed = 2.3f, damage = 35f, radius = 1.6f, xp = 80, knockbackMul = 0f, sinkStart = 2.6f, removeAt = 4.2f },
            new EnemyType { hp = 5f, speed = 5.2f, damage = 5f, radius = 0.55f, xp = 1, knockbackMul = 1.2f, sinkStart = 1.1f, removeAt = 1.9f },   // Haydut
            new EnemyType { hp = 14f, speed = 2.8f, damage = 4f, radius = 0.6f, xp = 3, knockbackMul = 1f, sinkStart = 1.1f, removeAt = 1.9f },    // Büyücü
            new EnemyType { hp = 16f, speed = 3.6f, damage = 7f, radius = 0.85f, xp = 2, knockbackMul = 0.8f, sinkStart = 0.9f, removeAt = 1.6f },  // Örümcek
            new EnemyType { hp = 5f, speed = 4.6f, damage = 4f, radius = 0.5f, xp = 1, knockbackMul = 1.3f, sinkStart = 0.7f, removeAt = 1.3f },    // Yavru örümcek
            new EnemyType { hp = 5f, speed = 6.0f, damage = 4f, radius = 0.55f, xp = 1, knockbackMul = 1.5f, sinkStart = 0.6f, removeAt = 1.2f },   // Uçan böcek
            new EnemyType { hp = 45f, speed = 2.3f, damage = 10f, radius = 1.0f, xp = 5, knockbackMul = 0.4f, sinkStart = 1.2f, removeAt = 2.2f },  // Akrep
            new EnemyType { hp = 9f, speed = 4.7f, damage = 16f, radius = 0.6f, xp = 2, knockbackMul = 1.1f, sinkStart = 0.9f, removeAt = 1.6f },   // Kor Hortlağı (hasar = patlama)
            new EnemyType { hp = 55f, speed = 2.2f, damage = 9f, radius = 0.8f, xp = 6, knockbackMul = 0.35f, sinkStart = 1.2f, removeAt = 2.2f }, // Kalkanlı İskelet
            new EnemyType { hp = 12f, speed = 3.0f, damage = 7f, radius = 0.6f, xp = 3, knockbackMul = 1f, sinkStart = 1.1f, removeAt = 1.9f },    // Okçu İskelet (hasar = ok)
            new EnemyType { hp = 3200f, speed = 2.5f, damage = 18f, radius = 2.3f, xp = 120, knockbackMul = 0f, sinkStart = 3.2f, removeAt = 5f },  // Kül Ejderhası
            new EnemyType { hp = 140f, speed = 2.6f, damage = 14f, radius = 1.0f, xp = 12, knockbackMul = 0.25f, sinkStart = 1.3f, removeAt = 2.4f }, // Kurt Şövalye
            new EnemyType { hp = 290f, speed = 3.3f, damage = 20f, radius = 1.0f, xp = 25, knockbackMul = 0.3f, sinkStart = 1.7f, removeAt = 2.7f },  // Kül Tazısı (elit)
            new EnemyType { hp = 5.6f, speed = 3.2f, damage = 6f, radius = 0.6f, xp = 1, knockbackMul = 1f, sinkStart = 0.7f, removeAt = 1.3f },    // Magma Balçığı
            new EnemyType { hp = 2.5f, speed = 4.4f, damage = 4f, radius = 0.4f, xp = 1, knockbackMul = 1.3f, sinkStart = 0.7f, removeAt = 1.3f },  // Küçük Magma Balçığı
            new EnemyType { hp = 12f, speed = 3.0f, damage = 4f, radius = 0.55f, xp = 3, knockbackMul = 1f, sinkStart = 1.1f, removeAt = 1.9f },   // Kor Ruhu (hasar = ateş topu)
            new EnemyType { hp = 42f, speed = 2.0f, damage = 11f, radius = 1.0f, xp = 6, knockbackMul = 0f, sinkStart = 1.2f, removeAt = 2.2f },   // Obsidyen Golem
            new EnemyType { hp = 290f, speed = 2.6f, damage = 20f, radius = 1.0f, xp = 25, knockbackMul = 0.3f, sinkStart = 1.7f, removeAt = 2.7f },  // Kor Akrebi (elit)
            new EnemyType { hp = 290f, speed = 2.0f, damage = 20f, radius = 1.0f, xp = 25, knockbackMul = 0.3f, sinkStart = 1.7f, removeAt = 2.7f },  // Kor Kraliçesi (elit)
            new EnemyType { hp = 290f, speed = 2.4f, damage = 20f, radius = 1.0f, xp = 25, knockbackMul = 0.3f, sinkStart = 1.7f, removeAt = 2.7f },  // Orman Trolü (elit)
            new EnemyType { hp = 290f, speed = 2.2f, damage = 20f, radius = 1.0f, xp = 25, knockbackMul = 0.3f, sinkStart = 1.7f, removeAt = 2.7f },  // Mantar Devi (elit)
            new EnemyType { hp = 290f, speed = 3.4f, damage = 20f, radius = 1.0f, xp = 25, knockbackMul = 0.3f, sinkStart = 1.7f, removeAt = 2.7f },  // Ayaz Avcısı (elit)
            new EnemyType { hp = 290f, speed = 2.3f, damage = 20f, radius = 1.0f, xp = 25, knockbackMul = 0.3f, sinkStart = 1.7f, removeAt = 2.7f },  // Donmuş Kral (elit)
            new EnemyType { hp = 290f, speed = 3.0f, damage = 20f, radius = 1.0f, xp = 25, knockbackMul = 0.3f, sinkStart = 1.7f, removeAt = 2.7f },  // Kefen Hayaleti (elit)
            new EnemyType { hp = 2600f, speed = 2.3f, damage = 35f, radius = 1.6f, xp = 80, knockbackMul = 0f, sinkStart = 2.6f, removeAt = 4.2f }, // Magma Devi (Kemik Lordu satırı)
            new EnemyType { hp = 290f, speed = 2.6f, damage = 20f, radius = 1.0f, xp = 25, knockbackMul = 0f, sinkStart = 1.7f, removeAt = 2.7f },  // Buz Elementali (Donmuş Mezarlık ara bossu; can ve hasarı elitten)
            new EnemyType { hp = 290f, speed = 2.5f, damage = 20f, radius = 1.0f, xp = 25, knockbackMul = 0.3f, sinkStart = 1.7f, removeAt = 2.7f },  // Ateş Elementali (elit)
        };

        const float ScorpionAttackRange = 3.2f;
        const float ScorpionAttackRadius = 3.6f;
        const float ScorpionAttackWindup = 0.6f;

        const float MageRange = 11f;
        const float MagePreferred = 8.5f;

        /// <summary>Sıradan iskeletin yarıçapı (genel amaçlı hesaplar için).</summary>
        public const float Radius = 0.6f;
        public const float EliteInterval = 60f;
        const float SpawnMin = 27f, SpawnMax = 36f;

        /// <summary>Kameranın gördüğü alanın oyuncuya en yakın kenarı (m): ekran kenarlarından oyuncu yüksekliğindeki düzleme ışın.</summary>
        static float VisibleRadius(Vector3 player)
        {
            var cam = Camera.main;
            if (!cam) return 999f;
            var plane = new Plane(Vector3.up, player);
            float best = 999f;
            for (int k = 0; k < 4; k++)
            {
                var vp = k == 0 ? new Vector3(0f, 0.5f) : k == 1 ? new Vector3(1f, 0.5f) : k == 2 ? new Vector3(0.5f, 0f) : new Vector3(0.5f, 1f);
                var ray = cam.ViewportPointToRay(vp);
                if (!plane.Raycast(ray, out float hit)) continue;
                var q = ray.GetPoint(hit);
                float dd = Mathf.Sqrt((q.x - player.x) * (q.x - player.x) + (q.z - player.z) * (q.z - player.z));
                if (dd < best) best = dd;
            }
            return best;
        }

        public static EnemyManager Instance
 { get; private set; }

        readonly List<Enemy> active = new List<Enemy>();
        readonly List<Enemy> dying = new List<Enemy>();
        readonly List<(Enemy e, float left)> pendingSlams = new List<(Enemy, float)>();
        /// <summary>Kor Kalbi patlamaları: ölüm sırasında zincirleme özyineleme olmasın diye sonraki kareye bırakılır.</summary>
        readonly List<Vector3> killBlasts = new List<Vector3>();
        readonly List<Enemy> blastBuffer = new List<Enemy>(32);
        readonly Stack<Enemy>[] pools = MakePools();

        static Stack<Enemy>[] MakePools()
        {
            // Tür başına iki havuz: türün kendi modeli ve orman görünüşü (RunConfig.Gorunus)
            var p = new Stack<Enemy>[System.Enum.GetValues(typeof(EnemyKind)).Length * 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Stack<Enemy>();
            return p;
        }

        /// <summary>Zamana göre hangi tür doğacak: başta sadece iskelet, sonra çeşitlenir.</summary>
        static RegionId CurrentRegion => RegionDirector.Instance != null ? RegionDirector.Instance.Current : RegionId.KulluOrman;
        static EnemyKind PickKind(float t) => SpawnSchedule.PickKind(CurrentRegion, t, Random.value);
        // Ok hızı 17 → 14, atış arası 2.6 → 3.0: bot testlerinde darbelerin yarısından fazlası uzaktan geliyordu
        const float ArcherRange = 13f, ArcherPreferred = 10f, ArrowSpeed = 14f, ArcherInterval = 3f;
        readonly List<Enemy> pendingBlasts = new List<Enemy>();
        /// <summary>Kor Dolu elitlerin ölüm patlamaları: (yer, kalan süre, hasar).</summary>
        readonly List<(Enemy e, float left)> bearSlams = new List<(Enemy, float)>();
        readonly List<(Enemy e, float left)> queenBroods = new List<(Enemy, float)>();
        readonly List<(Enemy e, float left)> kingSummons = new List<(Enemy, float)>();
        readonly List<(Enemy e, Vector3 from, Vector3 to, float left)> trollRocks = new List<(Enemy, Vector3, Vector3, float)>();
        /// <summary>Mantar Devi'nin zehir bulutları (koşu bitince, bölge değişince temizlenir).</summary>
        public readonly ZehirBulutlari Bulutlar = new ZehirBulutlari();
        float cloudTick;
        static readonly Color Frost = new Color(0.55f, 0.85f, 1f);
        static readonly Color RockDust = new Color(0.62f, 0.52f, 0.4f);
        static readonly Color Poison = new Color(0.55f, 0.85f, 0.3f);
        static readonly Color WraithPhased = new Color(0.3f, 0.35f, 0.45f);
        static readonly Color BearGlow = new Color(0.55f, 0.95f, 1f);
        static readonly Color FireScorch = new Color(0.22f, 0.08f, 0.03f);
        static Color SlamGlow(EnemyKind kind) => kind == EnemyKind.FireElemental ? Ember : BearGlow;
        readonly List<(Vector3 pos, float left, float damage, float radius)> affixBlasts = new List<(Vector3, float, float, float)>();
        readonly List<Enemy> blastHits = new List<Enemy>();
        static readonly Color Ember = new Color(1f, 0.45f, 0.1f);
        readonly SpatialHash grid = new SpatialHash(2f);
        readonly List<Enemy> neighbors = new List<Enemy>(32);
        readonly SpawnAccumulator spawner = new SpawnAccumulator();
        readonly System.Random affixRng = new System.Random();
        float nextElite = EliteInterval;
        bool ilkElitAyarli;
        Transform root;
        int swarmIndex;
        bool swarmWarned;
        float swarmAngle;

        /// <summary>Sürü 3 sn sonra geliyor: ekrana göre yön ve kalabalık.</summary>
        public event System.Action<string, int> SwarmWarning;
        /// <summary>Kaçıncı sürü (0'dan).</summary>
        public int SwarmIndex => swarmIndex;

        public IReadOnlyList<Enemy> Active => active;

        /// <summary>Teşhis: bu noktadan oyuncuya yol alanının verdiği yön ve kalan yürüme mesafesi.</summary>
        public bool YolYonu(Vector3 p, out Vector2 yon, out float yol)
        {
            yon = default; yol = 0f;
            return akis != null && akis.Yon(p, out yon, out yol);
        }
        public SpatialHash Grid => grid;
        int eliteKills;

        void Awake()
        {
            Instance = this;
            KanAyi.Reset();
            root = new GameObject("Dusmanlar").transform;
            // Bütün haritaların yol alanı oyunun başında arka planda hazırlanır: portal geçişi beklemez (eskiden 3-7 sn donuyordu)
            YollariHazirla();
        }

        /// <summary>Haritaların yol alanı: arazi formülü sabit olduğu için uygulama boyunca bir kez, arka planda hesaplanır.</summary>
        static YolAlaniOnbellek<AkisAlani> yollar;

        static AkisAlani YolAlaniKur(HaritaVerisi h)
        {
            AkisAlani a = null;
            Zemin.Haritada(h, () => a = new AkisAlani(ZeminH, RunConfig.ArenaRadius, 1f, Tirmanma.YolEgimi, RunConfig.ArenaRadius - 1f, Tirmanma.TirmanmaSiniri));
            return a;
        }

        static void YollariHazirla()
        {
            yollar ??= new YolAlaniOnbellek<AkisAlani>(YolAlaniKur);
            yollar.Baslat(Zemin.Harita, true);
            foreach (var h in HaritaVerisi.Hepsi) yollar.Baslat(h);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        static readonly ProfilerMarker HareketMk = new ProfilerMarker("Dusman.Hareket");
        static readonly ProfilerMarker KomsuMk = new ProfilerMarker("Dusman.Komsu");
        static readonly ProfilerMarker EngelMk = new ProfilerMarker("Dusman.EngelZemin");
        static readonly ProfilerMarker AkisMk = new ProfilerMarker("Dusman.YolAlani");

        // ---------- yol bulma ----------
        static readonly System.Func<float, float, float> ZeminH = Zemin.Yukseklik;
        AkisAlani akis;
        int akisEngelSurum = -1;
        readonly List<Vector3> akisEngeller = new List<Vector3>();
        /// <summary>Engel çevresinde kapatılan pay (m): mob yarıçapı kadar.</summary>
        const float AkisEngelPayi = 0.6f;
        Vector3 akisHedef = new Vector3(1e6f, 0f, 0f);
        float akisSonraki;
        /// <summary>Yol alanının kapsadığı yürüme mesafesi (m): bütün oynanış alanı (uzun kaya yolları dahil), kimse yolsuz kalmasın.</summary>
        const float AkisMenzil = 700f;
        /// <summary>Son / en uzun yol alanı hesabı (ms), teşhis için.</summary>
        public static float SonYolMs, EnCokYolMs, SonEngelMs;

        /// <summary>
        /// Oyuncu 1 m yer değiştirdiyse, en sık 0,25 sn'de bir yol alanını arka planda yeniler (ana kareyi bekletmez);
        /// arazi ilk çağrıda bir kez taranır.
        /// </summary>
        /// <summary>Harita değişti: yeni haritanın önceden hesaplanmış yol alanına geçilir.</summary>
        public void HaritaDegisti()
        {
            if (BossDirector.Instance) BossDirector.Instance.LavTemizle();
            akis = null;
            akisEngelSurum = -1;
            akisHedef = new Vector3(1e6f, 0f, 0f);
            akisSonraki = 0f;
        }

        void AkisGuncelle(Vector3 player)
        {
            if (akis == null)
            {
                // Hazır değilse sıranın başına alınır; o arada moblar düz yürür, kare beklemez
                akis = yollar.Al(Zemin.Harita);
                if (akis == null) { yollar.Baslat(Zemin.Harita, true); return; }
                akisEngelSurum = -1;
            }
            float dx = player.x - akisHedef.x, dz = player.z - akisHedef.z;
            if (akis.Topla()) { SonYolMs = akis.SonMs; EnCokYolMs = Mathf.Max(EnCokYolMs, SonYolMs); }
            // Kaya, mezar, ağaç: yol alanına kapalı hücre olarak yazılır, değişince alan hemen yenilenir
            if (Engeller.Surum != akisEngelSurum)
            {
                Engeller.Daireler(akisEngeller);
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                bool yazildi = akis.EngelleriYaz(akisEngeller, AkisEngelPayi);
                SonEngelMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000f / System.Diagnostics.Stopwatch.Frequency;
                if (yazildi) { akisEngelSurum = Engeller.Surum; akisHedef = new Vector3(1e6f, 0f, 0f); akisSonraki = 0f; }
            }
            if (dx * dx + dz * dz < 1f || Time.time < akisSonraki) return;
            if (!akis.ArkaPlanda(new Vector2(player.x, player.z), AkisMenzil)) return;
            akisHedef = player;
            akisSonraki = Time.time + 0.25f;
        }
        static readonly ProfilerMarker YerlesMk = new ProfilerMarker("Dusman.Yerles");
        static readonly ProfilerMarker DogumMk = new ProfilerMarker("Dusman.Dogum");

        /// <summary>Teşhis: bu oturumda yeri değiştirilen takılmış mob sayısı.</summary>
        public static int KurtarilanSayisi;

        static bool EkrandaMi(Camera cam, Vector3 p)
        {
            var v = cam.WorldToViewportPoint(p + Vector3.up);
            return v.z > 0f && v.x > -0.05f && v.x < 1.05f && v.y > -0.05f && v.y < 1.05f;
        }

        bool Kurtar(Enemy e, ref Vector3 p)
        {
            var cam = Camera.main;
            if (cam == null || akis == null || EkrandaMi(cam, p)) return false;
            float simdi = akis.Yon(p, out _, out float y0) ? y0 : 1e6f;
            float r = e.radius;
            bool ok = TakilmaKurallari.YeniYer(p, simdi,
                q => akis.Yon(q, out _, out float y) ? (true, y) : (false, 0f),
                q =>
                {
                    if ((RunConfig.ClampToArena(q, r) - q).sqrMagnitude > 1e-4f) return false;
                    var q2 = new Vector2(q.x, q.z);
                    if (Engeller.Sayi > 0 && (Engeller.DisariIt(q2, r) - q2).sqrMagnitude > 1e-4f) return false;
                    return !EkrandaMi(cam, Zemin.Yere(q));
                },
                Random.value * Mathf.PI * 2f, out var yeni);
            if (!ok) return false;
            p = Zemin.Yere(yeni);
            e.fallV = 0f;
            e.knockback = Vector3.zero;
            e.takilmaCapa = p;
            KurtarilanSayisi++;
            return true;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            if (dt <= 0f || run == null || run.IsOver || run.IntroActive) return;

            var bd = BossDirector.Instance;

            DogumMk.Begin();
            var phase = SpawnSchedule.Phase(run.Elapsed, bd != null ? bd.NextBossTime : float.PositiveInfinity, bd != null && bd.HasArrived, bd != null && bd.IsDefeated);
            KanAyi.Tick(run.Elapsed, dt, phase == SpawnPhase.Normal);
            int n = SpawnSchedule.NormalSpawnsIn(phase)
                ? spawner.Tick(dt * KanAyi.SpawnMul * ZorlukKurallari.SpawnMul(run.Difficulty, run.Elapsed), run.Elapsed, active.Count, ZorlukKurallari.MaxAlive(run.Elapsed, run.Difficulty)) : 0;
            for (int i = 0; i < n; i++)
            {
                var kind = PickKind(run.Elapsed);
                var first = Spawn(kind, null);
                // Yarasalar sürü halinde gelir
                if (kind == EnemyKind.Bug)
                    for (int b = 0; b < 3; b++)
                    {
                        var off = Random.insideUnitCircle * 2f;
                        Spawn(EnemyKind.Bug, first.transform.position + new Vector3(off.x, 0f, off.y));
                    }
            }
            if (!ilkElitAyarli) { ilkElitAyarli = true; nextElite = ZorlukKurallari.IlkElit(run.Difficulty); }
            if (phase == SpawnPhase.ElitesOnly && nextElite > run.Elapsed + SpawnSchedule.EliteWindowInterval)
                nextElite = run.Elapsed + 2f; // elit dönemi başladı: ilk elit hemen
            if ((phase == SpawnPhase.Normal || phase == SpawnPhase.ElitesOnly) && run.Elapsed >= nextElite)
            {
                nextElite += (phase == SpawnPhase.ElitesOnly ? SpawnSchedule.EliteWindowInterval : SpawnSchedule.EliteInterval(run.Elapsed)) * ZorlukKurallari.EliteIntervalMul(run.Difficulty);
                var elite = Spawn(EnemyRules.PickElite(CurrentRegion, Random.value), null);
                ApplyAffix(elite, EliteAffixRules.PickMany(run.Elapsed, Random.value, ZorlukKurallari.ExtraAffixes(run.Difficulty), affixRng));
            }

            UpdateSwarm(run, phase);
            UpdateAffixes(run, dt);

            DogumMk.End();
            grid.Clear();
            for (int i = 0; i < active.Count; i++) grid.Insert(active[i]);
            if (killBlasts.Count > 0) KillBlasts(run);

            var player = run.Player.transform.position;
            AkisMk.Begin();
            AkisGuncelle(player);
            AkisMk.End();
            bool playerLow = run.Player.HeightAboveGround < 1.2f;
            float knockDecay = Mathf.Max(0f, 1f - 8f * dt);
            float visibleRadius = VisibleRadius(player);

            HareketMk.Begin();
            for (int i = 0; i < active.Count; i++)
            {
                var e = active[i];
                e.Tick(dt);
                if (e.external) continue;
                var t = e.transform;
                var p = e.pos;
                float dx = player.x - p.x, dz = player.z - p.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < 0.0001f) d = 0.0001f;
                // Yol: düz çizgi uçurumla kesiliyorsa yamaçtan/kaya yolundan dolanır (yarasa uçar)
                if (akis != null && !EnemyRules.IgnoresObstacles(e.kind) && akis.Yon(p, out var yolYon, out float yol) && yol > d * 1.08f + 2f)
                {
                    dx = yolYon.x * d;
                    dz = yolYon.y * d;
                }

                float vx = 0f, vz = 0f;
                bool airborne = false, landed = false;
                bool leaps = EnemyRules.LeapOf(e.kind, out var leap);
                if (e.stun > 0f) e.stun -= dt;
                else if (EnemyRules.IsCaster(e.kind))
                {
                    // Büyücü ve Kor Ruhu: belli mesafede durur, yan yan kayar, büyü atar
                    float toward = d > MageRange ? 1f : d < MagePreferred ? -0.7f : 0f;
                    float side = Mathf.Sin(run.Elapsed * 0.8f + e.phase) * 0.6f;
                    vx = (dx / d * toward - dz / d * side) * e.speed;
                    vz = (dz / d * toward + dx / d * side) * e.speed;
                    e.attackTimer -= dt;
                    if (e.attackTimer <= 0f && d < MageRange + 2f)
                    {
                        e.attackTimer = 3.2f;
                        e.PlayAttack();
                        if (EnemyProjectiles.Instance) EnemyProjectiles.Instance.Fire(p + Vector3.up * 1.3f + new Vector3(dx, 0f, dz) / d * 0.6f, player, EnemyRules.CasterBoltColor(e.kind));
                    }
                }
                else if (EnemyRules.IsScorpion(e.kind))
                {
                    // Akrep: yaklaşır, menzile girince durup kuyruğuyla alan saldırısı yapar (Kor Akrebi geniş vurur, kor yağdırır)
                    bool big = EnemyRules.ScorpionBig(e.kind, e.champion);
                    e.attackTimer -= dt;
                    if (e.attackTimer <= 0f && d < ScorpionAttackRange * EnemyRules.ScorpionReach(big))
                    {
                        e.attackTimer = 3.5f;
                        e.stun = ScorpionAttackWindup + 0.5f;
                        e.PlayAttack();
                        pendingSlams.Add((e, ScorpionAttackWindup));
                        DangerZones.Mark(p, ScorpionAttackRadius * EnemyRules.ScorpionReach(big), ScorpionAttackWindup);
                        if (Effects.Instance) Effects.Instance.Warn(p, ScorpionAttackRadius * EnemyRules.ScorpionReach(big), new Color(1f, 0.45f, 0.15f), ScorpionAttackWindup);
                    }
                    else
                    {
                        vx = dx / d * e.speed; vz = dz / d * e.speed;
                        if (EnemyRules.KorYagmuru.CountFor(e.kind, e.champion) > 0) KorYagmuruTick(e, run, player, d, dt);
                    }
                }
                else if (e.kind == EnemyKind.Archer)
                {
                    // Okçu: uzakta durur, yana kayar, hızlı ve düz ok atar
                    float toward = d > ArcherRange ? 1f : d < ArcherPreferred ? -0.8f : 0f;
                    float side = Mathf.Sin(run.Elapsed * 0.6f + e.phase) * 0.5f;
                    vx = (dx / d * toward - dz / d * side) * e.speed;
                    vz = (dz / d * toward + dx / d * side) * e.speed;
                    e.attackTimer -= dt;
                    if (e.attackTimer <= 0f && d < ArcherRange + 2f)
                    {
                        e.attackTimer = ArcherInterval;
                        e.PlayAttack();
                        var cikis = p + Vector3.up * 1.2f + new Vector3(dx, 0f, dz) / d * 0.6f;
                        var mermi = EnemyProjectiles.Instance;
                        if (mermi && EnemyRules.SporAtar(e.kind, e.havuz % 2)) mermi.FireSpore(cikis, player, e.damage);
                        else if (mermi) mermi.Fire(cikis, player, ArrowSpeed, e.damage, true);
                    }
                }
                else if (e.kind == EnemyKind.Exploder)
                {
                    // Kor Hortlağı: koşar, yakına gelince durur, fitil yanar ve patlar
                    if (e.fuse > 0f)
                    {
                        e.fuse -= dt;
                        if (Mathf.Repeat(e.fuse, 0.18f) < dt) e.Flash();
                        if (e.fuse <= 0f) { e.fuse = -1f; pendingBlasts.Add(e); }
                    }
                    else if (e.fuse == 0f && d < EnemyRules.FuseRange)
                    {
                        e.fuse = EnemyRules.FuseTime;
                        DangerZones.Mark(p, EnemyRules.BlastRadius, EnemyRules.FuseTime);
                        if (Effects.Instance) Effects.Instance.Warn(p, EnemyRules.BlastRadius, Ember, EnemyRules.FuseTime);
                        GameAudio.Play("shock", 0.35f, 0.1f, 0.1f, 0.7f);
                    }
                    else if (e.fuse == 0f) { vx = dx / d * e.speed; vz = dz / d * e.speed; }
                }
                else if (e.kind == EnemyKind.Knight)
                {
                    // Kurt Şövalye: yaklaşır, durup gerilir, sonra kilitlendiği yöne atılır
                    e.attackTimer -= dt;
                    if (e.charge < 0f)
                    {
                        e.charge += dt;
                        if (e.charge >= 0f)
                        {
                            e.chargeDir = new Vector3(dx / d, 0f, dz / d);
                            e.charge = EnemyRules.KnightDashTime;
                            GameAudio.Play("dash", 0.4f, 0.1f, 0.1f, 0.7f);
                        }
                    }
                    else if (e.charge > 0f)
                    {
                        e.charge = Mathf.Max(0f, e.charge - dt);
                        vx = e.chargeDir.x * EnemyRules.KnightDashSpeed;
                        vz = e.chargeDir.z * EnemyRules.KnightDashSpeed;
                        if (Effects.Instance && Mathf.Repeat(e.charge, 0.1f) < dt) Effects.Instance.Burst(p + Vector3.up * 0.3f, new Color(0.35f, 0.3f, 0.4f), 3);
                    }
                    else if (EnemyRules.KnightCanCharge(d, e.attackTimer))
                    {
                        e.attackTimer = EnemyRules.KnightCooldown;
                        e.charge = -EnemyRules.KnightWindup;
                        e.PlayAttack();
                        if (Effects.Instance)
                        {
                            var dir = new Vector3(dx / d, 0f, dz / d);
                            for (int m = 1; m <= 3; m++)
                                Effects.Instance.Warn(p + dir * (m * 2.6f), 0.9f, new Color(0.75f, 0.45f, 1f), EnemyRules.KnightWindup);
                        }
                        var cdir = new Vector3(dx / d, 0f, dz / d);
                        for (int m = 1; m <= 4; m++) DangerZones.Mark(p + cdir * (m * 2.2f), 1.6f, EnemyRules.KnightWindup + EnemyRules.KnightDashTime);
                    }
                    else { vx = dx / d * e.speed; vz = dz / d * e.speed; }
                }
                else if (leaps)
                {
                    // Kül Tazısı ve Ayaz Avcısı: menzile girince gerilir (iniş yeri işaretlenir), sonra oyuncunun yerine sıçrar, inince vurur
                    var glow = e.kind == EnemyKind.FrostStalker ? Frost : Ember;
                    e.attackTimer -= dt;
                    if (e.charge < 0f)
                    {
                        e.charge += dt;
                        if (e.charge >= 0f)
                        {
                            e.leapFrom = p;
                            e.charge = leap.Flight;
                            GameAudio.Play("dash", 0.45f, 0.1f, 0.1f, 0.55f);
                        }
                    }
                    else if (e.charge > 0f)
                    {
                        e.charge = Mathf.Max(0f, e.charge - dt);
                        float k = 1f - e.charge / leap.Flight;
                        var want = Vector3.Lerp(e.leapFrom, e.chargeDir, k);
                        vx = (want.x - p.x) / dt;
                        vz = (want.z - p.z) / dt;
                        airborne = e.charge > 0f;
                        landed = e.charge <= 0f;
                        if (Effects.Instance && Mathf.Repeat(e.charge, 0.08f) < dt) Effects.Instance.Burst(p + Vector3.up * (0.6f + leap.Arc(k)), glow, 3);
                    }
                    else if (leap.CanStart(d, e.attackTimer))
                    {
                        e.attackTimer = leap.Cooldown;
                        e.charge = -leap.Windup;
                        e.chargeDir = leap.Landing(p, player);
                        e.PlayAttack();
                        // Yer halkası en az uyarı süresi görünür (sıçrayış daha kısa sürse de)
                        float warn = Mathf.Max(UyariKurallari.EnAz, leap.Windup + leap.Flight);
                        DangerZones.Mark(e.chargeDir, leap.Radius, warn);
                        if (Effects.Instance) Effects.Instance.Warn(Zemin.EfektNoktasi(e.chargeDir), leap.Radius, glow, warn);
                    }
                    else
                    {
                        float go = EnemyRules.HoundLeap.Approach(d, e.radius) * e.speed;
                        vx = dx / d * go; vz = dz / d * go;
                    }
                }
                else if (e.kind == EnemyKind.ForestTroll)
                {
                    // Orman Trolü: orta mesafede durup kaya fırlatır (iniş yeri oyuncunun o anki yeri), yakında tokmakla vurur
                    e.attackTimer -= dt;
                    if (EnemyRules.TrollRock.CanThrow(d, e.attackTimer) && !run.IsChoosing)
                    {
                        e.attackTimer = EnemyRules.TrollRock.Cooldown;
                        e.stun = EnemyRules.TrollRock.Windup;
                        e.PlayAttack();
                        var target = new Vector3(player.x, 0f, player.z);
                        trollRocks.Add((e, p, target, EnemyRules.TrollRock.Windup + EnemyRules.TrollRock.Flight));
                        DangerZones.Mark(target, EnemyRules.TrollRock.Radius, EnemyRules.TrollRock.WarnTime);
                        if (Effects.Instance) Effects.Instance.Warn(Zemin.EfektNoktasi(target), EnemyRules.TrollRock.Radius, RockDust, EnemyRules.TrollRock.WarnTime);
                    }
                    else { vx = dx / d * e.speed; vz = dz / d * e.speed; }
                }
                else if (e.kind == EnemyKind.MushroomGiant)
                {
                    // Mantar Devi: kovalar, yürüdüğü yere zehir bulutu bırakır
                    vx = dx / d * e.speed; vz = dz / d * e.speed;
                    e.attackTimer -= dt;
                    if (e.attackTimer <= 0f)
                    {
                        e.attackTimer = EnemyRules.MushroomCloud.DropInterval;
                        BulutBirak(new Vector3(p.x, 0f, p.z), EnemyRules.MushroomCloud.Radius, EnemyRules.MushroomCloud.Life, e.damage * EnemyRules.MushroomCloud.TickDamageMul);
                    }
                }
                else if (e.kind == EnemyKind.FrozenKing)
                {
                    // Donmuş Kral: ağır ağır gelir, belli aralıkla gerilip çevresinde yerden iskelet çıkarır
                    e.attackTimer -= dt;
                    if (e.attackTimer <= 0f && !run.IsChoosing)
                    {
                        e.attackTimer = EnemyRules.KingSummon.Interval;
                        e.stun = EnemyRules.KingSummon.Windup;
                        e.PlayAttack();
                        kingSummons.Add((e, EnemyRules.KingSummon.Windup));
                        if (Effects.Instance) Effects.Instance.Warn(Zemin.EfektNoktasi(p), EnemyRules.KingSummon.Ring + 0.8f, Frost, EnemyRules.KingSummon.Windup);
                    }
                    else { vx = dx / d * e.speed; vz = dz / d * e.speed; }
                }
                else if (e.kind == EnemyKind.ShroudWraith)
                {
                    // Kefen Hayaleti: engellerden geçerek süzülür; belli aralıkla soluklaşır, sonra oyuncunun yakınında belirir
                    e.attackTimer -= dt;
                    if (e.phaseTimer > 0f)
                    {
                        e.phaseTimer -= dt;
                        if (e.phaseTimer <= 0f) { HayaletBelir(e, ref p, player); continue; }
                    }
                    else if (e.attackTimer <= 0f && !run.IsChoosing)
                    {
                        e.attackTimer = EnemyRules.WraithPhase.Interval + EnemyRules.WraithPhase.Duration;
                        e.phaseTimer = EnemyRules.WraithPhase.Duration;
                        e.SetTint(WraithPhased);
                        if (Effects.Instance) Effects.Instance.Burst(p + Vector3.up * 1.2f, Frost, 14);
                    }
                    vx = dx / d * e.speed; vz = dz / d * e.speed;
                }
                else if (EnemyRules.YereVurur(e.kind, e.champion))
                {
                    // Ruh Ayısı Devi ve Ateş Elementali: kovalar, yakına gelince yere vurup şok dalgası yayar
                    e.attackTimer -= dt;
                    if (EnemyRules.BearSlam.CanStart(d, e.attackTimer))
                    {
                        e.attackTimer = EnemyRules.BearSlam.Cooldown;
                        e.stun = EnemyRules.BearSlam.Windup + 0.4f;
                        e.PlayAttack();
                        bearSlams.Add((e, EnemyRules.BearSlam.Windup));
                        DangerZones.Mark(p, EnemyRules.BearSlam.Radius, EnemyRules.BearSlam.Windup);
                        if (Effects.Instance)
                        {
                            Effects.Instance.Warn(p, EnemyRules.BearSlam.Radius, SlamGlow(e.kind), EnemyRules.BearSlam.Windup);
                        }
                    }
                    else { vx = dx / d * e.speed; vz = dz / d * e.speed; }
                }
                else if (e.kind == EnemyKind.BlightQueen)
                {
                    // Kor Kraliçesi: ağır ağır yaklaşır, belli aralıkla gerilip çevresine küçük balçıklar döker
                    e.attackTimer -= dt;
                    if (e.attackTimer <= 0f && !run.IsChoosing)
                    {
                        e.attackTimer = EnemyRules.QueenBrood.Interval;
                        e.stun = EnemyRules.QueenBrood.Windup;
                        e.PlayAttack();
                        queenBroods.Add((e, EnemyRules.QueenBrood.Windup));
                        if (Effects.Instance) Effects.Instance.Burst(p + Vector3.up * 1.4f, Ember, 12);
                    }
                    else { vx = dx / d * e.speed; vz = dz / d * e.speed; }
                }
                else if (e.kind == EnemyKind.Bug)
                {
                    // Yarasa: zikzak çizerek dalar
                    float zig = Mathf.Sin(run.Elapsed * 4f + e.phase) * 0.9f;
                    vx = (dx / d - dz / d * zig) * e.speed;
                    vz = (dz / d + dx / d * zig) * e.speed;
                }
                else { vx = dx / d * e.speed; vz = dz / d * e.speed; }

                float cu = EnemyRules.CatchUpFor(e.kind, e.champion, d, visibleRadius);
                vx *= cu; vz *= cu;

                // Geç oyun: bazı sıradan moblar yakına gelince oyuncuya atılır (dönen silah duvarını aşsın)
                if (DengeKurallari.Atilabilir(run.Elapsed, e.champion || EnemyRules.IsElite(e.kind) || EnemyRules.IsBoss(e.kind), e.GetInstanceID()))
                {
                    if (run.Elapsed >= e.atilmaBitis && DengeKurallari.AtilmaBaslar(d, run.Elapsed, e.atilmaHazir))
                    {
                        e.atilmaBitis = run.Elapsed + DengeKurallari.AtilmaSure;
                        e.atilmaHazir = run.Elapsed + DengeKurallari.AtilmaBekleme;
                    }
                    if (run.Elapsed < e.atilmaBitis) { vx *= DengeKurallari.AtilmaHiz; vz *= DengeKurallari.AtilmaHiz; }
                }

                if (e.slow > 0f)

                {
                    e.slow -= dt;
                    float sm = EnemyRules.SlowMul(e.kind, e.champion);
                    vx *= sm;
                    vz *= sm;
                }

                EngelMk.Begin();
                // Aşılmaz engeller: önündeki kayanın/mezarın teğetinden dolanır (yarasalar uçar, geçer)
                if (Engeller.Sayi > 0 && !EnemyRules.IgnoresObstacles(e.kind) && !airborne && !landed)
                {
                    float sp = Mathf.Sqrt(vx * vx + vz * vz);
                    if (sp > 0.01f)
                    {
                        var nd = Engeller.Kacin(new Vector2(p.x, p.z), new Vector2(vx / sp, vz / sp), e.radius);
                        vx = nd.x * sp;
                        vz = nd.y * sp;
                    }
                }

                EngelMk.End();
                KomsuMk.Begin();
                neighbors.Clear();
                grid.Query(p, e.radius * 2f, neighbors);
                for (int k = 0; k < neighbors.Count; k++)
                {
                    var o = neighbors[k];
                    if (o == e) continue;
                    var op = o.pos;
                    float ox = p.x - op.x, oz = p.z - op.z;
                    float od = Mathf.Sqrt(ox * ox + oz * oz);
                    float min = e.radius + o.radius;
                    if (od < min && od > 0.0001f)
                    {
                        // Ağır olan hafif olanı iter, tersi az etkiler.
                        float f = (min - od) / min * 4f * (o.radius / e.radius);
                        vx += ox / od * f;
                        vz += oz / od * f;
                    }
                }

                KomsuMk.End();
                EngelMk.Begin();
                float mx = (vx + e.knockback.x) * dt, mz = (vz + e.knockback.z) * dt;
                // Yokuş yukarı yavaşlar: uçurum yüzüne yavaşça tırmanır (yarasa uçar, düşerken adım kısılmaz)
                if (e.kind != EnemyKind.Bug && !airborne && e.fallV == 0f)
                {
                    var m = Tirmanma.Adim(ZeminH, p, mx, mz, dt);
                    mx = m.x; mz = m.y;
                }
                p.x += mx;
                p.z += mz;
                p = RunConfig.ClampToArena(p, e.radius);
                if (Engeller.Sayi > 0 && !EnemyRules.IgnoresObstacles(e.kind))
                {
                    var q = Engeller.DisariIt(new Vector2(p.x, p.z), e.radius);
                    p.x = q.x; p.z = q.y;
                }
                float zemin = Zemin.Yukseklik(p.x, p.z);
                // Yer birden alçalınca düşer (oyuncunun peşinden uçurumdan atlar)
                p.y = airborne || e.kind == EnemyKind.Bug ? zemin : Tirmanma.Yukseklik(p.y, ref e.fallV, zemin, dt);
                if (airborne) p.y += leap.Arc(1f - e.charge / leap.Flight);
                if (landed) LeapLand(run, e, p, player, playerLow, leap);
                EngelMk.End();
                e.knockback *= knockDecay;
                // Takılan mob: 3 sn ilerleyemeyen ekran dışı mob yolu kısaltan yakın bir noktaya alınır
                if (!EnemyRules.IgnoresObstacles(e.kind) && TakilmaKurallari.Say(ref e.takilmaCapa, ref e.takilmaSure, p, dt, e.stun > 0f || airborne ? 0f : d))
                    Kurtar(e, ref p);
                YerlesMk.Begin();
                e.pos = p;
                if (d > 0.05f && e.stun <= 0f) t.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(dx, 0f, dz), Vector3.up));
                else t.position = p;
                YerlesMk.End();

                if (e.kind != EnemyKind.Exploder && d < e.radius + 0.6f && (playerLow || e.kind == EnemyKind.Bug) && Tirmanma.AyniKatta(p.y, player.y) && EnemyRules.ContactHits(e.kind, airborne) && e.phaseTimer <= 0f && run.Elapsed >= e.nextContact && run.DamagePlayer(e.damage * EnemyRules.ContactMul(e.kind, e.charge)))
                {
                    if (e.kind == EnemyKind.ShroudWraith) run.SlowPlayer(EnemyRules.StalkerLeap.SlowDuration);
                    e.nextContact = run.Elapsed + EnemyRules.ContactCooldown(e.kind, e.champion);
                    // Diken Zırh: vuran düşman aldığın hasarın 5 katını yer (döngü bitince işlenir)
                    if (run.Stats.IsEvolved(PassiveId.Zirh) && run.LastDealt > 0f) thorns.Add((e, run.LastDealt * PasifEvrimInfo.DikenKat));
                }
            }

            HareketMk.End();

            for (int i = 0; i < thorns.Count; i++)
            {
                var (te, td) = thorns[i];
                if (te.index < 0) continue;
                var away = te.pos - player; away.y = 0f;
                // Silah çarpanları ikinci kez binmesin diye hasar çarpanı geri bölünür
                Damage(te, td / Mathf.Max(0.01f, run.Stats.DamageMul), away.sqrMagnitude > 0.01f ? away.normalized * 4f : Vector3.zero);
            }
            thorns.Clear();

            // Kor Hortlağı patlamaları
            for (int i = 0; i < pendingBlasts.Count; i++)
            {
                var b = pendingBlasts[i];
                if (b.index < 0) continue;
                var bp = b.transform.position;
                if ((new Vector2(player.x - bp.x, player.z - bp.z)).magnitude < EnemyRules.BlastRadius && playerLow) run.DamagePlayer(b.damage);
                blastHits.Clear();
                Within(bp, EnemyRules.BlastRadius, blastHits);
                float splash = 18f * SpawnSchedule.HealthMultiplier(run.Elapsed);
                foreach (var o in blastHits)
                    if (o != b && !EnemyRules.IsBoss(o.kind) && o.index >= 0 && EnemyRules.WraithPhase.TakesDamage(o.phaseTimer))
                    {
                        var away = o.transform.position - bp; away.y = 0f;
                        o.hp -= splash * EnemyRules.ArmorMul(o.kind);
                        o.Flash();
                        o.knockback += away.normalized * 8f * KnockMul(o);
                        if (o.hp <= 0f) Kill(o, run);
                    }
                if (Effects.Instance)
                {
                    Effects.Instance.Burst(bp + Vector3.up * 0.6f, Ember, 40);
                    Effects.Instance.Ring(bp + Vector3.up * 0.1f, EnemyRules.BlastRadius, Ember, 0.35f, 0.5f);
                    Effects.Instance.LightFlash(bp + Vector3.up * 1.5f, Ember, 8f, 9f, 0.35f);
                }
                GameAudio.Play("boss_slam", 0.35f, 0.1f, 0.06f, 1.5f);
                FollowCamera.Shake(0.15f);
                Kill(b, run);
            }
            pendingBlasts.Clear();

            // Ruh Ayısı vuruşları: hazırlık dolunca vurur ve şok dalgası bırakır
            for (int i = bearSlams.Count - 1; i >= 0; i--)
            {
                var (s, left) = bearSlams[i];
                left -= dt;
                if (s.index < 0) { bearSlams.RemoveAt(i); continue; }
                if (left > 0f) { bearSlams[i] = (s, left); continue; }
                bearSlams.RemoveAt(i);
                var sp = s.transform.position;
                float slam = s.damage * EnemyRules.BearSlam.DamageMul;
                if ((new Vector2(player.x - sp.x, player.z - sp.z)).magnitude < EnemyRules.BearSlam.Radius && playerLow) run.DamagePlayer(slam);
                Shockwaves.Spawn(sp, EnemyRules.BearSlam.Radius, slam * ShockwaveRules.DamageMul);
                if (Effects.Instance)
                {
                    var glow = SlamGlow(s.kind);
                    Effects.Instance.SparkCircle(sp + Vector3.up * 0.3f, EnemyRules.BearSlam.Radius, glow, 30);
                    Effects.Instance.Burst(sp + Vector3.up * 0.3f, new Color(0.35f, 0.3f, 0.26f), 22);
                    Effects.Instance.LightFlash(sp + Vector3.up * 1.5f, glow, 7f, 10f, 0.3f);
                    // Ateş Elementali'nin yumruğu yerde kor yanığı bırakır
                    if (s.kind == EnemyKind.FireElemental) Effects.Instance.Scorch(sp, EnemyRules.BearSlam.Radius * 0.8f, FireScorch, Ember, 3f);
                }
                GameAudio.Play("boss_slam", 0.6f, 0.08f, 0.08f, 0.9f);
                FollowCamera.Shake(0.22f);
            }

            // Kor Kraliçesi doğurması: gerilme bitince canlı sınırına sığan kadar küçük balçık
            for (int i = queenBroods.Count - 1; i >= 0; i--)
            {
                var (q, left) = queenBroods[i];
                left -= dt;
                if (q.index < 0) { queenBroods.RemoveAt(i); continue; }
                if (left > 0f) { queenBroods[i] = (q, left); continue; }
                queenBroods.RemoveAt(i);
                var qp = q.transform.position;
                int yavru = EnemyRules.SplitRoom(active.Count, run.Elapsed, EnemyRules.QueenBrood.Count, ZorlukKurallari.MaxAlive(run.Elapsed, run.Difficulty));
                float a0 = Random.value * Mathf.PI * 2f;
                for (int k = 0; k < yavru; k++)
                {
                    float a = a0 + k * Mathf.PI * 2f / EnemyRules.QueenBrood.Count;
                    var off = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (EnemyRules.QueenBrood.Spread + q.radius);
                    var child = Spawn(EnemyRules.QueenBrood.Child, RunConfig.ClampToArena(qp + off, 1f));
                    child.knockback = off.normalized * 5f;
                }
                if (Effects.Instance) Effects.Instance.SparkCircle(qp + Vector3.up * 0.3f, EnemyRules.QueenBrood.Spread + q.radius, Ember, 16);
            }

            // Donmuş Kral çağırması: gerilme bitince halkada yerden iskeletler (canlı sınırına sığan kadar)
            for (int i = kingSummons.Count - 1; i >= 0; i--)
            {
                var (kg, left) = kingSummons[i];
                left -= dt;
                if (kg.index < 0) { kingSummons.RemoveAt(i); continue; }
                if (left > 0f) { kingSummons[i] = (kg, left); continue; }
                kingSummons.RemoveAt(i);
                var kp = kg.transform.position;
                int iskelet = EnemyRules.SplitRoom(active.Count, run.Elapsed, EnemyRules.KingSummon.Count, ZorlukKurallari.MaxAlive(run.Elapsed, run.Difficulty));
                float b0 = Random.value * Mathf.PI * 2f;
                for (int k = 0; k < iskelet; k++)
                {
                    float a = b0 + k * Mathf.PI * 2f / EnemyRules.KingSummon.Count;
                    var at = RunConfig.ClampToArena(kp + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (EnemyRules.KingSummon.Ring + kg.radius), 1f);
                    var sk = Spawn(EnemyRules.KingSummon.Child, at);
                    sk.PlaySpawn();
                    if (Effects.Instance) Effects.Instance.Burst(at + Vector3.up * 0.2f, Frost, 8);
                }
            }

            // Trol kayaları: gerilmeden sonra yay çizerek uçar, inince iniş halkasını vurur
            for (int i = trollRocks.Count - 1; i >= 0; i--)
            {
                var (tr, from, to, left) = trollRocks[i];
                left -= dt;
                if (left > 0f)
                {
                    trollRocks[i] = (tr, from, to, left);
                    float k = 1f - left / EnemyRules.TrollRock.Flight;
                    if (k > 0f && Effects.Instance && Mathf.Repeat(left, 0.06f) < dt)
                    {
                        var at = Vector3.Lerp(from, to, k) + Vector3.up * (1.8f + 4f * k * (1f - k) * 4f);
                        Effects.Instance.Burst(at, RockDust, 3);
                    }
                    continue;
                }
                trollRocks.RemoveAt(i);
                float rockDmg = (tr != null ? tr.damage : 0f) * EnemyRules.TrollRock.DamageMul;
                if (playerLow && new Vector2(player.x - to.x, player.z - to.z).magnitude < EnemyRules.TrollRock.Radius) run.DamagePlayer(rockDmg);
                if (Effects.Instance)
                {
                    var g = Zemin.EfektNoktasi(to);
                    Effects.Instance.Burst(g + Vector3.up * 0.3f, RockDust, 22);
                    Effects.Instance.SparkCircle(g + Vector3.up * 0.2f, EnemyRules.TrollRock.Radius, RockDust, 16);
                }
                GameAudio.Play("boss_slam", 0.4f, 0.1f, 0.06f, 1.2f);
                FollowCamera.Shake(0.12f);
            }

            // Zehir bulutları: süre, çizim (seyrek sis), içinde duran oyuncuya aralıklı hasar
            Bulutlar.Tick(dt);
            if (Bulutlar.Count > 0)
            {
                cloudTick -= dt;
                if (cloudTick <= 0f)
                {
                    cloudTick = EnemyRules.MushroomCloud.TickInterval;
                    if (playerLow && Bulutlar.Inside(player, out float zehir)) run.DamagePlayer(zehir);
                    if (Effects.Instance)
                        for (int c = 0; c < Bulutlar.Count; c++)
                        {
                            var bl = Bulutlar[c];
                            var off = Random.insideUnitCircle * bl.radius * 0.8f;
                            Effects.Instance.Burst(bl.pos + new Vector3(off.x, 0.3f, off.y), c % 2 == 0 ? Poison : new Color(0.55f, 0.35f, 0.75f), 3);
                        }
                }
            }

            // Akrep alan saldırıları: hazırlık süresi dolunca vurur
            for (int i = pendingSlams.Count - 1; i >= 0; i--)
            {
                var (s, left) = pendingSlams[i];
                left -= dt;
                if (s.index < 0) { pendingSlams.RemoveAt(i); continue; }
                if (left > 0f) { pendingSlams[i] = (s, left); continue; }
                pendingSlams.RemoveAt(i);
                var sp = s.transform.position;
                if ((new Vector2(player.x - sp.x, player.z - sp.z)).magnitude < ScorpionAttackRadius * EnemyRules.ScorpionReach(EnemyRules.ScorpionBig(s.kind, s.champion)) && playerLow) run.DamagePlayer(s.damage * EnemyRules.ScorpionSlamMul(EnemyRules.ScorpionBig(s.kind, s.champion)));
                if (s.champion && Effects.Instance) Effects.Instance.SparkCircle(sp + Vector3.up * 0.3f, ScorpionAttackRadius * 1.6f, new Color(1f, 0.45f, 0.1f), 24);
                if (Effects.Instance) Effects.Instance.Burst(sp + Vector3.up * 0.3f, new Color(0.5f, 0.38f, 0.26f), 18);
                FollowCamera.Shake(0.08f);
            }

            for (int i = dying.Count - 1; i >= 0; i--)
            {
                var e = dying[i];
                var type = Types[(int)e.kind];
                e.deathTimer += dt;
                // Ölüm animasyonu olmayan modeller yana devrilir
                if (!e.hasDeathAnim) e.transform.rotation = e.deathStartRotation * Quaternion.Euler(0f, 0f, Mathf.Min(1f, e.deathTimer / 0.35f) * 100f);
                if (e.deathTimer > type.sinkStart) e.transform.position += Vector3.down * (1.4f * dt);
                if (e.deathTimer > type.removeAt)
                {
                    e.gameObject.SetActive(false);
                    pools[e.havuz].Push(e);
                    dying.RemoveAt(i);
                }
            }
        }

        /// <summary>Ara bosslar itilmeye çok daha dirençli.</summary>
        static float KnockMul(Enemy e) => Types[(int)e.kind].knockbackMul * (e.champion ? 0.2f : 1f);

        public Enemy Spawn(EnemyKind kind, Vector3? at)
        {
            var run = RunManager.Instance;
            Vector3 pos = at ?? SpawnPoint(run.Player.transform.position, Random.Range(SpawnMin, SpawnMax), Random.Range(0f, Mathf.PI * 2f));

            var region = CurrentRegion;
            int havuz = (int)kind * 2 + run.Config.Gorunus(kind, region);
            var pool = pools[havuz];
            Enemy e;
            if (pool.Count > 0) e = pool.Pop();
            else
            {
                var go = Instantiate(run.Config.PrefabFor(kind, region), root);
                go.SetActive(false);
                e = go.GetComponent<Enemy>();
                e.kind = kind;
                e.havuz = havuz;
            }

            var type = Types[(int)kind];
            float hpMul = SpawnSchedule.HealthMultiplier(run.Elapsed);
            e.transform.SetPositionAndRotation(EnemyRules.IsBoss(kind) ? pos : Zemin.Yere(pos), Quaternion.identity);
            e.hp = e.maxHp = type.hp * (EnemyRules.IsBoss(kind) ? 1f : hpMul) * ZorlukKurallari.DusmanCanMul(kind, run.Difficulty, run.Elapsed)
                * (EnemyRules.IsElite(kind) ? DengeKurallari.SertCan : 1f);
            e.speed = type.speed;
            e.fallV = 0f;
            e.damage = type.damage * (EnemyRules.IsBoss(kind) ? 1f : SpawnSchedule.DamageMultiplier(run.Elapsed));
            if (!EnemyRules.IsBoss(kind) && RegionDirector.Instance != null)
            {
                e.hp = e.maxHp *= RegionInfo.HealthMul(region);
                e.damage *= RegionInfo.DamageMul(region);
                e.speed *= RegionInfo.SpeedMul(region);
            }
            e.radius = type.radius;
            e.xp = type.xp;
            e.knockback = Vector3.zero;
            e.takilmaCapa = e.transform.position;
            e.takilmaSure = 0f;
            e.champion = false;
            e.affix = EliteAffix.None;
            e.trialId = 0;
            e.ClearTint();
            e.nextContact = 0f;
            e.fuse = 0f;
            e.slow = 0f;
            e.atilmaBitis = e.atilmaHazir = 0f;
            e.affixTimer = EnemyRules.KorYagmuru.FirstDelay;
            e.rainTimer = EnemyRules.KorYagmuru.FirstDelay;
            e.charge = 0f;
            e.index = active.Count;
            active.Add(e);
            e.gameObject.SetActive(true);
            float first = EnemyRules.FirstAttackDelay(kind);
            if (first >= 0f) e.attackTimer = first;
            e.GolgeAyarla();
            e.sizeMul = 1f;
            e.transform.localScale = e.baseScale;
            return e;
        }

        /// <summary>
        /// Oyuncunun etrafında sabit uzaklıkta bir doğma noktası: verilen açıdan başlayıp arena içinde kalan ilk yönü seçer.
        /// Kenara sıkışmış oyuncuda düşmanlar yine aynı uzaklıktan, merkez tarafından gelir; asla dibinde doğmaz.
        /// </summary>
        void UpdateSwarm(RunManager run, SpawnPhase phase)
        {
            float at = SwarmSchedule.Time(swarmIndex);
            float t = run.Elapsed;
            if (t < at - SwarmSchedule.Warning) return;
            // Süre atlandıysa ya da boss/elit dönemindeysek bu sürü gelmez
            if (phase != SpawnPhase.Normal || t > at + 2f) { swarmIndex++; swarmWarned = false; return; }
            if (!swarmWarned)
            {
                swarmWarned = true;
                swarmAngle = Random.Range(0f, Mathf.PI * 2f);
                var dir = new Vector3(Mathf.Cos(swarmAngle), 0f, Mathf.Sin(swarmAngle));
                string where = "her yönden";
                if (SwarmSchedule.Shape(swarmIndex) == SwarmShape.Arc)
                {
                    var cam = Camera.main;
                    Vector3 right = Vector3.right, fwd = Vector3.forward;
                    if (cam != null)
                    {
                        right = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
                        fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                    }
                    where = SwarmSchedule.DirectionName(Vector3.Dot(dir, right), Vector3.Dot(dir, fwd));
                }
                SwarmWarning?.Invoke(where, SwarmSchedule.Count(swarmIndex));
            }
            if (t < at) return;
            SpawnSwarm(run);
            swarmIndex++;
            swarmWarned = false;
        }

        void SpawnSwarm(RunManager run)
        {
            int i = swarmIndex;
            var kind = SwarmSchedule.Kind(CurrentRegion, i);
            int count = Mathf.Min(SwarmSchedule.Count(i), ZorlukKurallari.MaxAlive(run.Elapsed, run.Difficulty) + SwarmSchedule.Headroom - active.Count);

            var center = run.Player.transform.position;
            bool ring = SwarmSchedule.Shape(i) == SwarmShape.Ring;
            for (int k = 0; k < count; k++)
            {
                float a, d;
                if (ring) { a = (k + Random.value * 0.5f) / count * Mathf.PI * 2f; d = 21f + Random.value * 4f; }
                else { a = swarmAngle + ((count > 1 ? k / (float)(count - 1) : 0.5f) - 0.5f) * 1.7f + Random.Range(-0.05f, 0.05f); d = 23f + Random.value * 6f; }
                var pos = RunConfig.ClampToArena(center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * d, 1f);
                var e = Spawn(kind, pos);
                e.hp = e.maxHp *= SwarmSchedule.HealthMul;
                e.speed *= SwarmSchedule.SpeedMul;
            }
        }

        public static Vector3 SpawnPoint(Vector3 center, float distance, float angle, float margin = 2f)
        {
            const int Tries = 24;
            float max = RunConfig.ArenaRadius - margin;
            for (int i = 0; i < Tries; i++)
            {
                // Başlangıç açısından iki yana doğru sırayla dener (0, +1, -1, +2, -2 ...)
                int k = (i + 1) / 2 * (i % 2 == 0 ? 1 : -1);
                float a = angle + k * Mathf.PI * 2f / Tries;
                var p = new Vector3(center.x + Mathf.Cos(a) * distance, 0f, center.z + Mathf.Sin(a) * distance);
                if (p.x * p.x + p.z * p.z <= max * max) return p;
            }
            // Hiçbir yön sığmadı (olmamalı): merkeze doğru git
            var toCenter = new Vector3(-center.x, 0f, -center.z);
            if (toCenter.sqrMagnitude < 0.01f) toCenter = Vector3.forward;
            return RunConfig.ClampToArena(new Vector3(center.x, 0f, center.z) + toCenter.normalized * distance, margin);
        }

        readonly List<(Enemy, float)> thorns = new List<(Enemy, float)>();

        public void Damage(Enemy e, float amount, Vector3 knock, SkillId? source = null)
        {
            if (e.index < 0) return;
            if (!EnemyRules.WraithPhase.TakesDamage(e.phaseTimer)) return;
            var run = RunManager.Instance;
            var stats = run.Stats;
            float dmg = amount * stats.DamageMul;
            bool blocked = false;
            if (e.kind == EnemyKind.ShieldBearer && knock.sqrMagnitude > 0.0001f)
            {
                var from = -knock; from.y = 0f;
                if (EnemyRules.ShieldBlocks(source, Vector3.Dot(e.transform.forward, from.normalized))) { dmg *= EnemyRules.ShieldBlock; blocked = true; }
            }
            if (stats.LowHealthDamage > 0f && run.PlayerHealth.Fraction < 0.5f) dmg *= 1f + stats.LowHealthDamage;
            if (stats.BigGameDamage > 0f && EnemyRules.IsBigGame(e.kind, e.champion)) dmg *= 1f + stats.BigGameDamage;
            if (stats.PostDashDamage > 0f && run.Player.DashedWithin(PlayerStats.PostDashWindow)) dmg *= 1f + stats.PostDashDamage;
            if (stats.BloodMoonDamage > 0f && KanAyi.Active) dmg *= 1f + stats.BloodMoonDamage;
            if (stats.AirDamage > 0f && run.Player.HeightAboveGround > PasifEvrimInfo.SuzulmeYukseklik) dmg *= 1f + stats.AirDamage;
            if (stats.DoubleHitChance > 0f && Random.value < stats.DoubleHitChance) dmg *= 2f;
            bool crit = stats.CritChance > 0f && Random.value < stats.CritChance;
            if (crit) dmg *= stats.CritMul;
            dmg *= EliteAffixRules.DamageTakenMul(e.affix);
            dmg *= EnemyRules.ArmorMul(e.kind);
            if (source.HasValue) run.RecordDamage(source.Value, Mathf.Min(dmg, Mathf.Max(e.hp, 0f)));
            run.Leech(Mathf.Min(dmg, Mathf.Max(e.hp, 0f)));
            e.hp -= dmg;
            e.Flash();
            e.knockback += knock * KnockMul(e);
            if (DamageNumbers.Instance) DamageNumbers.Instance.Show(e.transform.position + Vector3.up * (1.8f + e.radius), dmg, crit);
            if (blocked && Effects.Instance) Effects.Instance.Sparks(e.transform.position + Vector3.up * 1.2f + e.transform.forward * 0.6f, new Color(1f, 0.9f, 0.6f), 6);
            if (e.hp <= 0f) { if (source.HasValue) run.RecordKill(source.Value); Kill(e, run); }
            else if (blocked) GameAudio.Play("shield", 0.25f, 0.1f, 0.08f, 1.4f);
            else GameAudio.Play("hit", crit ? 0.5f : 0.3f, 0.15f, 0.05f, crit ? 1.15f : 1f);
        }

        /// <summary>Merkezden dışarı itme (boss gelişi gibi).</summary>
        public void KnockbackArea(Vector3 center, float radius, float force)
        {
            foreach (var e in active)
            {
                if (EnemyRules.IsBoss(e.kind)) continue;
                var d = e.transform.position - center;
                d.y = 0f;
                float m = d.magnitude;
                if (m < radius && m > 0.01f) e.knockback += d / m * force * (1f - m / radius) * KnockMul(e);
            }
        }

        void Kill(Enemy e, RunManager run)
        {
            int i = e.index;
            int last = active.Count - 1;
            active[i] = active[last];
            active[i].index = i;
            active.RemoveAt(last);
            e.index = -1;
            e.external = true;
            e.deathStartRotation = e.transform.rotation;
            e.PlayDeath();
            dying.Add(e);
            if (e.kind == EnemyKind.Minion) GameAudio.Play("death", 0.4f, 0.18f, 0.035f);
            else if (!EnemyRules.IsBoss(e.kind)) GameAudio.Play("elite_death", e.champion ? 1f : 0.75f, 0.06f, 0.05f, e.champion ? 0.8f : 1f);

            var pos = e.transform.position;
            run.AddKill();
            if (e.kind == EnemyKind.MushroomGiant) BulutBirak(new Vector3(pos.x, 0f, pos.z), EnemyRules.MushroomCloud.DeathRadius, EnemyRules.MushroomCloud.DeathLife, e.damage * EnemyRules.MushroomCloud.TickDamageMul);
            if (KulOfkesi.Instance) KulOfkesi.Instance.OnKill(e);
            if (EliteAffixRules.Has(e.affix, EliteAffix.KorDolu))
            {
                affixBlasts.Add((pos, EliteAffixRules.KorDoluDelay, e.damage * EliteAffixRules.KorDoluDamageMul, EliteAffixRules.KorDoluRadius));
                DangerZones.Mark(pos, EliteAffixRules.KorDoluRadius, EliteAffixRules.KorDoluDelay);
                if (Effects.Instance)
                {
                    Effects.Instance.Warn(pos, EliteAffixRules.KorDoluRadius, Ember, EliteAffixRules.KorDoluDelay);
                }
                GameAudio.Play("shock", 0.4f, 0.1f, 0.1f, 0.6f);
            }
            if (run.Stats.KillBlastChance > 0f && Random.value < run.Stats.KillBlastChance && killBlasts.Count < 24) killBlasts.Add(pos);
            if (GemManager.Instance)
            {
                int xp = KanAyiRules.Xp(e.xp, KanAyi.Active);
                if (xp < 5) GemManager.Instance.Drop(pos, xp);
                else
                {
                    int count = Mathf.Min(10, Mathf.Max(3, xp / 4));
                    int each = Mathf.Max(1, xp / count);
                    for (int k = 0; k < count; k++)
                    {
                        var off = Random.insideUnitCircle * (1f + e.radius);
                        GemManager.Instance.Drop(pos + new Vector3(off.x, 0f, off.y), each);
                    }
                }
            }
            int split = EnemyRules.SplitInto(e.kind, out var childKind, e.champion);
            if (split > 0)
            {
                if (run != null) split = EnemyRules.SplitRoom(active.Count, run.Elapsed, split, ZorlukKurallari.MaxAlive(run.Elapsed, run.Difficulty));
                for (int k = 0; k < split; k++)
                {
                    var off = Random.insideUnitCircle.normalized * (e.champion ? 2.5f : 0.9f);
                    var child = Spawn(childKind, pos + new Vector3(off.x, 0f, off.y));
                    child.knockback = new Vector3(off.x, 0f, off.y) * 6f;
                }
            }
            if (Effects.Instance)
            {
                var chunk = e.kind == EnemyKind.Spider || e.kind == EnemyKind.SpiderSmall ? new Color(0.38f, 0.3f, 0.22f)
                          : e.kind == EnemyKind.Bug ? new Color(0.55f, 0.75f, 0.3f)
                          : EnemyRules.IsScorpion(e.kind) ? new Color(0.65f, 0.45f, 0.25f)
                          : e.kind == EnemyKind.Hound ? new Color(0.16f, 0.12f, 0.12f)
                          : e.kind == EnemyKind.MagmaSlime || e.kind == EnemyKind.MagmaSlimeSmall ? new Color(1f, 0.4f, 0.1f) : new Color(0.93f, 0.9f, 0.8f);
                Effects.Instance.Burst(pos + Vector3.up * 0.9f, chunk, EnemyRules.IsElite(e.kind) || EnemyRules.IsBoss(e.kind) ? 40 : 10);
                if (e.kind == EnemyKind.Hound) Effects.Instance.SparkCircle(pos + Vector3.up * 0.3f, 3f, Ember, 18);
                if (e.kind != EnemyKind.Minion) Effects.Instance.Ring(pos + Vector3.up * 0.1f, 4f + e.radius * 2f, new Color(0.8f, 0.5f, 1f), 0.5f);
            }
            if (ChestManager.Instance && (e.champion || EnemyRules.IsElite(e.kind)))
            {
                // Ara boss (türü ne olursa olsun) iki sandık; sıradan elitlerin yalnız her ikincisi (bot testi: bölüm başına 31 eşya birikiyordu)
                int chests = EnemyRules.ChestsOnDeath(e.kind, e.champion, e.champion ? 0 : ++eliteKills);
                if (chests > 0) ChestManager.Instance.Drop(pos);
                if (chests > 1) ChestManager.Instance.Drop(pos + new Vector3(2.5f, 0f, 1.5f));
            }
            if (EnemyRules.IsBoss(e.kind) && BossDirector.Instance) BossDirector.Instance.OnBossKilled(e);
            if (e.champion && RunManager.Instance) RunManager.Instance.AddMiniBossKill();
            if (e.champion && BossDirector.Instance) BossDirector.Instance.OnMiniBossKilled(e);
            if (e.champion && RegionDirector.Instance) RegionDirector.Instance.OnChampionKilled(pos);
        }

        /// <summary>Kül Tazısı inişi: işaretli halkanın içindeki oyuncuya kor patlaması, toz ve kıvılcım.</summary>
        /// <summary>Zehir bulutu bırakır (Dev Mantar yürürken ve ölünce); tehlike halkası da çizilir.</summary>
        void BulutBirak(Vector3 pos, float radius, float life, float damage)
        {
            Bulutlar.Add(pos, radius, life, damage);
            DangerZones.Mark(pos, radius, life);
        }

        /// <summary>Kefen Hayaleti soluklaşma bitince oyuncunun yakınında belirir.</summary>
        void HayaletBelir(Enemy e, ref Vector3 p, Vector3 player)
        {
            var q = RunConfig.ClampToArena(EnemyRules.WraithPhase.ReappearAt(player, Random.value * Mathf.PI * 2f), 2f);
            p = Zemin.Yere(q);
            e.fallV = 0f;
            e.knockback = Vector3.zero;
            e.takilmaCapa = p;
            e.transform.position = p;
            e.pos = p;
            // Soluklaşma rengi kalkar, elit özelliğinin rengi (varsa) geri gelir
            if (e.affix != EliteAffix.None) e.SetTint(EliteAffixRules.Tint(e.affix)); else e.ClearTint();
            if (Effects.Instance) Effects.Instance.Burst(p + Vector3.up * 1.2f, Frost, 18);
        }

        void LeapLand(RunManager run, Enemy e, Vector3 p, Vector3 player, bool playerLow, EnemyRules.LeapParams leap)
        {
            float r = leap.Radius;
            bool frost = e.kind == EnemyKind.FrostStalker;
            var flat = new Vector2(player.x - p.x, player.z - p.z);
            if (playerLow && flat.magnitude < r && run.DamagePlayer(e.damage * leap.DamageMul) && frost) run.SlowPlayer(EnemyRules.StalkerLeap.SlowDuration);
            if (Effects.Instance)
            {
                Effects.Instance.SparkCircle(p + Vector3.up * 0.2f, r, frost ? Frost : Ember, 20);
                Effects.Instance.Burst(p + Vector3.up * 0.4f, new Color(0.3f, 0.25f, 0.22f), 14);
            }
            GameAudio.Play("shock", 0.4f, 0.1f, 0.1f, 0.6f);
        }

        /// <summary>Elite özelliğini uygular: renk, hız, tecrübe.</summary>

        public void ApplyAffix(Enemy e, EliteAffix a)
        {
            e.affix = a;
            if (a == EliteAffix.None) return;
            e.speed *= EliteAffixRules.SpeedMul(a);
            e.xp = Mathf.RoundToInt(e.xp * EliteAffixRules.XpMul);
            e.affixTimer = EliteAffixRules.SummonInterval * 0.5f;
            e.affixPulse = 0f;
            e.SetTint(EliteAffixRules.Tint(a));
        }

        /// <summary>Özellikli elitlerin nabız halkası, Çağırıcı'nın çağırması ve Kor Dolu patlamaları.</summary>
        void UpdateAffixes(RunManager run, float dt)
        {
            var fx = Effects.Instance;
            int count = active.Count;
            for (int i = 0; i < count && i < active.Count; i++)
            {
                var e = active[i];
                if (e.affix == EliteAffix.None) continue;
                var p = e.transform.position;
                e.affixPulse -= dt;
                if (e.affixPulse <= 0f)
                {
                    e.affixPulse = EliteAffixRules.PulseInterval;
                    if (fx) fx.Ring(p + Vector3.up * 0.1f, e.radius + 1.4f, EliteAffixRules.Tint(e.affix), 0.6f, e.radius * 0.6f);
                }
                if (EliteAffixRules.Has(e.affix, EliteAffix.Cagirici) && !e.external)

                {
                    e.affixTimer -= dt;
                    if (e.affixTimer <= 0f)
                    {
                        e.affixTimer = EliteAffixRules.SummonInterval;
                        e.PlayAttack();
                        for (int k = 0; k < EliteAffixRules.SummonCount; k++)
                        {
                            float a = (k + Random.value * 0.5f) / EliteAffixRules.SummonCount * Mathf.PI * 2f;
                            var sp = RunConfig.ClampToArena(p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (e.radius + 1.2f), 1f);
                            Spawn(EnemyKind.Minion, sp);
                            if (fx) fx.Burst(sp + Vector3.up * 0.3f, new Color(0.6f, 1f, 0.6f), 6);
                        }
                        GameAudio.Play("enemy_shot", 0.45f, 0.1f, 0.3f, 0.7f);
                    }
                }
            }

            if (affixBlasts.Count == 0) return;
            var player = run.Player.transform.position;
            bool low = run.Player.HeightAboveGround < 1.2f;
            for (int i = affixBlasts.Count - 1; i >= 0; i--)
            {
                var b = affixBlasts[i];
                b.left -= dt;
                if (b.left > 0f) { affixBlasts[i] = b; continue; }
                affixBlasts.RemoveAt(i);
                if (low && new Vector2(player.x - b.pos.x, player.z - b.pos.z).magnitude < b.radius) run.DamagePlayer(b.damage);
                if (fx)
                {
                    fx.Burst(b.pos + Vector3.up * 0.6f, Ember, 30);
                    fx.Ring(b.pos + Vector3.up * 0.1f, b.radius + 0.5f, Ember, 0.35f, 0.5f);
                    fx.LightFlash(b.pos + Vector3.up * 1.5f, Ember, 8f, 10f, 0.3f);
                }
                GameAudio.Play("boss_slam", 0.4f, 0.1f, 0.06f, 1.4f);
                FollowCamera.Shake(0.15f);
            }
        }

        /// <summary>Kor Akrebi uzaktayken oyuncunun çevresine kor yağdırır (atılarak ya da koşarak kaçılır).</summary>
        void KorYagmuruTick(Enemy e, RunManager run, Vector3 player, float d, float dt)
        {
            e.rainTimer -= dt;
            if (e.rainTimer > 0f || d > EnemyRules.KorYagmuru.Range || run.IsChoosing) return;
            e.rainTimer = EnemyRules.KorYagmuru.Interval;
            e.PlayAttack();
            e.stun = 0.7f;
            float angle = Random.Range(0f, Mathf.PI * 2f);
            var fx = Effects.Instance;
            var ground = new Vector3(player.x, 0f, player.z);
            int count = EnemyRules.KorYagmuru.CountFor(e.kind, e.champion);
            for (int k = 0; k < count; k++)
            {
                var pos = RunConfig.ClampToArena(ground + EnemyRules.KorYagmuru.Offset(k, angle, count), 1f);
                float delay = EnemyRules.KorYagmuru.DelayOf(k);
                affixBlasts.Add((pos, delay, e.damage * EnemyRules.KorYagmuru.DamageMul, EnemyRules.KorYagmuru.Radius));
                DangerZones.Mark(pos, EnemyRules.KorYagmuru.Radius, delay);
                if (fx)
                {
                    fx.Ring(pos + Vector3.up * 0.12f, EnemyRules.KorYagmuru.Radius, Ember, delay, 0.3f);
                    fx.Ring(pos + Vector3.up * 0.11f, EnemyRules.KorYagmuru.Radius, new Color(0.5f, 0.12f, 0.03f), delay, EnemyRules.KorYagmuru.Radius * 0.97f);
                }
            }
            if (fx) fx.Burst(e.transform.position + Vector3.up * 1.5f, new Color(1f, 0.5f, 0.15f), 20);
            GameAudio.Play("boss_slam", 0.3f, 0.1f, 0.05f, 0.7f);
        }

        /// <summary>Bölge geçişi: boss dışındaki bütün düşmanları ödülsüz, sessizce havuza geri koyar.</summary>
        /// <summary>Sahne temizlenirken (portal, harita değişimi) kalan düşman: yalnız büyük boss.</summary>
        public static bool SurvivesDespawn(EnemyKind kind, bool champion) => EnemyRules.IsBoss(kind) && !champion;

        public void DespawnAll()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (i >= active.Count) continue;
                var e = active[i];
                if (SurvivesDespawn(e.kind, e.champion)) continue;
                int last = active.Count - 1;
                active[i] = active[last];
                active[i].index = i;
                active.RemoveAt(last);
                e.index = -1;
                e.gameObject.SetActive(false);
                pools[e.havuz].Push(e);
            }
            foreach (var e in dying) { e.gameObject.SetActive(false); pools[e.havuz].Push(e); }
            dying.Clear();
            affixBlasts.Clear();
            Bulutlar.Clear();
            trollRocks.Clear();
            kingSummons.Clear();
            queenBroods.Clear();
            if (BossDirector.Instance) BossDirector.Instance.LavTemizle();
        }

        /// <summary>Sahadaki bütün düşmanları öldürür (boss düşünce).</summary>
        public void KillAll()
        {
            var run = RunManager.Instance;
            // Örümcekler ölünce yavru doğurur; onlar da listeye eklenir, hepsi bitene kadar sür
            for (int guard = 0; active.Count > 0 && guard < 4000; guard++) Kill(active[active.Count - 1], run);
        }

        /// <summary>Konuma en yakın en fazla <paramref name="count"/> düşmanı yakından uzağa sıralı ekler.</summary>
        /// <summary>Kor Kalbi: biriken ölüm patlamalarını uygular (zincirleme ölümler sonraki kareye kalır).</summary>
        void KillBlasts(RunManager run)
        {
            var list = new List<Vector3>(killBlasts);
            killBlasts.Clear();
            var fx = Effects.Instance;
            float dmg = PlayerStats.KillBlastDamage * run.Stats.DamageMul;
            foreach (var p in list)
            {
                Within(p, PlayerStats.KillBlastRadius, blastBuffer);
                for (int i = 0; i < blastBuffer.Count; i++) if (blastBuffer[i].index >= 0) Damage(blastBuffer[i], dmg, Vector3.zero);
                if (fx)
                {
                    fx.Ring(p + Vector3.up * 0.12f, PlayerStats.KillBlastRadius, new Color(1f, 0.45f, 0.1f), 0.3f, 0.4f);
                    fx.Sparks(p + Vector3.up * 0.4f, new Color(1f, 0.6f, 0.2f), 6);
                }
            }
        }

        /// <summary>En yakın düşmanlar; yalnız atanın bulunduğu yükseklikten erişilenler (uçurum altı/üstü sayılmaz).</summary>
        public void FindNearest(Vector3 from, int count, float maxDistance, List<Enemy> results)
        {
            results.Clear();
            var dists = new float[count];
            float max2 = maxDistance * maxDistance;
            float zemin = Zemin.Yukseklik(from.x, from.z);
            for (int i = 0; i < active.Count; i++)
            {
                var p = active[i].transform.position;
                float dx = p.x - from.x, dz = p.z - from.z, d2 = dx * dx + dz * dz;
                if (d2 > max2) continue;
                if (!Tirmanma.Hedeflenir(zemin, p.y, Mathf.Sqrt(d2))) continue;
                int pos = results.Count;
                while (pos > 0 && dists[pos - 1] > d2) pos--;
                if (pos >= count) continue;
                if (results.Count < count) results.Add(null);
                for (int k = results.Count - 1; k > pos; k--) { results[k] = results[k - 1]; dists[k] = dists[k - 1]; }
                results[pos] = active[i];
                dists[pos] = d2;
            }
        }

        /// <summary>Merkezden yarıçap içindeki canlı düşmanları ekler (yarıçaplarını hesaba katarak).</summary>
        public void Within(Vector3 center, float radius, List<Enemy> results)
        {
            results.Clear();
            foreach (var e in active)
            {
                var p = e.transform.position;
                float dx = p.x - center.x, dz = p.z - center.z, r = radius + e.radius;
                if (dx * dx + dz * dz <= r * r) results.Add(e);
            }
        }

        /// <summary><see cref="Within"/> gibi, ama yalnız ayakları <paramref name="ayak"/> yüksekliğinden erişilen düşmanlar (oyuncu merkezli alanlar).</summary>
        public void WithinAyniKat(Vector3 ayak, float radius, List<Enemy> results)
        {
            results.Clear();
            foreach (var e in active)
            {
                var p = e.transform.position;
                float dx = p.x - ayak.x, dz = p.z - ayak.z, r = radius + e.radius, d2 = dx * dx + dz * dz;
                if (d2 <= r * r && Tirmanma.Hedeflenir(ayak.y, p.y, Mathf.Sqrt(d2))) results.Add(e);
            }
        }
    }
}
