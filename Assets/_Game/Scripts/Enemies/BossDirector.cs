using System;
using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Bosslar ve ara bosslar. Bölüm modunda 5:00 ve 10:00'da ara boss, 15:00'te Kemik Lordu; o düşünce Kül Ejderhası uyanır (ölünce zafer).
    /// Sonsuz modda her 10 dakikada sırayla Kemik Lordu / Kül Ejderhası, giderek güçlenir; aralarda ara boss.
    /// </summary>
    public sealed class BossDirector : MonoBehaviour
    {
        public const float WarningTime = 4f;
        const float RiseDuration = 2f;
        const float SlamCooldown = 5f;
        const float SlamWindup = 0.9f;
        const float SlamRadius = 5.5f;
        const float SlamDamage = 30f;
        static readonly Color Red = new Color(1f, 0.25f, 0.2f);
        static readonly Color Purple = new Color(0.75f, 0.35f, 1f);
        static readonly Color Fire = new Color(1f, 0.45f, 0.08f);
        static readonly Color FireHot = new Color(1f, 0.82f, 0.35f);
        static readonly Color FireDark = new Color(0.55f, 0.15f, 0.02f);

        enum State { Waiting, Warning, Rising, Fighting, Dead }

        public static BossDirector Instance { get; private set; }

        State state = State.Waiting;
        Vector3 spawnPos;
        float timer, pulse, slamCd = SlamCooldown, windup = -1f;
        int bossIndex, miniIndex;
        float followUpAt = float.PositiveInfinity;

        // Ejderha
        DragonAttack attack;
        int attackCounter;
        float attackTimer = -1f, rest, burnTick;
        Vector3 breathDir;
        readonly Vector3[] rain = new Vector3[DragonRules.RainCount];
        readonly List<Enemy> burnBuffer = new List<Enemy>();
        float broodTimer, webTimer;
        readonly List<LineRenderer> waveLines = new List<LineRenderer>();
        const int WaveSegments = 64;
        float ringCd = DashHazardRules.RingCooldown * 0.6f;
        readonly List<LineRenderer> ringLines = new List<LineRenderer>();
        readonly List<LineRenderer> wallLines = new List<LineRenderer>();
        static readonly Color Bone = new Color(0.95f, 0.88f, 0.7f);

        static RunMode Mode => RunManager.Instance != null ? RunManager.Instance.Mode : RunMode.Bolum;
        /// <summary>Sıradaki bossun zamanı (kalmadıysa sonsuz). Bölümde ejderha, Kemik Lordu düşünce gelir.</summary>
        public float NextBossTime => !float.IsPositiveInfinity(followUpAt) ? followUpAt : ModeRules.BossTime(Mode, bossIndex);
        public float NextMiniBossTime => ModeRules.MiniBossTime(Mode, miniIndex);
        /// <summary>Kaç boss yenildi.</summary>
        public int Defeated => bossIndex;
        /// <summary>Sıradaki (ya da sahadaki) bossun türü ve adı.</summary>
        public BossKind CurrentKind => ModeRules.BossKindAt(Mode, bossIndex);
        public string CurrentName => ModeRules.BossTitle(CurrentKind);
        /// <summary>Son yenilen bossun adı.</summary>
        public string LastDefeatedName { get; private set; } = ModeRules.BossTitle(BossKind.KemikLordu);

        public Enemy Boss { get; private set; }
        /// <summary>Son ölen bossun yeri (portal buraya açılır).</summary>
        public Vector3 LastDeathPosition { get; private set; }
        public bool IsFighting => state == State.Fighting && Boss != null;
        public bool IsDefeated => state == State.Dead;
        /// <summary>Boss gelişine kalan süre (uyarı başlamadıysa).</summary>
        public float TimeUntilBoss(float elapsed) => Mathf.Max(0f, NextBossTime - elapsed);
        public bool HasArrived => state == State.Rising || state == State.Fighting;

        public event Action WarningStarted;
        public event Action BossArrived;
        public event Action BossDefeated;
        /// <summary>Ara boss sahaya çıktı.</summary>
        public event Action<Enemy> MiniBossArrived;

        void Awake()
        {
            Instance = this;
            Shockwaves.Clear();
            DashHazards.Clear();
            OrumcekAglari.Clear();
        }
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Geç gelen boss, o ana kadar güçlenen oyuncuya göre vurur (4. dakika ölçeği taban).</summary>
        static float LateDamage(float elapsed) => Mathf.Max(1f, SpawnSchedule.DamageMultiplier(elapsed) / SpawnSchedule.DamageMultiplier(240f));

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            var enemies = EnemyManager.Instance;
            if (dt <= 0f || run == null || enemies == null || run.IsOver) return;
            var fx = Effects.Instance;
            var player = run.Player.transform.position;

            if (state != State.Dead && run.Elapsed >= NextMiniBossTime)
            {
                miniIndex++;
                SpawnMiniBoss(run, enemies, fx, RegionDirector.Instance != null ? RegionDirector.Instance.Current : RegionId.KulluOrman);
            }

            UpdateBrood(run, enemies, fx, dt);
            UpdateWebs(run, enemies, dt);
            UpdateShockwaves(run, player, dt);
            UpdateDashHazards(run, fx, player, dt);

            switch (state)
            {
                case State.Waiting:
                    if (run.Elapsed >= NextBossTime - WarningTime)
                    {
                        state = State.Warning;
                        var dir = UnityEngine.Random.insideUnitCircle.normalized;
                        spawnPos = Zemin.Yere(RunConfig.ClampToArena(new Vector3(player.x + dir.x * 14f, 0f, player.z + dir.y * 14f), 8f));
                        WarningStarted?.Invoke();
                    }
                    break;

                case State.Warning:
                    pulse -= dt;
                    FollowCamera.Shake(0.25f * dt);
                    bool dragon = CurrentKind == BossKind.KulEjderhasi;
                    if (pulse <= 0f && fx)
                    {
                        pulse = 0.45f;
                        fx.Ring(spawnPos + Vector3.up * 0.1f, dragon ? 7f : 5f, dragon ? Fire : Red, 0.6f, 0.5f);
                        fx.Burst(spawnPos + Vector3.up * 0.2f, dragon ? new Color(0.3f, 0.2f, 0.15f) : new Color(0.45f, 0.35f, 0.25f), 12);
                    }
                    if (run.Elapsed >= NextBossTime)
                    {
                        state = State.Rising;
                        timer = 0f;
                        followUpAt = float.PositiveInfinity;
                        Boss = enemies.Spawn(dragon ? EnemyKind.Dragon : EnemyKind.Boss, spawnPos + Vector3.down * 4f);
                        // Boss canı 4. dakikaya göre ayarlıydı: geç gelen boss, o ana kadar güçlenen oyuncuya göre büyür
                        float late = Mathf.Max(1f, SpawnSchedule.BaseHealthMultiplier(run.Elapsed) / SpawnSchedule.BaseHealthMultiplier(240f));
                        Boss.hp = Boss.maxHp = Boss.maxHp * late * ModeRules.BossHealthScale(bossIndex) * ModeRules.StageBossHealthMul(run.Mode, CurrentKind);
                        Boss.damage *= LateDamage(run.Elapsed);
                        slamCd = SlamCooldown;
                        ringCd = DashHazardRules.RingCooldown * 0.6f;
                        windup = -1f;
                        attackTimer = -1f;
                        rest = 2f;
                        GameAudio.Play("boss_rise", 1f, 0f, 0.5f, dragon ? 0.55f : 0.7f);
                        Boss.external = true;
                        Boss.transform.rotation = Quaternion.LookRotation(Flat(player - spawnPos));
                        Boss.PlaySpawn();
                    }
                    break;

                case State.Rising:
                    timer += dt;
                    float k = Mathf.Clamp01(timer / RiseDuration);
                    Boss.transform.position = spawnPos + Vector3.down * (4f * (1f - k * (2f - k)));
                    FollowCamera.Shake(0.6f * dt);
                    if (fx && UnityEngine.Random.value < 0.4f) fx.Burst(spawnPos + Vector3.up * 0.2f, new Color(0.45f, 0.35f, 0.25f), 4);
                    if (k >= 1f)
                    {
                        state = State.Fighting;
                        Boss.external = false;
                        enemies.KnockbackArea(spawnPos, 14f, 22f);
                        FollowCamera.Shake(0.9f);
                        GameAudio.Play("boss_slam", 1f, 0.02f, 0.3f, 0.7f);
                        var c = Boss.kind == EnemyKind.Dragon ? Fire : Purple;
                        if (fx)
                        {
                            fx.Ring(spawnPos + Vector3.up * 0.15f, 14f, c, 0.7f, 1f);
                            fx.Ring(spawnPos + Vector3.up * 0.1f, 8f, Color.white, 0.4f, 0.5f);
                            fx.SparkCircle(spawnPos + Vector3.up * 0.5f, 3f, c, 40);
                            fx.LightFlash(spawnPos + Vector3.up * 3f, c, 12f, 22f, 0.8f);
                        }
                        BossArrived?.Invoke();
                    }
                    break;

                case State.Fighting:
                    if (Boss == null || Boss.index < 0) break;
                    if (Boss.kind == EnemyKind.Dragon) DragonFight(run, enemies, fx, player, dt);
                    else LordFight(run, fx, player, dt);
                    break;
            }
        }

        /// <summary>Şok dalgalarını genişletir, oyuncuya çarpanı uygular ve halkaları çizer.</summary>
        void UpdateShockwaves(RunManager run, Vector3 player, float dt)
        {
            var list = Shockwaves.Active;
            float height = run.Player.HeightAboveGround;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var w = list[i];
                float prev = w.Radius;
                w.age += dt;
                float now = w.Radius;
                if (now > ShockwaveRules.MaxRadius) { list.RemoveAt(i); continue; }
                if (!w.hit && ShockwaveRules.Hits(Vector3.Distance(Flat(player), w.center), prev, now, height))
                {
                    w.hit = true;
                    run.DamagePlayer(w.damage);
                }
            }
            while (waveLines.Count < list.Count) waveLines.Add(WaveLine());
            for (int i = 0; i < waveLines.Count; i++)
            {
                var line = waveLines[i];
                if (i >= list.Count) { line.enabled = false; continue; }
                var w = list[i];
                float r = w.Radius;
                float k = 1f - Mathf.InverseLerp(w.start, ShockwaveRules.MaxRadius, r);
                for (int s = 0; s < WaveSegments; s++)
                {
                    float a = s / (float)WaveSegments * Mathf.PI * 2f;
                    var p = w.center + new Vector3(Mathf.Cos(a) * r, 0.12f, Mathf.Sin(a) * r);
                    p = RunConfig.ClampToArena(p, 0f);
                    line.SetPosition(s, p);
                }
                line.widthMultiplier = ShockwaveRules.Band;
                var c = Color.Lerp(new Color(0.5f, 0.2f, 0.1f), new Color(1f, 0.55f, 0.3f), k) * (0.4f + 0.6f * k);
                c.a = 1f;
                line.startColor = line.endColor = c;
                line.enabled = true;
            }
        }

        /// <summary>Kemik çemberlerini ve ateş duvarlarını ilerletir, oyuncuya çarpanı uygular, çizer.</summary>
        void UpdateDashHazards(RunManager run, Effects fx, Vector3 player, float dt)
        {
            bool dashing = run.Player.DashedWithin(DashHazardRules.DodgeWindow);
            var pf = Flat(player);

            var rings = DashHazards.Rings;
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                var r = rings[i];
                float prev = r.Radius;
                r.age += dt;
                float now = r.Radius;
                if (!r.hit && DashHazardRules.RingHits(Vector3.Distance(pf, r.center), prev, now, dashing))
                {
                    r.hit = true;
                    run.DamagePlayer(r.damage);
                }
                if (DashHazardRules.RingDone(r.age))
                {
                    rings.RemoveAt(i);
                    if (fx) fx.Burst(r.center + Vector3.up * 0.3f, Bone, 10);
                }
            }

            var walls = DashHazards.Walls;
            for (int i = walls.Count - 1; i >= 0; i--)
            {
                var w = walls[i];
                float prev = w.Offset;
                w.age += dt;
                float now = w.Offset;
                var local = w.Local(pf);
                if (!w.hit && DashHazardRules.WallHits(local.x, local.y, prev, now, dashing))
                {
                    w.hit = true;
                    run.DamagePlayer(w.damage);
                }
                if (DashHazardRules.WallDone(w.age)) walls.RemoveAt(i);
                else if (fx && now > prev && UnityEngine.Random.value < 0.7f)
                {
                    var p = w.origin + w.dir * now + w.Side * UnityEngine.Random.Range(-DashHazardRules.WallHalfWidth, DashHazardRules.WallHalfWidth);
                    fx.Sparks(RunConfig.ClampToArena(p, 0f) + Vector3.up * 0.4f, UnityEngine.Random.value < 0.5f ? Fire : FireHot, 3);
                }
            }

            // Çemberler: uyarıda kesik kesik yanıp söner, daralırken kemik rengi
            while (ringLines.Count < rings.Count) ringLines.Add(FlatLine("KemikCemberi", WaveSegments, true));
            for (int i = 0; i < ringLines.Count; i++)
            {
                var line = ringLines[i];
                if (i >= rings.Count) { line.enabled = false; continue; }
                var r = rings[i];
                float rad = Mathf.Max(0.05f, r.Radius);
                for (int s = 0; s < WaveSegments; s++)
                {
                    float a = s / (float)WaveSegments * Mathf.PI * 2f;
                    line.SetPosition(s, Zemin.Yere(RunConfig.ClampToArena(r.center + new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad), 0f), 0.14f));
                }
                bool warn = r.age < DashHazardRules.RingWindup;
                float blink = warn ? 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(r.age * 14f)) : 1f;
                var c = (warn ? new Color(0.7f, 0.6f, 0.45f) : Bone) * blink;
                c.a = 1f;
                line.startColor = line.endColor = c;
                line.widthMultiplier = DashHazardRules.RingBand;
                line.enabled = true;
            }

            // Duvarlar: geniş alev hattı; uyarıda olduğu yerde titrer
            while (wallLines.Count < walls.Count) wallLines.Add(FlatLine("AtesDuvari", 2, false));
            for (int i = 0; i < wallLines.Count; i++)
            {
                var line = wallLines[i];
                if (i >= walls.Count) { line.enabled = false; continue; }
                var w = walls[i];
                var mid = w.origin + w.dir * w.Offset + Vector3.up * 0.15f;
                line.SetPosition(0, Zemin.Yere(mid - w.Side * DashHazardRules.WallHalfWidth, 0.15f));
                line.SetPosition(1, Zemin.Yere(mid + w.Side * DashHazardRules.WallHalfWidth, 0.15f));
                bool warn = w.age < DashHazardRules.WallWindup;
                float blink = warn ? 0.3f + 0.7f * Mathf.Abs(Mathf.Sin(w.age * 12f)) : 1f;
                var c = (warn ? FireDark * 1.6f : Color.Lerp(Fire, FireHot, 0.35f)) * blink;
                c.a = 1f;
                line.startColor = line.endColor = c;
                line.widthMultiplier = warn ? DashHazardRules.WallBand * 0.6f : DashHazardRules.WallBand * 1.4f;
                line.enabled = true;
            }
        }

        LineRenderer FlatLine(string name, int points, bool loop)
        {
            var line = WaveLine();
            line.gameObject.name = name;
            line.loop = loop;
            line.positionCount = points;
            return line;
        }

        LineRenderer WaveLine()
        {
            var go = new GameObject("SokDalgasi");
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = RunManager.Instance.Config.trailMaterial;
            line.useWorldSpace = true;
            line.loop = true;
            line.positionCount = WaveSegments;
            line.alignment = LineAlignment.TransformZ;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }

        void LordFight(RunManager run, Effects fx, Vector3 player, float dt)
        {
            var bp = Boss.transform.position;
            if (windup >= 0f)
            {
                windup += dt;
                if (windup >= SlamWindup)
                {
                    windup = -1f;
                    if (Vector3.Distance(Flat(player), Flat(bp)) < SlamRadius)
                        run.DamagePlayer(SlamDamage * LateDamage(run.Elapsed));
                    FollowCamera.Shake(0.45f);
                    GameAudio.Play("boss_slam", 0.9f, 0.06f, 0.3f, 0.85f);
                    // Dışa yayılan şok dalgası: üstünden zıplanır
                    Shockwaves.Spawn(bp, SlamRadius, SlamDamage * ShockwaveRules.DamageMul * LateDamage(run.Elapsed));
                    if (fx)
                    {
                        fx.Ring(bp + Vector3.up * 0.15f, SlamRadius + 1f, Red, 0.4f, 1f);
                        fx.Burst(bp + Vector3.up * 0.3f, new Color(0.45f, 0.35f, 0.25f), 30);
                        fx.LightFlash(bp + Vector3.up * 2f, Red, 8f, 12f, 0.3f);
                    }
                }
                return;
            }
            slamCd -= dt;
            ringCd -= dt;
            if (ringCd <= 0f && slamCd > 1.2f && Vector3.Distance(Flat(player), Flat(bp)) < DashHazardRules.RingCastRange)
            {
                // Kemik Çemberi: oyuncunun çevresinde belirip daralır; ancak atılarak geçilir
                ringCd = DashHazardRules.RingCooldown;
                Boss.stun = 0.8f;
                Boss.PlayAttack();
                DashHazards.SpawnRing(player, DashHazardRules.RingDamage * LateDamage(run.Elapsed));
                GameAudio.Play("boss_warning", 0.5f, 0.05f, 0.4f, 0.8f);
                if (fx) fx.SparkCircle(Flat(player) + Vector3.up * 0.3f, DashHazardRules.RingStart, Bone, 36);
                return;
            }
            if (slamCd <= 0f && Vector3.Distance(Flat(player), Flat(bp)) < 9f)
            {
                slamCd = SlamCooldown;
                windup = 0f;
                Boss.stun = SlamWindup + 0.5f;
                Boss.PlayAttack();
                DangerZones.Mark(bp, SlamRadius, SlamWindup);
                if (fx)
                {
                    fx.Ring(bp + Vector3.up * 0.12f, SlamRadius, Red, SlamWindup, 0.3f);
                    fx.Ring(bp + Vector3.up * 0.11f, SlamRadius, new Color(0.6f, 0.1f, 0.1f), SlamWindup, SlamRadius * 0.98f);
                }
            }
        }

        /// <summary>Ejderha: dinlen → (nefes | yağmur | kuyruk) işareti → vuruş. Hepsi önceden işaretli, kaçılabilir.</summary>
        void DragonFight(RunManager run, EnemyManager enemies, Effects fx, Vector3 player, float dt)
        {
            var bp = Boss.transform.position;
            float late = LateDamage(run.Elapsed);
            if (attackTimer < 0f)
            {
                rest -= dt;
                if (rest > 0f) return;
                float dist = Vector3.Distance(Flat(player), Flat(bp));
                if (!DragonRules.CanAttack(dist)) { rest = 0.4f; return; }
                attack = DragonRules.Pick(dist, attackCounter++);
                attackTimer = 0f;
                burnTick = 0f;
                Boss.PlayAttack();
                switch (attack)
                {
                    case DragonAttack.Breath:
                        breathDir = Flat(player - bp).normalized;
                        if (breathDir.sqrMagnitude < 0.01f) breathDir = Flat(Boss.transform.forward).normalized;
                        Boss.transform.rotation = Quaternion.LookRotation(breathDir);
                        Boss.stun = DragonRules.BreathWindup + DragonRules.BreathDuration + 0.3f;
                        GameAudio.Play("boss_rise", 0.75f, 0.05f, 0.5f, 0.9f);
                        if (fx) BreathMarks(fx, bp, DragonRules.BreathWindup);
                        for (float r = 2f; r <= DragonRules.BreathRange; r += 1.8f)
                            DangerZones.Mark(bp + breathDir * r, Mathf.Tan(DragonRules.BreathHalfAngle * Mathf.Deg2Rad) * r + 0.8f, DragonRules.BreathWindup + DragonRules.BreathDuration);
                        break;
                    case DragonAttack.Rain:
                        Boss.stun = DragonRules.RainWindup * 0.6f;
                        for (int i = 0; i < rain.Length; i++)
                        {
                            var off = i == 0 ? Vector2.zero : UnityEngine.Random.insideUnitCircle * 7.5f;
                            rain[i] = RunConfig.ClampToArena(new Vector3(player.x + off.x, 0f, player.z + off.y), 1.5f);
                            DangerZones.Mark(rain[i], DragonRules.RainRadius, DragonRules.RainWindup);
                            if (fx)
                            {
                                fx.Ring(rain[i] + Vector3.up * 0.12f, DragonRules.RainRadius, Fire, DragonRules.RainWindup, 0.3f);
                                fx.Ring(rain[i] + Vector3.up * 0.11f, DragonRules.RainRadius, FireDark, DragonRules.RainWindup, DragonRules.RainRadius * 0.97f);
                            }
                        }
                        GameAudio.Play("boss_warning", 0.45f, 0.05f, 0.5f, 1.4f);
                        break;
                    case DragonAttack.Wall:
                    {
                        var dir = Flat(player - bp).normalized;
                        if (dir.sqrMagnitude < 0.01f) dir = Flat(Boss.transform.forward).normalized;
                        Boss.transform.rotation = Quaternion.LookRotation(dir);
                        Boss.stun = DashHazardRules.WallWindup + 0.4f;
                        DashHazards.SpawnWall(bp, dir, DashHazardRules.WallDamage * late);
                        GameAudio.Play("boss_rise", 0.8f, 0.05f, 0.5f, 1.1f);
                        break;
                    }
                    case DragonAttack.Tail:
                        Boss.stun = DragonRules.TailWindup + 0.5f;
                        DangerZones.Mark(bp, DragonRules.TailRadius, DragonRules.TailWindup);
                        if (fx)
                        {
                            fx.Ring(bp + Vector3.up * 0.12f, DragonRules.TailRadius, Fire, DragonRules.TailWindup, 0.3f);
                            fx.Ring(bp + Vector3.up * 0.11f, DragonRules.TailRadius, FireDark, DragonRules.TailWindup, DragonRules.TailRadius * 0.98f);
                        }
                        break;
                }
                return;
            }

            attackTimer += dt;
            switch (attack)
            {
                case DragonAttack.Breath:
                    if (attackTimer < DragonRules.BreathWindup) break;
                    if (attackTimer - dt < DragonRules.BreathWindup)
                    {
                        GameAudio.Play("dash", 1f, 0.05f, 0.2f, 0.45f);
                        GameAudio.Play("shock", 0.6f, 0.05f, 0.2f, 0.5f);
                        FollowCamera.Shake(0.35f);
                    }
                    burnTick -= dt;
                    if (burnTick <= 0f)
                    {
                        burnTick = DragonRules.BreathTick;
                        if (DragonRules.InBreath(bp, breathDir, player)) run.DamagePlayer(DragonRules.BreathDamage * late);
                        if (fx) BreathFlames(fx, bp);
                        // Nefes yoldaki düşmanları da yakar
                        burnBuffer.Clear();
                        foreach (var o in enemies.Active)
                            if (o != Boss && o.index >= 0 && DragonRules.InBreath(bp, breathDir, o.transform.position)) burnBuffer.Add(o);
                        foreach (var o in burnBuffer)
                            if (o.index >= 0) enemies.Damage(o, 6f * SpawnSchedule.HealthMultiplier(run.Elapsed), Vector3.zero);
                    }
                    if (attackTimer >= DragonRules.BreathWindup + DragonRules.BreathDuration) EndAttack();
                    break;

                case DragonAttack.Rain:
                    if (attackTimer < DragonRules.RainWindup) break;
                    bool hit = false;
                    foreach (var r in rain)
                    {
                        if (Vector3.Distance(Flat(player), r) < DragonRules.RainRadius) hit = true;
                        if (fx)
                        {
                            fx.Burst(r + Vector3.up * 0.3f, new Color(0.3f, 0.22f, 0.18f), 14);
                            fx.SparkCircle(r + Vector3.up * 0.3f, DragonRules.RainRadius * 0.7f, Fire, 14);
                            fx.Ring(r + Vector3.up * 0.15f, DragonRules.RainRadius + 0.6f, FireHot, 0.35f, 0.5f);
                        }
                    }
                    if (hit) run.DamagePlayer(DragonRules.RainDamage * late);
                    if (fx) fx.LightFlash(rain[0] + Vector3.up * 2f, Fire, 9f, 14f, 0.35f);
                    FollowCamera.Shake(0.4f);
                    GameAudio.Play("boss_slam", 0.7f, 0.08f, 0.2f, 1.15f);
                    EndAttack();
                    break;

                case DragonAttack.Wall:
                    if (attackTimer - dt < DashHazardRules.WallWindup && attackTimer >= DashHazardRules.WallWindup)
                    {
                        GameAudio.Play("dash", 1f, 0.05f, 0.2f, 0.4f);
                        FollowCamera.Shake(0.3f);
                    }
                    if (attackTimer >= DashHazardRules.WallWindup + 1.2f) EndAttack();
                    break;

                case DragonAttack.Tail:
                    if (attackTimer < DragonRules.TailWindup) break;
                    if (Vector3.Distance(Flat(player), Flat(bp)) < DragonRules.TailRadius) run.DamagePlayer(DragonRules.TailDamage * late);
                    enemies.KnockbackArea(bp, DragonRules.TailRadius + 2f, 16f);
                    FollowCamera.Shake(0.5f);
                    GameAudio.Play("boss_slam", 0.9f, 0.06f, 0.3f, 0.75f);
                    if (fx)
                    {
                        fx.Ring(bp + Vector3.up * 0.15f, DragonRules.TailRadius + 1f, Fire, 0.4f, 1f);
                        fx.SparkCircle(bp + Vector3.up * 0.4f, DragonRules.TailRadius * 0.8f, FireHot, 30);
                        fx.LightFlash(bp + Vector3.up * 2f, Fire, 8f, 12f, 0.3f);
                    }
                    EndAttack();
                    break;
            }
        }

        /// <summary>Örümcek Anası: aralıklarla oyuncunun önüne ve iki yanına ağ fırlatır; ağlar yere değince oyuncuyu yavaşlatır.</summary>
        void UpdateWebs(RunManager run, EnemyManager enemies, float dt)
        {
            OrumcekAglari.Tick(run, dt);
            if (webTimer <= 0f) return;
            webTimer -= dt;
            if (webTimer > 0f) return;
            Enemy mother = null;
            foreach (var o in enemies.Active)
                if (o.champion && o.kind == EnemyKind.Spider && o.index >= 0) { mother = o; break; }
            if (mother == null) { webTimer = 0f; return; }
            webTimer = WebRules.Interval;
            var player = run.Player.transform.position;
            var mp = mother.transform.position;
            if (new Vector2(player.x - mp.x, player.z - mp.z).magnitude > WebRules.Range) return;
            mother.PlayAttack();
            OrumcekAglari.Throw(mp, player, run.Player.transform.forward);
        }

        /// <summary>Örümcek Anası: sahadayken aralıklarla çevresine yavru döker.</summary>
        void UpdateBrood(RunManager run, EnemyManager enemies, Effects fx, float dt)
        {
            if (broodTimer <= 0f) return;
            broodTimer -= dt;
            if (broodTimer > 0f) return;
            Enemy mother = null;
            foreach (var o in enemies.Active)
                if (o.champion && o.kind == EnemyKind.Spider && o.index >= 0) { mother = o; break; }
            if (mother == null) { broodTimer = 0f; return; }
            broodTimer = ModeRules.BroodInterval;
            var mp = mother.transform.position;
            for (int i = 0; i < ModeRules.BroodCount; i++)
            {
                float a = (i + UnityEngine.Random.value * 0.5f) / ModeRules.BroodCount * Mathf.PI * 2f;
                var p = RunConfig.ClampToArena(mp + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (mother.radius + 0.8f), 1f);
                enemies.Spawn(EnemyKind.SpiderSmall, p);
            }
            mother.PlayAttack();
            GameAudio.Play("enemy_shot", 0.6f, 0.1f, 0.3f, 0.6f);
            if (fx)
            {
                fx.Ring(mp + Vector3.up * 0.12f, mother.radius + 2f, new Color(0.6f, 0.85f, 1f), 0.5f, 0.5f);
                fx.Burst(mp + Vector3.up * 0.4f, new Color(0.75f, 0.85f, 0.95f), 16);
            }
        }

        void EndAttack()
        {
            attackTimer = -1f;
            rest = DragonRules.Rest;
        }

        /// <summary>Nefes konisini yere işaretle: eksen boyunca halkalar ve kenar noktaları.</summary>
        void BreathMarks(Effects fx, Vector3 bp, float life)
        {
            var side = Vector3.Cross(Vector3.up, breathDir);
            float tan = Mathf.Tan(DragonRules.BreathHalfAngle * Mathf.Deg2Rad);
            for (float a = 2.5f; a <= DragonRules.BreathRange; a += 1.7f)
            {
                float w = a * tan;
                var c = bp + breathDir * a + Vector3.up * 0.12f;
                fx.Ring(c, Mathf.Max(0.6f, w * 0.55f), Fire, life, 0.3f);
                fx.Ring(c + side * w, 0.45f, FireDark, life, 0.2f);
                fx.Ring(c - side * w, 0.45f, FireDark, life, 0.2f);
            }
        }

        void BreathFlames(Effects fx, Vector3 bp)
        {
            var side = Vector3.Cross(Vector3.up, breathDir);
            float tan = Mathf.Tan(DragonRules.BreathHalfAngle * Mathf.Deg2Rad);
            for (int i = 0; i < 8; i++)
            {
                float along = UnityEngine.Random.Range(1.5f, DragonRules.BreathRange);
                float off = UnityEngine.Random.Range(-1f, 1f) * along * tan * 0.85f;
                var p = bp + breathDir * along + side * off + Vector3.up * UnityEngine.Random.Range(0.3f, 1.4f);
                fx.Sparks(p, i % 2 == 0 ? Fire : FireHot, 3);
                if (i % 3 == 0) fx.Burst(p, new Color(0.25f, 0.2f, 0.18f), 2);
            }
            fx.LightFlash(bp + breathDir * 5f + Vector3.up, Fire, 6f, 12f, 0.25f);
        }

        void SpawnMiniBoss(RunManager run, EnemyManager enemies, Effects fx, RegionId region)
        {
            var p = run.Player.transform.position;
            var pos = EnemyManager.SpawnPoint(p, 20f, UnityEngine.Random.Range(0f, Mathf.PI * 2f), 6f);
            var kind = RegionInfo.MiniBossKind(region);
            var e = enemies.Spawn(kind, pos);
            e.champion = true;
            // Can ve hasar türden bağımsız: o anki elitin ölçüsü (denge testleri buna göre)
            var elite = EnemyManager.Types[(int)EnemyKind.Elite];
            e.hp = e.maxHp = elite.hp * SpawnSchedule.HealthMultiplier(run.Elapsed) * RegionInfo.HealthMul(region) * ModeRules.MiniBossHealth;
            e.damage = elite.damage * SpawnSchedule.DamageMultiplier(run.Elapsed) * RegionInfo.DamageMul(region) * ModeRules.MiniBossDamage;
            float scale = ModeRules.MiniBossScaleFor(kind);
            e.radius *= scale;
            e.speed = Mathf.Min(e.speed, 3.1f);
            e.xp = elite.xp * 6;
            e.sizeMul = scale;
            e.transform.localScale = e.baseScale * scale;
            if (kind == EnemyKind.Elite) e.attackTimer = EnemyRules.BearSlam.FirstDelay;
            if (kind == EnemyKind.Spider) { broodTimer = ModeRules.BroodInterval; webTimer = WebRules.FirstDelay; }
            if (region != RegionId.KulluOrman) e.SetTint(RegionInfo.MiniBossTint(region));
            FollowCamera.Shake(0.5f);
            if (fx)
            {
                fx.Ring(pos + Vector3.up * 0.15f, 10f, new Color(1f, 0.55f, 0.15f), 0.8f, 1f);
                fx.LightFlash(pos + Vector3.up * 3f, new Color(1f, 0.55f, 0.15f), 10f, 18f, 0.6f);
            }
            MiniBossArrived?.Invoke(e);
        }

        public void OnBossKilled(Enemy e)
        {
            if (e != Boss) return;
            var run = RunManager.Instance;
            LastDeathPosition = e.transform.position;
            LastDefeatedName = CurrentName;
            bool final = ModeRules.IsFinalBoss(run.Mode, bossIndex);
            bossIndex++;
            Boss = null;
            attackTimer = -1f;
            if (final) state = State.Dead;
            else
            {
                // Ödül olarak iki sandık, sonra sıradaki (daha güçlü) boss için bekleme
                state = State.Waiting;
                if (run.Mode == RunMode.Bolum) followUpAt = run.Elapsed + ModeRules.FollowUpDelay;
                if (ChestManager.Instance)
                {
                    ChestManager.Instance.Drop(e.transform.position + new Vector3(-2f, 0f, 0f));
                    ChestManager.Instance.Drop(e.transform.position + new Vector3(2f, 0f, 0f));
                }
            }
            run.PlayerHealth.Heal(run.PlayerHealth.Max);
            FollowCamera.Shake(1f);
            var fx = Effects.Instance;
            if (fx)
            {
                var c = e.kind == EnemyKind.Dragon ? Fire : Purple;
                var p = e.transform.position;
                fx.Burst(p + Vector3.up * 2f, new Color(0.93f, 0.9f, 0.8f), 120);
                fx.SparkCircle(p + Vector3.up * 0.5f, 4f, c, 60);
                fx.Ring(p + Vector3.up * 0.15f, 18f, c, 1f, 1f);
                fx.LightFlash(p + Vector3.up * 3f, c, 14f, 26f, 1.2f);
            }
            BossDefeated?.Invoke();
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
