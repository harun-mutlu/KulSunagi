using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Test botu: koşuyu kendi oynar (kaçar, kart seçer, sandık/sunak/portal kovalar),
    /// bu sırada hataları ve tutarsızlıkları bir rapor dosyasına yazar.
    /// Oyuna dokunduğu tek yer PlayerController.BotWorldDir / BotDash ve Time.timeScale hızlandırmasıdır.
    /// </summary>
    public sealed class OtoOyuncu : MonoBehaviour
    {
        public static OtoOyuncu Instance { get; private set; }
        public static string ReportPath = "D:/OyunGelistirme/Proje/komut/bot_rapor.txt";

        public float speedUp = 3f;
        public CharacterId character = CharacterId.Buyucu;
        public RunMode mode = RunMode.Bolum;
        /// <summary>0-1 beceri: 1 = her tehlikeyi anında görür; düşükte tepki gecikir, bazı tehlikeleri kaçırır, sürüden daha az kaçar.</summary>
        public float skill = 1f;
        float Reaction => Mathf.Lerp(0.55f, 0f, skill);
        float MissChance => (1f - skill) * 0.45f;
        /// <summary>Bu oyun süresinde koşuyu kesip özet yazar (0 = sınırsız).</summary>
        public float maxGameTime;

        // ---- izleme ----
        readonly StringBuilder log = new StringBuilder();
        readonly Dictionary<string, int> errorCounts = new Dictionary<string, int>();
        readonly List<string> errorOrder = new List<string>();
        readonly HashSet<string> warnedOnce = new HashSet<string>();
        float realStart, lastFlush, nextTimeline = 60f, worstFrame;
        int spikes, choicesMade, dashes, chestsSeen, altarsUsedSeen, altarsTotal, portalsSeen, waveJumps;
        readonly HashSet<Shockwaves.Wave> waveJumped = new HashSet<Shockwaves.Wave>();
        readonly HashSet<object> hazardDashed = new HashSet<object>();
        int hazardDashes, ofkeUses;
        float frozenFor, choiceOpenFor, stillFor, stalledFor, lastElapsed;
        Vector3 lastPos;
        float lastHp;
        int hits;
        bool started, finished;
        public bool Finished => finished;
        public string Summary { get; private set; } = "";

        // ---- hareket ----
        readonly List<Vector3> chestSpots = new List<Vector3>();
        float orbitSign = 1f, orbitFlipAt, unstickUntil, stuckShort;
        Vector3 unstickDir;
        int unsticks;

        public static OtoOyuncu Begin(CharacterId id, RunMode mode, float speedUp = 3f, float skill = 1f)
        {
            if (Instance) Destroy(Instance.gameObject);
            var go = new GameObject("OtoOyuncu");
            var bot = go.AddComponent<OtoOyuncu>();
            bot.character = id;
            bot.mode = mode;
            bot.speedUp = speedUp;
            bot.skill = Mathf.Clamp01(skill);
            bot.maxGameTime = mode == RunMode.Sonsuz ? 25f * 60f : 0f;
            return bot;
        }

        void Awake()
        {
            Instance = this;
            realStart = Time.realtimeSinceStartup;
            Application.logMessageReceived += OnLog;
        }

        // Begin alanları AddComponent'ten sonra doldurur; başlığı Start'ta yaz
        void Start()
        {
            Line($"=== Oto Oyuncu başladı {DateTime.Now:HH:mm:ss} · kahraman {character} · mod {mode} · hız x{speedUp} · beceri {skill:0.00} ===");
            Flush();
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            var run = RunManager.Instance;
            if (run)
            {
                run.ChoiceOpened -= OnChoice;
                run.RunEnded -= OnEnded;
                if (run.Player) run.Player.BotWorldDir = null;
            }
            if (Instance == this) Instance = null;
        }

        // ================= Başlatma =================

        int startStep;

        /// <summary>Seçim ekranını gerçek oyuncu gibi geçer (mod → kahraman); olmazsa doğrudan başlatır.</summary>
        void TryStart()
        {
            var run = RunManager.Instance;
            if (run == null) return;
            float t = Time.realtimeSinceStartup - realStart;
            if (!run.Started)
            {
                if (startStep == 0) { CallSelect("PickMode", mode); startStep = 1; return; }
                if (startStep == 1 && t > 1.5f) { CallSelect("Pick", character); startStep = 2; return; }
                if (t < 8f) return;
                Problem("Seçim ekranı 8 sn içinde koşuyu başlatmadı; doğrudan StartRun çağrıldı");
                run.StartRun(character, mode);
                if (!run.Started) return;
            }
            run.ChoiceOpened += OnChoice;
            run.RunEnded += OnEnded;
            started = true;
            lastPos = run.Player.transform.position;
            lastHp = run.PlayerHealth != null ? run.PlayerHealth.Current : 0f;
            Line($"Koşu başladı · can {lastHp:0} · boss zamanı {ModeRules.BossTime(run.Mode, 0):0}s");
        }

        static void CallSelect(string method, object arg)
        {
            var ui = FindFirstObjectByType<GameUI>();
            if (ui == null) return;
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var sel = typeof(GameUI).GetField("select", flags)?.GetValue(ui);
            sel?.GetType().GetMethod(method, flags)?.Invoke(sel, new[] { arg });
        }

        // ================= Kart seçimi =================

        void OnChoice(IReadOnlyList<UpgradeOption> options)
        {
            // UI açılırken seçmek yerine bir kare sonra seç
            pendingChoice = options;
        }
        IReadOnlyList<UpgradeOption> pendingChoice;

        public static int Score(UpgradeOption o, RunManager run)
        {
            int rar = (int)o.Rarity * 6;
            float hp = run != null && run.PlayerHealth != null ? run.PlayerHealth.Fraction : 1f;
            switch (o.Kind)
            {
                case UpgradeKind.Evolution: return 1000;
                case UpgradeKind.Skill:
                    if (o.CurrentLevel > 0) return 300 + rar + (o.TargetLevel >= SkillInfo.MaxLevel ? 40 : 0);
                    return 260 + rar;
                case UpgradeKind.Heal: return hp < 0.4f ? 500 : 5;
                case UpgradeKind.Passive:
                    int b = o.Passive switch
                    {
                        PassiveId.Dayaniklilik => 220,
                        PassiveId.Zirh => 215,
                        PassiveId.Guc => 210,
                        PassiveId.SeriEl => 205,
                        PassiveId.KanEmici => 200,
                        PassiveId.Yenilenme => 190,
                        PassiveId.Genislik => 185,
                        PassiveId.Keskinlik => 180,
                        PassiveId.DevAvcisi => 175,
                        PassiveId.Miknatis => 170,
                        _ => 160,
                    };
                    // Can, koşunun dakikasına göre geride kaldıysa dayanıklılık silahtan önce gelir (bot 5. dakikada 100 canla geziyordu)
                    if (run != null && run.PlayerHealth != null && o.Passive == PassiveId.Dayaniklilik
                        && run.PlayerHealth.Max < WantedMaxHealth(run.Elapsed)) b += 150;
                    // Evrim eşi olan pasif, elde en üst seviyede silah varsa daha değerli
                    if (run != null)
                        foreach (var kv in run.Skills)
                            if (kv.Value >= SkillInfo.MaxLevel && EvolutionInfo.Partner(kv.Key) == o.Passive && !run.Stats.IsEvolved(kv.Key)) b += 120;
                    return b + rar;
                case UpgradeKind.Item: return 400 + rar * 3;
                case UpgradeKind.Boon: return 350 + rar * 3;
            }
            return rar;
        }

        /// <summary>Bot için dakikaya göre hedeflenen en az maks can.</summary>
        public static float WantedMaxHealth(float elapsed) => 100f + 18f * (elapsed / 60f);

        public static int Best(IReadOnlyList<UpgradeOption> options, RunManager run)
        {
            int best = 0, bestScore = int.MinValue;
            for (int i = 0; i < options.Count; i++)
            {
                int s = Score(options[i], run);
                if (s > bestScore) { bestScore = s; best = i; }
            }
            return best;
        }

        static string Describe(UpgradeOption o) => o.Kind switch
        {
            UpgradeKind.Skill => $"{o.Skill} {o.CurrentLevel}->{o.TargetLevel}",
            UpgradeKind.Evolution => $"EVRİM {o.Skill}",
            UpgradeKind.Passive => $"pasif {o.Passive}",
            UpgradeKind.Item => $"eşya {o.Item}",
            UpgradeKind.Boon => $"kutsama {o.Boon}",
            _ => o.Kind.ToString(),
        } + $" ({o.Rarity})";

        // ================= Ana döngü =================

        void Update()
        {
            if (finished) return;
            var run = RunManager.Instance;
            if (!started) { TryStart(); return; }
            if (run == null) { Problem("RunManager kayboldu"); Finish("RunManager yok"); return; }

            float rdt = Time.unscaledDeltaTime;
            Monitor(run, rdt);

            if (pendingChoice != null && run.CanChoose)
            {
                var opts = pendingChoice;
                pendingChoice = null;
                int pick = Best(opts, run);
                string all = string.Join(" | ", opts.Select(Describe));
                Line($"[{T(run)}] Seçim ({run.CurrentSource}): {all}  →  {Describe(opts[pick])}");
                choicesMade++;
                run.Choose(pick);
            }

            if (run.IsOver) return;
            if (maxGameTime > 0f && run.Elapsed >= maxGameTime) { Finish("SÜRE SINIRI (hayatta)"); return; }

            // Hızlandır: oyun normal hızdayken (seçim/duraklatma/geçiş dışında)
            var region = RegionDirector.Instance;
            bool transitioning = region != null && region.Transitioning;
            if (!run.IsChoosing && !run.IsPaused && !transitioning && Mathf.Approximately(Time.timeScale, 1f))
                Time.timeScale = speedUp;

            // Giriş animasyonunda (iniş, 3-2-1) oyuncu yürüyemez: yönlendirme ve takılma sayacı bekler
            if (run.IntroActive) { stuckShort = 0f; stillFor = 0f; return; }
            if (Time.deltaTime > 0f) Steer(run);
        }

        // ================= Hareket =================

        void Steer(RunManager run)
        {
            var pc = run.Player;
            var pos = pc.transform.position;
            pos.y = 0f;
            var em = EnemyManager.Instance;
            Vector3 away = Vector3.zero;
            int close = 0;
            Vector3 crowd = Vector3.zero;
            int crowdN = 0;

            if (em != null)
            {
                var list = em.Active;
                for (int i = 0; i < list.Count; i++)
                {
                    var e = list[i];
                    if (e == null || e.hp <= 0f) continue;
                    var ep = e.transform.position;
                    var off = new Vector3(pos.x - ep.x, 0f, pos.z - ep.z);
                    float d = off.magnitude;
                    if (d > 14f) continue;
                    float w = e.kind == EnemyKind.Boss || e.kind == EnemyKind.Dragon ? 5f : e.kind == EnemyKind.Elite || e.champion ? 2.5f : 1f;
                    if (e.kind == EnemyKind.Knight && e.charge != 0f) w = 6f;
                    float reach = d - e.radius;
                    if (reach < 2.2f) close++;
                    away += off / Mathf.Max(0.3f, d) * (w / Mathf.Max(0.5f, reach * reach));
                    crowd += ep;
                    crowdN++;
                }
            }

            // Önceden işaretlenen tehlikeler: güçlü itme, içindeysek atıl
            bool inDanger = false;
            Vector3 flee = Vector3.zero;
            foreach (var z in DangerZones.Active())
            {
                var off = pos - z.pos;
                float d = off.magnitude;
                float edge = z.radius + 1.5f;
                if (d > edge) continue;
                if (Time.time - z.born < Reaction) continue;
                // Bazı tehlikeleri hiç fark etmez (bölge başına sabit karar)
                float h = Mathf.Abs(Mathf.Sin(z.born * 12.9898f + z.pos.x * 78.233f + z.pos.z * 37.719f) * 43758.5453f) % 1f;
                if (h < MissChance) continue;
                var dir = d > 0.05f ? off / d : new Vector3(orbitSign, 0f, 0f);
                float k = 1f - d / edge;
                flee += dir * (6f + 14f * k);
                if (d < z.radius + 0.3f) inDanger = true;
            }

            // Gelen mermiler: yörüngesi üstümüzden geçecekse yana çekil (insan oyuncu da görüp kaçar)
            var shots = EnemyProjectiles.Instance;
            if (shots != null)
                for (int i = 0; i < shots.Count; i++)
                {
                    shots.Get(i, out var sp, out var sv);
                    var rel = new Vector3(sp.x - pos.x, 0f, sp.z - pos.z);
                    var v = new Vector3(sv.x, 0f, sv.z);
                    float vv = v.sqrMagnitude;
                    if (vv < 0.01f) continue;
                    float tca = -Vector3.Dot(rel, v) / vv;
                    if (tca < Reaction * 0.5f || tca > 1f) continue;
                    var closest = rel + v * tca;
                    float miss = closest.magnitude;
                    if (miss > 1.6f) continue;
                    var side = miss > 0.05f ? -closest / miss : new Vector3(-v.z, 0f, v.x).normalized;
                    flee += side * (5f + 8f * (1f - miss / 1.6f)) * (0.4f + 0.6f * skill);
                }

            // Hedefler: sandık > kullanılmamış sunak > açık portal
            Vector3? goal = null;
            float goalStop = 0f;
            var chests = ChestManager.Instance;
            if (chests != null)
            {
                chestSpots.Clear();
                chests.WaitingPositions(chestSpots);
                float bd = 45f;
                foreach (var c in chestSpots)
                {
                    float d = Vector3.Distance(pos, new Vector3(c.x, 0f, c.z));
                    if (d < bd) { bd = d; goal = c; goalStop = 0.5f; }
                }
            }
            if (goal == null)
            {
                float bd = 80f;
                foreach (var a in Altar.All)
                {
                    if (a == null || a.Used || !a.IsAwake || !a.isActiveAndEnabled) continue;
                    var ap = a.transform.position;
                    float d = Vector3.Distance(pos, new Vector3(ap.x, 0f, ap.z));
                    if (d < bd) { bd = d; goal = ap; goalStop = Altar.Radius * 0.5f; }
                }
            }
            var region = RegionDirector.Instance;
            // Kayıp Ruh: yakındaysa ve can yerindeyse kovala (lütuf verir); sunaktan önce
            if (region != null && region.Spirit.Active && run.PlayerHealth.Fraction > 0.3f)
            {
                var sp = region.Spirit.Position;
                float d = Vector3.Distance(pos, new Vector3(sp.x, 0f, sp.z));
                if (d < 35f && (goal == null || d < Vector3.Distance(pos, new Vector3(goal.Value.x, 0f, goal.Value.z)))) { goal = sp; goalStop = 0f; }
            }
            var boss = BossDirector.Instance;
            bool bossFight = boss != null && boss.IsFighting;
            if (goal == null && region != null && region.PortalOpen && !bossFight) { goal = region.PortalPosition; goalStop = 0f; }
            // Hedef lav nehrinin öbür yanındaysa önce köprüye git
            if (goal.HasValue) goal = KopruUzerinden(pos, goal.Value);

            Vector3 move = Vector3.zero;
            if (goal.HasValue)
            {
                var to = goal.Value - pos;
                to.y = 0f;
                float d = to.magnitude;
                if (d > goalStop) move += to / d * 1.6f;
            }

            // Düşman sürüsünün çevresinde dön (kiting: elmasları toplar, sıkışmaz)
            if (crowdN > 0)
            {
                var c = crowd / crowdN;
                var rad = pos - new Vector3(c.x, 0f, c.z);
                if (rad.sqrMagnitude > 0.01f)
                {
                    rad.Normalize();
                    var tangent = new Vector3(-rad.z, 0f, rad.x) * orbitSign;
                    move += tangent * 0.9f;
                }
            }
            if (Time.time > orbitFlipAt) { orbitFlipAt = Time.time + UnityEngine.Random.Range(6f, 14f); if (UnityEngine.Random.value < 0.4f) orbitSign = -orbitSign; }

            // Arena kenarından uzak dur
            float fromCenter = pos.magnitude;
            float soft = RunConfig.ArenaRadius * 0.65f;
            if (fromCenter > soft) move += -pos / fromCenter * (2.5f * (fromCenter - soft) / (RunConfig.ArenaRadius - soft));

            move += Vector3.ClampMagnitude(away, 4f) * (0.5f + 0.9f * skill) + flee;

            if (move.sqrMagnitude < 0.0004f) move = new Vector3(Mathf.Cos(Time.time * 0.3f), 0f, Mathf.Sin(Time.time * 0.3f)) * 0.5f;

            // Lavın içindeysek önce en yakın kıyıya çık
            if (Zemin.LavdaMi(pos.x, pos.z) && LavdanCikis(pos, out var kiyi)) move = kiyi * 3f + flee * 0.3f;

            // Arazi: tırmanılamayan yamaç, uçurum duvarı, lav ve engeller (kaya, mezar, ağaç) yolu kesiyorsa açık yöne dön
            move = YolBul(pos, move);

            // Sıkıştıysa (engelin arkasındaki hedef) bir süre yana kay, kenara takıldıysa zıpla
            if (Time.time < unstickUntil) move = unstickDir;
            else if (stuckShort > 0.8f)
            {
                var m = move.normalized;
                unstickDir = new Vector3(-m.z, 0f, m.x) * (UnityEngine.Random.value < 0.5f ? 1f : -1f) - m * 0.4f;
                unstickUntil = Time.time + 1.2f;
                stuckShort = 0f;
                unsticks++;
                move = unstickDir;
                pc.BotJump = true;
            }

            // Ayaz Rüzgârı itiyorsa itmeyi telafi et (insan oyuncu da rüzgâra karşı yönünü düzeltir)
            var push = pc.ExternalPush;
            push.y = 0f;
            float spd = Mathf.Max(1f, run.MoveSpeedNow);
            if (push.sqrMagnitude > 0.01f && move.sqrMagnitude > 0.0004f)
            {
                var want = move.normalized * spd - push;
                if (want.sqrMagnitude > 0.01f) move = want;
            }
            pc.BotWorldDir = move.normalized;

            // Şok dalgası yaklaşıyorsa üstünden zıpla (beceri düşükse bazen geç kalır)
            foreach (var w in Shockwaves.Active)
            {
                if (w.hit) continue;
                float gap = new Vector2(pos.x - w.center.x, pos.z - w.center.z).magnitude - w.Radius;
                float arrive = gap / ShockwaveRules.Speed;
                if (arrive > 0.04f && arrive < 0.16f && !waveJumped.Contains(w))
                {
                    waveJumped.Add(w);
                    if (UnityEngine.Random.value > (1f - skill) * 0.6f) { pc.BotJump = true; waveJumps++; }
                }
            }
            if (waveJumped.Count > 8) waveJumped.Clear();

            // Kemik çemberi / ateş duvarı gelirken atılarak içinden geç; o ana kadar atılmayı sakla
            bool saveDash = false;
            var flat = new Vector3(pos.x, 0f, pos.z);
            foreach (var r in DashHazards.Rings)
            {
                if (r.hit) continue;
                float arrive = (r.age < DashHazardRules.RingWindup ? DashHazardRules.RingWindup - r.age : 0f)
                    + (r.Radius - Vector3.Distance(flat, r.center)) / DashHazardRules.RingSpeed;
                HazardDash(pc, r, arrive, ref saveDash);
            }
            foreach (var w in DashHazards.Walls)
            {
                if (w.hit) continue;
                var local = w.Local(flat);
                if (Mathf.Abs(local.y) > DashHazardRules.WallHalfWidth) continue;
                float arrive = (w.age < DashHazardRules.WallWindup ? DashHazardRules.WallWindup - w.age : 0f)
                    + (local.x - w.Offset) / DashHazardRules.WallSpeed;
                HazardDash(pc, w, arrive, ref saveDash);
            }
            if (hazardDashed.Count > 8) hazardDashed.Clear();

            // Kül Öfkesi: kalabalığın ortasında ya da can azken patlat
            var ofke = KulOfkesi.Instance;
            if (ofke != null && ofke.Ready && (close >= 5 || run.PlayerHealth.Fraction < 0.35f)) { ofke.BotTrigger = true; ofkeUses++; }

            if (!saveDash && (inDanger || close >= (skill >= 0.9f ? 4 : 6)) && pc.DashCooldownRemaining <= 0f && !pc.IsDashing)
            {
                pc.BotDash = true;
                dashes++;
            }
        }

        void HazardDash(PlayerController pc, object hazard, float arrive, ref bool saveDash)
        {
            if (arrive < -0.05f) return;
            if (arrive < 1.6f) saveDash = true;
            if (arrive > 0.12f || hazardDashed.Contains(hazard) || pc.DashCooldownRemaining > 0f || pc.IsDashing) return;
            hazardDashed.Add(hazard);
            // Beceri düşükse bazen geç kalır
            if (UnityEngine.Random.value > (1f - skill) * 0.6f) { pc.BotDash = true; hazardDashes++; dashes++; }
        }

        // ================= Arazi =================

        static readonly float[] YolAcilari = { 0f, 25f, -25f, 50f, -50f, 75f, -75f, 100f, -100f, 135f, -135f, 180f };

        /// <summary>İstenen yön yürünemezse ona en yakın yürünebilir yönü seçer, sonra önündeki engelin teğetinden dolanır. Büyüklük korunur.</summary>
        Vector3 YolBul(Vector3 pos, Vector3 move)
        {
            float mag = move.magnitude;
            if (mag < 1e-3f) return move;
            var dir = AcikYon(pos, move / mag, orbitSign);
            var k = Engeller.Kacin(new Vector2(pos.x, pos.z), new Vector2(dir.x, dir.z), 0.6f);
            return new Vector3(k.x, 0f, k.y) * mag;
        }

        /// <summary>dir'e en yakın yürünebilir yön (hiçbiri değilse dir). sign: eşit seçeneklerde önce hangi yana dönülecek.</summary>
        public static Vector3 AcikYon(Vector3 pos, Vector3 dir, float sign = 1f)
        {
            foreach (float a in YolAcilari)
            {
                var d = Quaternion.Euler(0f, a * sign, 0f) * dir;
                if (Yurunur(pos, d)) return d;
            }
            return dir;
        }

        /// <summary>pos'tan d yönünde 3 m yürünebilir mi: 45°'den dik yokuş (oyuncunun eğim sınırı), lav ya da harita sınırı yok.</summary>
        public static bool Yurunur(Vector3 pos, Vector3 d)
        {
            bool lavda = Zemin.LavdaMi(pos.x, pos.z);
            float h0 = Zemin.Yukseklik(pos.x, pos.z);
            float sinir = RunConfig.ArenaRadius - 2f;
            for (int s = 1; s <= 3; s++)
            {
                var q = pos + d * s;
                if (q.x * q.x + q.z * q.z > sinir * sinir) return false;
                float h = Zemin.Yukseklik(q.x, q.z);
                if (h - h0 > 1.15f) return false;
                if (!lavda && Zemin.LavdaMi(q.x, q.z)) return false;
                h0 = h;
            }
            return true;
        }

        /// <summary>Lavın içinden en yakın kıyıya yön.</summary>
        public static bool LavdanCikis(Vector3 pos, out Vector3 yon)
        {
            for (float r = 1f; r <= 12f; r += 1f)
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI / 8f;
                    var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    var q = pos + d * r;
                    if (!Zemin.LavdaMi(q.x, q.z)) { yon = d; return true; }
                }
            yon = Vector3.zero;
            return false;
        }

        /// <summary>pos'tan hedefe düz yol lav nehrini kesiyorsa ara hedef olarak en uygun köprünün bu ya da öbür başını verir; kesmiyorsa hedefi.</summary>
        public static Vector3 KopruUzerinden(Vector3 pos, Vector3 hedef)
        {
            var H = Zemin.Harita;
            if (!H.lav || H.kopruler.Length == 0 || !LavKeser(pos, hedef)) return hedef;
            var p = new Vector2(pos.x, pos.z);
            var g = new Vector2(hedef.x, hedef.z);
            float best = float.MaxValue;
            Vector3 ara = hedef;
            for (int i = 0; i < H.kopruler.Length; i++)
            {
                H.Kopru(i, out var orta, out var dy);
                var n = new Vector2(-dy.y, dy.x);
                float yanP = Vector2.Dot(p - orta, n), yanG = Vector2.Dot(g - orta, n);
                if (Mathf.Sign(yanP) == Mathf.Sign(yanG)) continue;     // bu köprü iki yakayı birleştirmiyor
                float uzun = H.dereGen * 0.9f;
                var bas = orta + n * Mathf.Sign(yanP) * uzun;
                var son = orta - n * Mathf.Sign(yanP) * uzun;
                bool ustunde = Mathf.Abs(yanP) < uzun && Mathf.Abs(Vector2.Dot(p - orta, dy)) < H.kopruGen * 0.5f;
                float maliyet = (ustunde ? 0f : (p - bas).magnitude) + (bas - son).magnitude + (son - g).magnitude;
                if (maliyet >= best) continue;
                best = maliyet;
                var q = ustunde || (p - bas).magnitude < 2.5f ? son : bas;
                ara = new Vector3(q.x, 0f, q.y);
            }
            return ara;
        }

        /// <summary>pos→hedef doğrusu üstünde lav var mı (2 m'de bir bakar).</summary>
        public static bool LavKeser(Vector3 a, Vector3 b)
        {
            var d = new Vector3(b.x - a.x, 0f, b.z - a.z);
            float L = d.magnitude;
            for (float s = 1f; s < L; s += 2f)
            {
                var q = a + d * (s / L);
                if (Zemin.LavdaMi(q.x, q.z)) return true;
            }
            return false;
        }

        // ================= İzleme =================

        void OnLog(string condition, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            string key = type + ": " + condition;
            if (errorCounts.TryGetValue(key, out int n)) { errorCounts[key] = n + 1; return; }
            errorCounts[key] = 1;
            errorOrder.Add(key);
            var run = RunManager.Instance;
            string top = string.Join(" / ", (stack ?? "").Split('\n').Where(s => s.Trim().Length > 0).Take(4));
            Line($"[{T(run)}] !!! HATA {key}\n      at {top}");
            Flush();
        }

        void Problem(string msg, bool once = true)
        {
            if (once && !warnedOnce.Add(msg)) return;
            Line($"[{T(RunManager.Instance)}] ⚠ SORUN: {msg}");
            Flush();
        }

        void Monitor(RunManager run, float rdt)
        {
            if (rdt > 0.25f && Time.realtimeSinceStartup - realStart > 5f)
            {
                spikes++;
                if (rdt > worstFrame) worstFrame = rdt;
            }

            var pc = run.Player;
            var p = pc.transform.position;
            if (float.IsNaN(p.x) || float.IsNaN(p.z) || float.IsInfinity(p.x)) Problem("Oyuncu konumu NaN/sonsuz");
            if (new Vector2(p.x, p.z).magnitude > RunConfig.ArenaRadius + 1f) Problem($"Oyuncu arena dışında: {p}");
            if (p.y < -3f) Problem($"Oyuncu zeminin altına düştü: y={p.y:0.0}");
            if (p.y > 25f) Problem($"Oyuncu havada kaldı: y={p.y:0.0}");

            var hpObj = run.PlayerHealth;
            if (hpObj != null)
            {
                if (hpObj.Current > hpObj.Max + 0.01f) Problem($"Can üst sınırı aştı: {hpObj.Current:0.0}/{hpObj.Max:0.0}");
                if (float.IsNaN(hpObj.Current)) Problem("Can NaN");
                if (hpObj.Current < lastHp - 0.01f)
                {
                    hits++;
                    string cause = HitCause(run);
                    hitCauses[cause] = (hitCauses.TryGetValue(cause, out int hc) ? hc : 0) + 1;
                    recentHits.Enqueue($"{T(run)} -{lastHp - hpObj.Current:0} ({cause}) → {hpObj.Current:0}");
                    while (recentHits.Count > 8) recentHits.Dequeue();
                }
                lastHp = hpObj.Current;
            }

            var em = EnemyManager.Instance;
            if (em != null)
            {
                if (em.Active.Count > 700) Problem($"Düşman sayısı çok yüksek: {em.Active.Count}");
                for (int i = 0; i < em.Active.Count; i += 7)
                {
                    var e = em.Active[i];
                    if (e == null) { Problem("Aktif listede yok edilmiş düşman (null)"); break; }
                    var ep = e.transform.position;
                    if (float.IsNaN(ep.x) || float.IsNaN(e.hp)) { Problem($"Düşman NaN: {e.kind}"); break; }
                    if (new Vector2(ep.x, ep.z).magnitude > RunConfig.ArenaRadius + 30f) Problem($"Düşman arenadan çok uzakta: {e.kind} {ep}");
                }
            }

            if (run.IsOver) return;

            // Donma: oyun durmuş ama seçim/duraklatma/geçiş yok
            var region = RegionDirector.Instance;
            bool transitioning = region != null && region.Transitioning;
            if (Time.timeScale == 0f && !run.IsChoosing && !run.IsPaused && !transitioning) frozenFor += rdt; else frozenFor = 0f;
            if (frozenFor > 8f) Problem("Oyun 8 sn'den uzun süre timeScale=0'da kaldı (seçim/duraklatma yok)");
            if (run.IsChoosing && !run.CanChoose && pendingChoice == null) choiceOpenFor += rdt; else choiceOpenFor = 0f;
            if (choiceOpenFor > 10f) Problem("Seçim meşgul ama kart yok (levelUpBusy takıldı?)");
            if (run.CanChoose && pendingChoice == null)
            {
                choiceOpenFor += rdt;
                if (choiceOpenFor > 3f) { Problem("ChoiceOpened olayı gelmeden kart bekliyor; bot 1. kartı seçti", false); run.Choose(0); choiceOpenFor = 0f; }
            }

            // Süre ilerliyor mu?
            if (Time.timeScale > 0f && !run.IsChoosing && !transitioning)
            {
                if (run.Elapsed <= lastElapsed + 1e-5f) stalledFor += rdt; else stalledFor = 0f;
                if (stalledFor > 6f) Problem("Oyun hızı > 0 ama koşu süresi ilerlemiyor");
            }
            lastElapsed = run.Elapsed;

            // Takılma: bot hareket etmek istediği halde yerinde sayıyor
            if (Time.deltaTime > 0f && pc.BotWorldDir.HasValue)
            {
                if ((p - lastPos).sqrMagnitude < 0.0004f) { stillFor += Time.deltaTime; stuckShort += Time.deltaTime; } else { stillFor = 0f; stuckShort = 0f; }
                if (stillFor > 6f) { Problem($"Oyuncu 6 oyun-sn hareket edemedi (takıldı?) konum {p}", false); stillFor = -30f; }
            }
            lastPos = p;

            // Boss gecikmesi
            var boss = BossDirector.Instance;
            if (boss != null && !boss.HasArrived && !boss.IsDefeated && run.Elapsed > boss.NextBossTime + 25f)
                Problem($"Boss zamanı geçti ({boss.NextBossTime:0}s) ama boss gelmedi");

            // Sayaçlar
            if (chests != null && chests.Waiting > chestsSeen) chestsSeen = chests.Waiting;
            int used = Altar.All.Count(a => a != null && a.Used);
            // Bölge değişince sunaklar sıfırlanır: sayaç da bölge başına
            if (used < altarsUsedSeen) altarsUsedSeen = used;
            if (used > altarsUsedSeen) { altarsTotal += used - altarsUsedSeen; altarsUsedSeen = used; Line($"[{T(run)}] Sunak kullanıldı (bölgede {used}, toplam {altarsTotal})"); }
            if (region != null && region.PortalsTaken > portalsSeen) { portalsSeen = region.PortalsTaken; Line($"[{T(run)}] Portal geçildi → {region.Current}"); }

            if (run.Elapsed >= nextTimeline)
            {
                nextTimeline += 60f;
                Line($"[{T(run)}] Sv {run.Xp.Level} · can {hpObj?.Current:0}/{hpObj?.Max:0} · öldürme {run.Kills} · düşman {em?.Active.Count} · bölge {region?.Current} · " +
                     $"silahlar {string.Join(",", run.Skills.Select(kv => kv.Key + ":" + kv.Value))} · evrim {run.Stats.EvolvedCount} · darbe {hits} · atılma {dashes}");
            }

            if (Time.realtimeSinceStartup - lastFlush > 5f) Flush();
        }
        ChestManager chests => ChestManager.Instance;

        readonly Dictionary<string, int> hitCauses = new Dictionary<string, int>();
        readonly Queue<string> recentHits = new Queue<string>();

        /// <summary>Darbeyi en olası kaynağa bağlar: tehlike bölgesi, temas eden düşman ya da uzaktan (mermi/patlama).</summary>
        static string HitCause(RunManager run)
        {
            var pos = run.Player.transform.position;
            pos.y = 0f;
            foreach (var w in Shockwaves.Active)
                if (w.hit && Mathf.Abs((pos - w.center).magnitude - w.Radius) < 1.5f) return "şok dalgası";
            foreach (var r in DashHazards.Rings)
                if (r.hit && Mathf.Abs((new Vector3(pos.x, 0f, pos.z) - r.center).magnitude - r.Radius) < 1.5f) return "kemik çemberi";
            foreach (var w in DashHazards.Walls)
                if (w.hit && Mathf.Abs(w.Local(pos).x - w.Offset) < 2f) return "ateş duvarı";
            foreach (var z in DangerZones.Active())
                if ((pos - z.pos).magnitude < z.radius + 0.5f) return "işaretli tehlike";
            var em = EnemyManager.Instance;
            if (em == null) return "?";
            Enemy best = null;
            float bd = float.MaxValue;
            foreach (var e in em.Active)
            {
                if (e == null || e.hp <= 0f) continue;
                var ep = e.transform.position;
                float d = new Vector2(ep.x - pos.x, ep.z - pos.z).magnitude - e.radius;
                if (d < bd) { bd = d; best = e; }
            }
            if (best != null && bd < 1.6f) return best.kind + (best.champion ? "(şampiyon)" : "") + (best.charge > 0f ? "(hücum)" : "");
            return "uzaktan (mermi/patlama)";
        }

        void OnEnded(bool won)
        {
            var run = RunManager.Instance;
            Finish(won ? "ZAFER" : "ÖLÜM");
        }

        void Finish(string result)
        {
            if (finished) return;
            finished = true;
            var run = RunManager.Instance;
            if (run && run.Player) run.Player.BotWorldDir = null;
            var sb = new StringBuilder();
            sb.AppendLine($"=== SONUÇ: {result} ===");
            if (run)
            {
                var boss = BossDirector.Instance;
                sb.AppendLine($"Süre {ModeRules.FormatTime(run.Elapsed)} · seviye {run.Xp.Level} · öldürme {run.Kills} · ara boss {run.MiniBossKills} · boss {(boss ? boss.Defeated : 0)} · portal {portalsSeen}");
                sb.AppendLine($"Silahlar: {string.Join(", ", run.Skills.Select(kv => kv.Key + " " + kv.Value + (run.Stats.IsEvolved(kv.Key) ? "*" : "")))}");
                var st = run.Stats;
                sb.AppendLine($"Çarpanlar: hasar x{st.DamageMul:0.00} · bekleme x{st.CooldownMul:0.00} · alan x{st.AreaMul:0.00} · kritik %{st.CritChance * 100f:0} · ek mermi {st.ExtraProjectiles} · eşya {run.Items.Total}");
                sb.AppendLine($"Hasar: {string.Join(", ", run.Skills.Keys.Select(k => k + " " + run.DamageOf(k).ToString("0")))}");
                sb.AppendLine($"Sunak {altarsTotal} · Seçim {choicesMade} · darbe {hits} · atılma {dashes} · dalga zıplaması {waveJumps} · tehlike atılması {hazardDashes} · kül öfkesi {ofkeUses} · sıkışıp kayma {unsticks} · gerçek süre {Time.realtimeSinceStartup - realStart:0}s · {spikes} kare takılması (en kötü {worstFrame * 1000f:0} ms)");
            }
            if (hitCauses.Count > 0)
                sb.AppendLine("Darbe kaynakları: " + string.Join(", ", hitCauses.OrderByDescending(kv => kv.Value).Select(kv => kv.Key + " " + kv.Value)));
            if (result == "ÖLÜM" && recentHits.Count > 0)
                sb.AppendLine("Son darbeler: " + string.Join("  ·  ", recentHits));
            sb.AppendLine(errorOrder.Count == 0 ? "Hata yok." : $"{errorOrder.Count} farklı hata:");
            foreach (var k in errorOrder) sb.AppendLine($"  x{errorCounts[k]}  {k}");
            sb.Append(warnedOnce.Count == 0 ? "Sorun yok." : $"{warnedOnce.Count} sorun uyarısı (yukarıda).");
            Summary = sb.ToString();
            Line(Summary);
            Flush();
            if (run && !run.IsOver) run.SetPaused(true); else Time.timeScale = 0f;
        }

        // ================= Rapor =================

        static string T(RunManager run) => run ? ModeRules.FormatTime(run.Elapsed) : "--:--";

        void Line(string s) => log.AppendLine(s);

        void Flush()
        {
            lastFlush = Time.realtimeSinceStartup;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
                File.WriteAllText(ReportPath, log.ToString(), new UTF8Encoding(false));
            }
            catch (Exception) { }
        }
    }
}
