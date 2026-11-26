using System.Collections.Generic;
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

        public static EnemyManager Instance { get; private set; }

        readonly List<Enemy> active = new List<Enemy>();
        readonly List<Enemy> dying = new List<Enemy>();
        readonly List<(Enemy e, float left)> pendingSlams = new List<(Enemy, float)>();
        /// <summary>Kor Kalbi patlamaları: ölüm sırasında zincirleme özyineleme olmasın diye sonraki kareye bırakılır.</summary>
        readonly List<Vector3> killBlasts = new List<Vector3>();
        readonly List<Enemy> blastBuffer = new List<Enemy>(32);
        readonly Stack<Enemy>[] pools = MakePools();

        static Stack<Enemy>[] MakePools()
        {
            var p = new Stack<Enemy>[System.Enum.GetValues(typeof(EnemyKind)).Length];
            for (int i = 0; i < p.Length; i++) p[i] = new Stack<Enemy>();
            return p;
        }

        /// <summary>Zamana göre hangi tür doğacak: başta sadece iskelet, sonra çeşitlenir.</summary>
        static EnemyKind PickKind(float t) => SpawnSchedule.PickKind(t, Random.value);
        // Ok hızı 17 → 14, atış arası 2.6 → 3.0: bot testlerinde darbelerin yarısından fazlası uzaktan geliyordu
        const float ArcherRange = 13f, ArcherPreferred = 10f, ArrowSpeed = 14f, ArcherInterval = 3f;
        readonly List<Enemy> pendingBlasts = new List<Enemy>();
        readonly List<Enemy> blastHits = new List<Enemy>();
        static readonly Color Ember = new Color(1f, 0.45f, 0.1f);
        readonly SpatialHash grid = new SpatialHash(2f);
        readonly List<Enemy> neighbors = new List<Enemy>(32);
        readonly SpawnAccumulator spawner = new SpawnAccumulator();
        float nextElite = EliteInterval;
        Transform root;
        int swarmIndex;
        bool swarmWarned;
        float swarmAngle;

        /// <summary>Sürü 3 sn sonra geliyor: ekrana göre yön ve kalabalık.</summary>
        public event System.Action<string, int> SwarmWarning;
        /// <summary>Kaçıncı sürü (0'dan).</summary>
        public int SwarmIndex => swarmIndex;

        public IReadOnlyList<Enemy> Active => active;
        public SpatialHash Grid => grid;
        int eliteKills;

        void Awake()
        {
            Instance = this;
            root = new GameObject("Dusmanlar").transform;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            if (dt <= 0f || run == null || run.IsOver) return;

            var bd = BossDirector.Instance;
            var phase = SpawnSchedule.Phase(run.Elapsed, bd != null ? bd.NextBossTime : float.PositiveInfinity, bd != null && bd.HasArrived, bd != null && bd.IsDefeated);
            int n = phase == SpawnPhase.Normal ? spawner.Tick(dt, run.Elapsed, active.Count)
                : phase == SpawnPhase.Boss && run.Mode == RunMode.Sonsuz ? spawner.Tick(dt * SpawnSchedule.EndlessBossAdds, run.Elapsed, active.Count) : 0;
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
            if (phase == SpawnPhase.ElitesOnly && nextElite > run.Elapsed + SpawnSchedule.EliteWindowInterval)
                nextElite = run.Elapsed + 2f; // elit dönemi başladı: ilk elit hemen
            if ((phase == SpawnPhase.Normal || phase == SpawnPhase.ElitesOnly) && run.Elapsed >= nextElite)
            {
                nextElite += phase == SpawnPhase.ElitesOnly ? SpawnSchedule.EliteWindowInterval : SpawnSchedule.EliteInterval(run.Elapsed);
                Spawn(EnemyKind.Elite, null);
            }

            UpdateSwarm(run, phase);

            grid.Clear();
            for (int i = 0; i < active.Count; i++) grid.Insert(active[i]);
            if (killBlasts.Count > 0) KillBlasts(run);

            var player = run.Player.transform.position;
            bool playerLow = run.Player.HeightAboveGround < 1.2f;
            float knockDecay = Mathf.Max(0f, 1f - 8f * dt);

            for (int i = 0; i < active.Count; i++)
            {
                var e = active[i];
                e.Tick(dt);
                if (e.external) continue;
                var t = e.transform;
                var p = t.position;
                float dx = player.x - p.x, dz = player.z - p.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < 0.0001f) d = 0.0001f;

                float vx = 0f, vz = 0f;
                if (e.stun > 0f) e.stun -= dt;
                else if (e.kind == EnemyKind.Mage)
                {
                    // Büyücü: belli mesafede durur, yan yan kayar, büyü atar
                    float toward = d > MageRange ? 1f : d < MagePreferred ? -0.7f : 0f;
                    float side = Mathf.Sin(run.Elapsed * 0.8f + e.phase) * 0.6f;
                    vx = (dx / d * toward - dz / d * side) * e.speed;
                    vz = (dz / d * toward + dx / d * side) * e.speed;
                    e.attackTimer -= dt;
                    if (e.attackTimer <= 0f && d < MageRange + 2f)
                    {
                        e.attackTimer = 3.2f;
                        e.PlayAttack();
                        if (EnemyProjectiles.Instance) EnemyProjectiles.Instance.Fire(p + Vector3.up * 1.3f + new Vector3(dx, 0f, dz) / d * 0.6f, player);
                    }
                }
                else if (e.kind == EnemyKind.Scorpion)
                {
                    // Akrep: yaklaşır, menzile girince durup kuyruğuyla alan saldırısı yapar
                    e.attackTimer -= dt;
                    if (e.attackTimer <= 0f && d < ScorpionAttackRange * EnemyRules.ScorpionReach(e.champion))
                    {
                        e.attackTimer = 3.5f;
                        e.stun = ScorpionAttackWindup + 0.5f;
                        e.PlayAttack();
                        pendingSlams.Add((e, ScorpionAttackWindup));
                        DangerZones.Mark(p, ScorpionAttackRadius * EnemyRules.ScorpionReach(e.champion), ScorpionAttackWindup);
                        if (Effects.Instance) Effects.Instance.Ring(p + Vector3.up * 0.1f, ScorpionAttackRadius * EnemyRules.ScorpionReach(e.champion), new Color(1f, 0.45f, 0.15f), ScorpionAttackWindup, 0.4f);
                    }
                    else { vx = dx / d * e.speed; vz = dz / d * e.speed; }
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
                        if (EnemyProjectiles.Instance) EnemyProjectiles.Instance.Fire(p + Vector3.up * 1.2f + new Vector3(dx, 0f, dz) / d * 0.6f, player, ArrowSpeed, e.damage, true);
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
                        if (Effects.Instance) Effects.Instance.Ring(p + Vector3.up * 0.1f, EnemyRules.BlastRadius, Ember, EnemyRules.FuseTime, 0.4f);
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
                        if (Effects.Instance)
                        {
                            var dir = new Vector3(dx / d, 0f, dz / d);
                            for (int m = 1; m <= 3; m++)
                                Effects.Instance.Ring(p + dir * (m * 2.6f) + Vector3.up * 0.1f, 0.9f, new Color(0.75f, 0.45f, 1f), EnemyRules.KnightWindup, 0.3f);
                        }
                        var cdir = new Vector3(dx / d, 0f, dz / d);
                        for (int m = 1; m <= 4; m++) DangerZones.Mark(p + cdir * (m * 2.2f), 1.6f, EnemyRules.KnightWindup + EnemyRules.KnightDashTime);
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

                if (e.slow > 0f)
                {
                    e.slow -= dt;
                    float sm = EnemyRules.SlowMul(e.kind, e.champion);
                    vx *= sm;
                    vz *= sm;
                }

                neighbors.Clear();
                grid.Query(p, e.radius * 2f, neighbors);
                for (int k = 0; k < neighbors.Count; k++)
                {
                    var o = neighbors[k];
                    if (o == e) continue;
                    var op = o.transform.position;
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

                p.x += (vx + e.knockback.x) * dt;
                p.z += (vz + e.knockback.z) * dt;
                p.y = 0f;
                p = RunConfig.ClampToArena(p, e.radius);
                e.knockback *= knockDecay;
                if (d > 0.05f && e.stun <= 0f) t.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(dx, 0f, dz), Vector3.up));
                else t.position = p;

                if (e.kind != EnemyKind.Exploder && d < e.radius + 0.6f && (playerLow || e.kind == EnemyKind.Bug) && run.Elapsed >= e.nextContact && run.DamagePlayer(e.damage * (e.charge > 0f ? EnemyRules.KnightChargeDamage : 1f)))
                    e.nextContact = run.Elapsed + EnemyRules.ContactCooldown(e.kind, e.champion);
            }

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
                    if (o != b && !EnemyRules.IsBoss(o.kind) && o.index >= 0)
                    {
                        var away = o.transform.position - bp; away.y = 0f;
                        o.hp -= splash;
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

            // Akrep alan saldırıları: hazırlık süresi dolunca vurur
            for (int i = pendingSlams.Count - 1; i >= 0; i--)
            {
                var (s, left) = pendingSlams[i];
                left -= dt;
                if (s.index < 0) { pendingSlams.RemoveAt(i); continue; }
                if (left > 0f) { pendingSlams[i] = (s, left); continue; }
                pendingSlams.RemoveAt(i);
                var sp = s.transform.position;
                if ((new Vector2(player.x - sp.x, player.z - sp.z)).magnitude < ScorpionAttackRadius * EnemyRules.ScorpionReach(s.champion) && playerLow) run.DamagePlayer(s.damage * EnemyRules.ScorpionSlamMul(s.champion));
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
                    pools[(int)e.kind].Push(e);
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

            var pool = pools[(int)kind];
            Enemy e;
            if (pool.Count > 0) e = pool.Pop();
            else
            {
                var go = Instantiate(run.Config.PrefabFor(kind), root);
                go.SetActive(false);
                e = go.GetComponent<Enemy>();
                e.kind = kind;
            }

            var type = Types[(int)kind];
            float hpMul = SpawnSchedule.HealthMultiplier(run.Elapsed);
            e.transform.SetPositionAndRotation(pos, Quaternion.identity);
            e.hp = e.maxHp = type.hp * (EnemyRules.IsBoss(kind) ? 1f : hpMul);
            e.speed = type.speed;
            e.damage = type.damage * (EnemyRules.IsBoss(kind) ? 1f : SpawnSchedule.DamageMultiplier(run.Elapsed));
            if (!EnemyRules.IsBoss(kind) && RegionDirector.Instance != null)
            {
                var region = RegionDirector.Instance.Current;
                e.hp = e.maxHp *= RegionInfo.HealthMul(region);
                e.damage *= RegionInfo.DamageMul(region);
                e.speed *= RegionInfo.SpeedMul(region);
            }
            e.radius = type.radius;
            e.xp = type.xp;
            e.knockback = Vector3.zero;
            e.champion = false;
            e.nextContact = 0f;
            e.fuse = 0f;
            e.slow = 0f;
            e.charge = 0f;
            e.index = active.Count;
            active.Add(e);
            e.gameObject.SetActive(true);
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
            var kind = SwarmSchedule.Kind(i);
            int count = Mathf.Min(SwarmSchedule.Count(i), SpawnSchedule.MaxAliveAt(run.Elapsed) + SwarmSchedule.Headroom - active.Count);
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

        public void Damage(Enemy e, float amount, Vector3 knock, SkillId? source = null)
        {
            if (e.index < 0) return;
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
            bool crit = stats.CritChance > 0f && Random.value < stats.CritChance;
            if (crit) dmg *= 2f;
            if (source.HasValue) run.RecordDamage(source.Value, Mathf.Min(dmg, Mathf.Max(e.hp, 0f)));
            run.Leech(Mathf.Min(dmg, Mathf.Max(e.hp, 0f)));
            e.hp -= dmg;
            e.Flash();
            e.knockback += knock * KnockMul(e);
            if (DamageNumbers.Instance) DamageNumbers.Instance.Show(e.transform.position + Vector3.up * (1.8f + e.radius), dmg, crit);
            if (blocked && Effects.Instance) Effects.Instance.Sparks(e.transform.position + Vector3.up * 1.2f + e.transform.forward * 0.6f, new Color(1f, 0.9f, 0.6f), 6);
            if (e.hp <= 0f) Kill(e, run);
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
            if (run.Stats.KillBlastChance > 0f && Random.value < run.Stats.KillBlastChance && killBlasts.Count < 24) killBlasts.Add(pos);
            if (GemManager.Instance)
            {
                if (e.xp < 5) GemManager.Instance.Drop(pos, e.xp);
                else
                {
                    int count = Mathf.Min(10, Mathf.Max(3, e.xp / 4));
                    int each = Mathf.Max(1, e.xp / count);
                    for (int k = 0; k < count; k++)
                    {
                        var off = Random.insideUnitCircle * (1f + e.radius);
                        GemManager.Instance.Drop(pos + new Vector3(off.x, 0f, off.y), each);
                    }
                }
            }
            if (e.kind == EnemyKind.Spider)
                for (int k = 0; k < (e.champion ? 8 : 2); k++)
                {
                    var off = Random.insideUnitCircle.normalized * (e.champion ? 2.5f : 0.9f);
                    var child = Spawn(EnemyKind.SpiderSmall, pos + new Vector3(off.x, 0f, off.y));
                    child.knockback = new Vector3(off.x, 0f, off.y) * 6f;
                }
            if (Effects.Instance)
            {
                var chunk = e.kind == EnemyKind.Spider || e.kind == EnemyKind.SpiderSmall ? new Color(0.38f, 0.3f, 0.22f)
                          : e.kind == EnemyKind.Bug ? new Color(0.55f, 0.75f, 0.3f)
                          : e.kind == EnemyKind.Scorpion ? new Color(0.65f, 0.45f, 0.25f) : new Color(0.93f, 0.9f, 0.8f);
                Effects.Instance.Burst(pos + Vector3.up * 0.9f, chunk, e.kind == EnemyKind.Elite || EnemyRules.IsBoss(e.kind) ? 40 : 10);
                if (e.kind != EnemyKind.Minion) Effects.Instance.Ring(pos + Vector3.up * 0.1f, 4f + e.radius * 2f, new Color(0.8f, 0.5f, 1f), 0.5f);
            }
            if (e.kind == EnemyKind.Elite && ChestManager.Instance)
            {
                // Ara boss iki sandık; sıradan elitlerin yalnız her ikincisi (bot testi: bölüm başına 31 eşya birikiyordu)
                if (e.champion)
                {
                    ChestManager.Instance.Drop(pos);
                    ChestManager.Instance.Drop(pos + new Vector3(2.5f, 0f, 1.5f));
                }
                else if (EnemyRules.EliteDropsChest(++eliteKills)) ChestManager.Instance.Drop(pos);
            }
            if (EnemyRules.IsBoss(e.kind) && BossDirector.Instance) BossDirector.Instance.OnBossKilled(e);
            if (e.champion && RunManager.Instance) RunManager.Instance.AddMiniBossKill();
            if (e.champion && RegionDirector.Instance) RegionDirector.Instance.OnChampionKilled(pos);
        }

        /// <summary>Bölge geçişi: boss dışındaki bütün düşmanları ödülsüz, sessizce havuza geri koyar.</summary>
        public void DespawnAll()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (i >= active.Count) continue;
                var e = active[i];
                if (EnemyRules.IsBoss(e.kind)) continue;
                int last = active.Count - 1;
                active[i] = active[last];
                active[i].index = i;
                active.RemoveAt(last);
                e.index = -1;
                e.gameObject.SetActive(false);
                pools[(int)e.kind].Push(e);
            }
            foreach (var e in dying) { e.gameObject.SetActive(false); pools[(int)e.kind].Push(e); }
            dying.Clear();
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

        public void FindNearest(Vector3 from, int count, float maxDistance, List<Enemy> results)
        {
            results.Clear();
            var dists = new float[count];
            float max2 = maxDistance * maxDistance;
            for (int i = 0; i < active.Count; i++)
            {
                var p = active[i].transform.position;
                float dx = p.x - from.x, dz = p.z - from.z, d2 = dx * dx + dz * dz;
                if (d2 > max2) continue;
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
    }
}
