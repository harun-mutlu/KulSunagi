using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace KulSunagi
{
    /// <summary>Kart ekranını açan kaynak: seviye atlama, güç sunağı ya da hazine (sandık / hazine sunağı).</summary>
    public enum ChoiceSource { LevelUp, Altar, Treasure, Silah }

    /// <summary>Bir koşunun durumu: kahraman, süre, tecrübe, silahlar, eşyalar, kartlar, can, kazanma/ölüm.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class RunManager : MonoBehaviour
    {
        public const float PlayerInvulnerability = 0.45f;
        const float SlowMoDuration = 0.45f;
        const float CloseDuration = 0.35f;
        /// <summary>Boss ölünce zafer ekranından önce geçen süre (kalan düşmanlar dağılır).</summary>
        public const float VictoryDelay = 3.5f;

        public static RunManager Instance { get; private set; }
        /// <summary>Yeniden başlatınca seçim ekranında önceden işaretli gelir.</summary>
        public static CharacterId LastCharacter = CharacterId.Buyucu;
        /// <summary>Seçim ekranında işaretli mod; yeniden başlatınca korunur.</summary>
        public static RunMode LastMode = RunMode.Bolum;

        /// <summary>Son seçilen zorluk (kayıtlı, bozuksa Normal).</summary>
        public static Zorluk LastDifficulty
        {
            get => AchievementBook.Shared.AcikOlan(ZorlukKurallari.FromSaved(PlayerPrefs.GetInt("Ayar.Zorluk", (int)Zorluk.Normal)));
            set { PlayerPrefs.SetInt("Ayar.Zorluk", (int)value); PlayerPrefs.Save(); }
        }
        const string RecordKey = "SonsuzRekor";

        /// <summary>Sonsuz modda en uzun hayatta kalma süresi (sn).</summary>
        public static float EndlessRecord
        {
            get => PlayerPrefs.GetFloat(RecordKey, 0f);
            private set { PlayerPrefs.SetFloat(RecordKey, value); PlayerPrefs.Save(); }
        }

        [SerializeField] RunConfig config;
        [SerializeField] PlayerController player;

        readonly System.Random rng = new System.Random();
        readonly Dictionary<SkillId, int> skills = new Dictionary<SkillId, int>();
        readonly float[] damageBySkill = new float[Enum.GetValues(typeof(SkillId)).Length];
        readonly KosuKaydi kayit = new KosuKaydi();
        /// <summary>Tab ekranının ayrıntıları: silah/pasif/eşya başına öldürme, alınma sayısı, alındığı an.</summary>
        public KosuKaydi Kayit => kayit;
        readonly Queue<(ChoiceSource source, List<UpgradeOption> options)> rewards = new Queue<(ChoiceSource, List<UpgradeOption>)>();
        List<UpgradeOption> currentChoices;
        int pendingLevels;
        bool levelUpBusy, victoryPending;
        float xpCarry, lastShield = float.NegativeInfinity;
        InputAction pauseAction;

        public RunConfig Config => config;
        public PlayerController Player => player;
        public PlayerStats Stats { get; } = new PlayerStats();
        public XpProgression Xp { get; } = new XpProgression();
        public Inventory Items { get; } = new Inventory();
        public Health PlayerHealth { get; private set; }
        public IReadOnlyDictionary<SkillId, int> Skills => skills;
        public CharacterId Character { get; private set; }
        public RunMode Mode { get; private set; } = RunMode.Bolum;
        public Zorluk Difficulty { get; private set; } = Zorluk.Normal;
        /// <summary>Giriş animasyonu sürüyor: süre akmaz, düşman doğmaz, hasar yok, duraklatma kapalı.</summary>
        public bool IntroActive { get; set; }

        /// <summary>Bu koşu kalan Yeniden Seç / Ele hakları (Kül geliştirmesinden).</summary>
        public int RerollsLeft { get; private set; }
        public int BanishesLeft { get; private set; }
        /// <summary>Koşu başındaki haklar: 0 ise o düğme hiç görünmez.</summary>
        public int RerollsOwned { get; private set; }
        public int BanishesOwned { get; private set; }
        /// <summary>Bu koşu elenen kart anahtarları.</summary>
        readonly HashSet<string> banned = new HashSet<string>();
        /// <summary>Ele sonrası tek yuvaya yeni kart geldi (yuva, kart).</summary>
        public event Action<int, UpgradeOption> ChoiceSlotReplaced;
        /// <summary>Yeniden Seç: üç kart yenilendi.</summary>
        public event Action<IReadOnlyList<UpgradeOption>> ChoiceRerolled;

        public bool CanReroll => currentChoices != null && (ChoiceRules.Usable(CurrentSource, RerollsLeft) || (freeReroll && CurrentSource == ChoiceSource.LevelUp));
        /// <summary>Talih Kuşu: her seviye ekranında 1 ücretsiz yeniden seçme.</summary>
        bool freeReroll;
        /// <summary>Düğmenin görünmesi için sayılan hak (Talih Kuşu evrimi dahil).</summary>
        public int RerollsShown => RerollsOwned + (Stats.IsEvolved(PassiveId.Talih) ? 1 : 0);
        /// <summary>Şu an kullanılabilecek yeniden seçme (ücretsiz dahil).</summary>
        public int RerollsAvailable => RerollsLeft + (freeReroll ? 1 : 0);
        public bool CanBanish => currentChoices != null && ChoiceRules.Usable(CurrentSource, BanishesLeft);
        /// <summary>Bu yuvadaki kart elenebilir mi (Can İksiri havuzda değil, elenmez).</summary>
        public bool CanBanishAt(int i) => CanBanish && i >= 0 && i < currentChoices.Count && currentChoices[i].Kind != UpgradeKind.Heal;

        /// <summary>Yeniden Seç: hak düşer, üç kart yeniden çekilir.</summary>
        public void Reroll()
        {
            if (!CanReroll) return;
            if (freeReroll && CurrentSource == ChoiceSource.LevelUp) freeReroll = false; else RerollsLeft--;
            currentChoices = UpgradePicker.Pick(skills, Stats, rng, luck: Stats.Luck, banned: banned);
            ChoiceRerolled?.Invoke(currentChoices);
        }

        /// <summary>Ele: kart koşu boyunca havuzdan çıkar, yalnız o yuvaya ekrandakilerle çakışmayan yeni kart gelir.</summary>
        public void Banish(int index)
        {
            if (!CanBanish || index < 0 || index >= currentChoices.Count) return;
            var gone = currentChoices[index];
            if (gone.Kind == UpgradeKind.Heal) return; // iksir havuzda değil, elenecek bir şey yok
            BanishesLeft--;
            banned.Add(gone.Key);
            var exclude = new HashSet<string>(banned);
            foreach (var o in currentChoices) exclude.Add(o.Key);
            var fresh = UpgradePicker.PickOne(skills, Stats, rng, exclude, Stats.Luck);
            currentChoices[index] = fresh;
            ChoiceSlotReplaced?.Invoke(index, fresh);
        }
        /// <summary>Sonsuz modda bu koşu rekoru kırdı mı (bitişte belli olur).</summary>
        public bool NewRecord { get; private set; }
        public float Elapsed { get; private set; }
        public int Kills { get; private set; }
        /// <summary>Kahraman seçildi, koşu başladı.</summary>
        public bool Started { get; private set; }
        /// <summary>Kart dizisi sürüyor (ağır çekim, kartlar ya da kapanış).</summary>
        public bool IsChoosing => levelUpBusy;
        /// <summary>Kartlar ekranda ve seçim yapılabilir.</summary>
        public bool CanChoose => currentChoices != null;
        public ChoiceSource CurrentSource { get; private set; }
        public bool IsPaused { get; private set; }
        /// <summary>Doğruysa Esc/P duraklatmayı değiştirmez (ör. ayarlar paneli açıkken).</summary>
        public Func<bool> PauseBlocker;
        public bool IsOver { get; private set; }
        public bool Won { get; private set; }
        /// <summary>Bu koşuda öldürülen ara boss sayısı.</summary>
        public int MiniBossKills { get; private set; }
        public int TrialsWon { get; private set; }
        public int SpiritsCaught { get; private set; }
        void OnTrialEnded(bool won) { if (won) TrialsWon++; }
        void OnSpiritCaught(RuhLutfu _) => SpiritsCaught++;
        /// <summary>Koşu bitince kazanılan Kül (bitişte belli olur).</summary>
        public int KulEarned { get; private set; }
        /// <summary>Biten koşunun geçmiş satırı (bitişte yazılır).</summary>
        public GecmisKaydi SonKayit { get; private set; }
        /// <summary>Bu koşuda açılan başarımlar (bitişte belli olur).</summary>
        public IReadOnlyList<AchievementId> NewAchievements { get; private set; } = Array.Empty<AchievementId>();
        public int AchievementKul { get; private set; }
        /// <summary>Kalan Yeniden Doğuş hakkı.</summary>
        public int RevivesLeft { get; private set; }
        /// <summary>Ölünce dirilme süresi kadar dokunulmazlık.</summary>
        const float ReviveInvulnerable = 2.5f;
        /// <summary>Koruyucu kalkan şu an hazır mı.</summary>
        public bool ShieldReady => Stats.ShieldInterval > 0f && Elapsed - lastShield >= Stats.ShieldInterval;

        public event Action RunStarted;
        public event Action<ChoiceSource> ChoiceStarting;
        public event Action<IReadOnlyList<UpgradeOption>> ChoiceOpened;
        public event Action<int> ChoiceClosed;
        public event Action<bool> RunEnded;
        public event Action<bool> PauseChanged;
        public event Action PlayerHit;
        /// <summary>Canın beşte birinden büyük vuruş (miktar).</summary>
        public event Action<float> HeavyHit;
        public event Action ShieldBlocked;
        public event Action<SkillId, int> SkillLeveled;
        public event Action<ItemId> ItemGained;
        public event Action<SkillId> SkillEvolved;
        public event Action<PassiveId> PassiveEvolved;
        /// <summary>Yeni evrim hakkı kazanıldı (10.000, 22.500, 37.500 ... öldürmede).</summary>
        public event Action EvolutionRightEarned;

        int evrimKullanilan;
        /// <summary>Kullanılmamış evrim hakkı: ilki 10.000 öldürmede, her sonraki 2.500 daha pahalı.</summary>
        public int EvrimHakki => EvrimKurallari.Kazanilan(Kills) - evrimKullanilan;

        /// <summary>Tüccarda silah evrimi: hak düşer.</summary>
        public bool Evrimlestir(SkillId id)
        {
            if (EvrimHakki <= 0 || !EvrimKurallari.HazirSilahlar(skills, Stats).Contains(id)) return false;
            evrimKullanilan++;
            Stats.Evolve(id);
            SkillEvolved?.Invoke(id);
            return true;
        }

        /// <summary>Tüccarda pasif evrimi: hak düşer.</summary>
        public bool Evrimlestir(PassiveId id)
        {
            if (EvrimHakki <= 0 || !EvrimKurallari.HazirPasifler(Stats).Contains(id)) return false;
            if (!Stats.Evolve(id)) return false;
            evrimKullanilan++;
            if (id == PassiveId.Dayaniklilik) { PlayerHealth.SetMax(Stats.MaxHealth, fill: false); PlayerHealth.Heal(PasifEvrimInfo.DevYurekCan); }
            PassiveEvolved?.Invoke(id);
            return true;
        }

        /// <summary>Vampir evrimi: tam candayken taşan can çalma bu kalkana dolar.</summary>
        public float VampirKalkani { get; private set; }
        /// <summary>Oyuncuya en son işlenen vuruş (Diken Zırh geri yansıtır).</summary>
        public float LastDealt { get; private set; }
        int devYurekBolge = -1;
        float nextBlackHole, nextTimeBend;
        public event Action Revived;
        /// <summary>Oyuncu düştü, dirilme hakkı var: oyun durur, ekranda "Diril / Pes et" sorulur.</summary>
        public event Action RevivePrompt;
        public bool AwaitingRevive { get; private set; }

        public int LevelOf(SkillId id) => skills.TryGetValue(id, out var l) ? l : 0;
        /// <summary>Silahın gösterilen adı: evrimleştiyse evrim adı.</summary>
        public string SkillName(SkillId id) => Stats.IsEvolved(id) ? EvolutionInfo.Title(id) : SkillInfo.Title(id);

        /// <summary>Silahın bu koşuda verdiği toplam hasar (taşan hasar sayılmaz).</summary>
        public float DamageOf(SkillId id) => damageBySkill[(int)id];
        public void RecordDamage(SkillId id, float amount) { if (amount > 0f) damageBySkill[(int)id] += amount; }
        /// <summary>Son vuruşu bu silah yaptı.</summary>
        public void RecordKill(SkillId id) => kayit.Oldurdu(id);
        /// <summary>Silahın elde edildiğinden beri saniyelik hasarı.</summary>
        public float DpsOf(SkillId id) => KosuKaydi.Dps(DamageOf(id), Elapsed, kayit.Since(id));

        float leechPool;
        /// <summary>Kan Emici: verilen hasarın payı havuza girer, havuz saniyede en çok LeechCap kadar can doldurur.</summary>
        public void Leech(float dealt) { if (Stats.LifeSteal > 0f) leechPool = PlayerStats.LeechPool(leechPool, dealt, Stats.LifeSteal * Stats.LifeStealMul); }

        /// <summary>Süreli pasif evrimleri: Kara Delik çekimi, Zaman Bükücü yenilemesi.</summary>
        void PassiveEvolutionTick()
        {
            if (Stats.IsEvolved(PassiveId.Miknatis) && Elapsed >= nextBlackHole)
            {
                nextBlackHole = Elapsed + 0.5f;
                if (GemManager.Instance) GemManager.Instance.AttractAll();
            }
            if (Stats.IsEvolved(PassiveId.SeriEl) && Elapsed >= nextTimeBend)
            {
                if (nextTimeBend > 0f)
                {
                    ZamanBukucu.Yenile();
                    var fx = Effects.Instance;
                    if (fx) fx.Ring(player.transform.position + Vector3.up * 0.15f, 2.5f, new Color(0.7f, 0.85f, 1f), 0.35f, 0.4f);
                }
                nextTimeBend = Elapsed + PasifEvrimInfo.ZamanBukucuAralik;
            }
        }

        /// <summary>Göğe Sıçrayış: yüksekten inişte çevreye şok dalgası.</summary>
        void OnPlayerLanded(float airTime)
        {
            if (!Stats.IsEvolved(PassiveId.Yaylanma) || airTime < PasifEvrimInfo.SicrayisEnAzHava || EnemyManager.Instance == null) return;
            var c = player.transform.position;
            float r = PasifEvrimInfo.SicrayisYaricap * Stats.AreaMul;
            float dmg = PasifEvrimInfo.SicrayisHasari(Xp.Level) * Stats.DamageMul;
            EnemyManager.Instance.Within(c, r, frostBuffer);
            foreach (var e in frostBuffer)
                if (e.index >= 0)
                {
                    var away = e.pos - c; away.y = 0f;
                    EnemyManager.Instance.Damage(e, dmg, away.sqrMagnitude > 0.01f ? away.normalized * 6f : Vector3.zero, null);
                }
            var fx = Effects.Instance;
            var col = new Color(1f, 0.85f, 0.45f);
            if (fx) { fx.Ring(c + Vector3.up * 0.1f, r, col, 0.4f, 0.45f); fx.SparkCircle(c + Vector3.up * 0.3f, r * 0.6f, col, 24); }
            FollowCamera.Shake(0.15f);
            GameAudio.Play("dash", 0.5f, 0.1f, 0.1f, 0.7f);
        }

        void Awake()
        {
            Instance = this;
            Altar.TrialEnded += OnTrialEnded;
            KayipRuh.Caught += OnSpiritCaught;
            Time.timeScale = 0f; // kahraman seçilene kadar dünya durur
            gameObject.AddComponent<RegionDirector>();
            // Sonradan eklenen silahlar: sahne yeniden kurulmadan da çalışsın
            if (!GetComponent<FlameTrailSkill>()) gameObject.AddComponent<FlameTrailSkill>();
            if (!GetComponent<FrostLanceSkill>()) gameObject.AddComponent<FrostLanceSkill>();
            if (!GetComponent<MeteorSkill>()) gameObject.AddComponent<MeteorSkill>();
            if (!GetComponent<TornadoSkill>()) gameObject.AddComponent<TornadoSkill>();
            if (!GetComponent<ChainSkill>()) gameObject.AddComponent<ChainSkill>();
            if (!GetComponent<GorselYoneticisi>()) gameObject.AddComponent<GorselYoneticisi>();
            if (!GetComponent<KulOfkesi>()) gameObject.AddComponent<KulOfkesi>();
            if (!GetComponent<EvrimTuccari>()) gameObject.AddComponent<EvrimTuccari>();
            PlayerHealth = new Health(Stats.MaxHealth, PlayerInvulnerability);
            pauseAction = Kontroller.Al(Eylem.Duraklat); // P (değişebilir) + Esc + gamepad Start
        }

        void OnDestroy()
        {

            Altar.TrialEnded -= OnTrialEnded;
            KayipRuh.Caught -= OnSpiritCaught;
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        void Start()
        {
            var boss = BossDirector.Instance;
            if (player != null) player.Landed += OnPlayerLanded;
            if (boss != null) boss.BossDefeated += () => { if (ModeRules.BossEndsRun(Mode, boss.Defeated)) StartCoroutine(VictoryRoutine()); };
        }

        /// <summary>Seçilen kahramanla koşuyu başlatır.</summary>
        public void StartRun(CharacterId id) => StartRun(id, LastMode);

        public void StartRun(CharacterId id, RunMode mode) => StartRun(id, mode, LastDifficulty);

        public void StartRun(CharacterId id, RunMode mode, Zorluk zorluk)
        {
            if (Started) return;
            Mode = mode;
            Difficulty = zorluk;
            LastDifficulty = zorluk;
            LastMode = mode;
            Character = id;
            LastCharacter = id;
            CharacterInfo.Apply(id, Stats);
            KulBank.Shared.ApplyTo(Stats);
            RevivesLeft = KulBank.Shared.Revives;
            RerollsLeft = RerollsOwned = KulBank.Shared.Rank(KulUpgrade.YenidenSec);
            BanishesLeft = BanishesOwned = KulBank.Shared.Rank(KulUpgrade.Ele);

            banned.Clear();
            slowUntil = 0f;
            speedBoostUntil = 0f;
            Atilma.Sifirla();
            PlayerHealth = new Health(Stats.MaxHealth, PlayerInvulnerability);
            skills.Clear();
            skills[CharacterInfo.StartSkill(id)] = 1;
            Array.Clear(damageBySkill, 0, damageBySkill.Length);
            kayit.Sifirla();
            kayit.Aldi(CharacterInfo.StartSkill(id), 0f);
            Started = true;
            player.SetCharacter(id);
            player.Teleport(Zemin.BaslangicNoktasi);
            if (FollowCamera.Instance) FollowCamera.Instance.SnapToTarget();
            Time.timeScale = 1f;
            RunStarted?.Invoke();
        }

        void Update()
        {
            if (!Started) return;
            if (RegionDirector.Instance != null && RegionDirector.Instance.Transitioning) return;
            if (pauseAction.WasPressedThisFrame() && !levelUpBusy && !IsOver && !AwaitingRevive && !IntroActive && !(PauseBlocker != null && PauseBlocker())) SetPaused(!IsPaused);
            if (IsOver || IsPaused || !GirisKurallari.ClockRuns(IntroActive)) return;

            float dt = Time.deltaTime;
            Elapsed += dt;
            if (PlayerHealth.IsDead)
            {
                if (AwaitingRevive) return;
                switch (DeathRules.Outcome(RevivesLeft, OtoOyuncu.Instance != null))
                {
                    case DeathOutcome.AutoRevive: Revive(); break;
                    case DeathOutcome.Prompt:
                        AwaitingRevive = true;
                        Time.timeScale = 0f;
                        RevivePrompt?.Invoke();
                        return;
                    default: End(false); return;
                }
            }
            if (Stats.Regen > 0f) PlayerHealth.Heal(Stats.Regen * Stats.RegenMul(PlayerHealth.Fraction) * dt);
            if (leechPool > 0f)
            {
                float h = Mathf.Min(leechPool, PlayerStats.LeechCap * dt);
                float missing = PlayerHealth.Max - PlayerHealth.Current;
                PlayerHealth.Heal(h);
                if (h > missing && Stats.IsEvolved(PassiveId.KanEmici))
                    VampirKalkani = Mathf.Min(PasifEvrimInfo.VampirKalkanEnFazla, VampirKalkani + h - Mathf.Max(0f, missing));
                leechPool -= h;
            }
            PassiveEvolutionTick();
            if (levelUpBusy || victoryPending) return;
            if (pendingLevels > 0)
            {
                pendingLevels--;
                StartCoroutine(ChoiceRoutine(ChoiceSource.LevelUp, null));
            }
            else if (rewards.Count > 0)
            {
                var (source, options) = rewards.Dequeue();
                StartCoroutine(ChoiceRoutine(source, options));
            }
        }

        /// <summary>Seviye atlayınca maks canın bu oranı kadar iyileşir.</summary>
        /// <summary>Seviye atlayınca canın bu kadarı dolar (bot testi: 0.4 ile can hiç düşmüyor, 0.2 ile 5. dakikada ölüyordu).</summary>
        public const float LevelUpHeal = 0.3f;

        public void AddXp(int amount)
        {
            xpCarry += amount * Stats.XpMul;
            int whole = Mathf.FloorToInt(xpCarry);
            xpCarry -= whole;
            int gained = Xp.Add(whole);
            if (gained <= 0) return;
            pendingLevels += gained;
            PlayerHealth.Heal(PlayerHealth.Max * LevelUpHeal * gained);
        }

        public void AddMiniBossKill() => MiniBossKills++;

        /// <summary>Ekrandaki "Diril" düğmesi.</summary>
        public void AcceptRevive()
        {
            if (!AwaitingRevive) return;
            AwaitingRevive = false;
            Time.timeScale = 1f;
            Revive();
        }

        /// <summary>Ekrandaki "Pes et" düğmesi.</summary>
        public void GiveUp()
        {
            if (!AwaitingRevive) return;
            AwaitingRevive = false;
            Time.timeScale = 1f;
            End(false);
        }

        void Revive()
        {

            RevivesLeft--;
            PlayerHealth.Revive(0.5f, Elapsed + ReviveInvulnerable - PlayerInvulnerability);
            if (EnemyProjectiles.Instance) EnemyProjectiles.Instance.Clear();
            var fx = Effects.Instance;
            var p = player.transform.position;
            if (fx)
            {
                fx.Ring(p + Vector3.up * 0.15f, 9f, new Color(1f, 0.6f, 0.25f), 0.8f, 1f);
                fx.LightFlash(p + Vector3.up * 2f, new Color(1f, 0.6f, 0.25f), 10f, 14f, 0.8f);
            }
            if (EnemyManager.Instance) EnemyManager.Instance.KnockbackArea(p, 7f, 14f);
            FollowCamera.Shake(0.6f);
            Revived?.Invoke();
        }

        public void AddKill()
        {
            Kills++;
            if (Kills == EvrimKurallari.HakEsigi(EvrimKurallari.Kazanilan(Kills))) EvolutionRightEarned?.Invoke();
            if (Stats.KillHealChance > 0f && UnityEngine.Random.value < Stats.KillHealChance) PlayerHealth.Heal(2f);
            if (Stats.BloodMoonDamage > 0f && KanAyi.Active) PlayerHealth.Heal(PlayerStats.BloodMoonKillHeal);
        }

        /// <summary>Sunak ya da sandık ödülünü sıraya koyar; sıradaki kart ekranında açılır.</summary>
        public void QueueReward(ChoiceSource source, List<UpgradeOption> options) => rewards.Enqueue((source, options));

        /// <summary>Hazine ödülü: şansa göre tek bir eşya.</summary>
        public List<UpgradeOption> RollItem()
        {
            var id = ItemInfo.Roll(rng, Stats.Luck, Items.Count);
            // Bütün eşyalar dolduysa sandık tek bir kutsama verir
            if (id == null) return new List<UpgradeOption> { RollBoons()[0] };
            return new List<UpgradeOption> { UpgradeOption.ForItem(id.Value, Items.Count(id.Value)) };
        }

        public List<UpgradeOption> RollBoons() => BoonInfo.Pick(rng, Stats.Luck, atilma: Atilma.HakEklenebilir);

        /// <summary>Silah sunağı: yalnız silah kartları (yuva boşsa yeni silah, doluysa eldekilere +1); hiçbiri yoksa kutsama.</summary>
        public List<UpgradeOption> RollWeapons()
        {
            var l = UpgradePicker.PickWeapons(skills, Stats, rng, 3, Stats.Luck, banned);
            return l.Count > 0 ? l : RollBoons();
        }

        /// <summary>Atılma hakları: 1 ile başlar, sunak kutsamasıyla en fazla 3.</summary>
        public AtilmaHaklari Atilma { get; } = new AtilmaHaklari();

        float invulnerableUntil = -1f;
        /// <summary>Bu kadar saniye hiçbir hasar işlemez (Kül Öfkesi).</summary>
        public void GrantInvulnerability(float seconds) => invulnerableUntil = Mathf.Max(invulnerableUntil, Elapsed + seconds);

        float speedBoostUntil;
        /// <summary>Geçici hız artışı (Kayıp Ruh'un Ruh Adımı).</summary>
        public void GrantSpeedBoost(float seconds) => speedBoostUntil = Mathf.Max(speedBoostUntil, Elapsed + seconds);
        public float SpeedBoostLeft => Mathf.Max(0f, speedBoostUntil - Elapsed);
        float slowUntil;
        /// <summary>Oyuncuyu kısa süre yavaşlatır (Ayaz Avcısı inişi, Kefen Hayaleti dokunuşu).</summary>
        public void SlowPlayer(float seconds) => slowUntil = Mathf.Max(slowUntil, Elapsed + seconds);
        public float MoveSpeedNow => Stats.MoveSpeed * (Elapsed < speedBoostUntil ? KayipRuhRules.SpeedBoost : 1f) * (OrumcekAglari.PlayerSlowed ? WebRules.SlowMul : 1f) * (Elapsed < slowUntil ? EnemyRules.StalkerLeap.SlowMul : 1f);

        /// <summary>Oyuncuya hasar; vuruş işlendiyse (ya da kalkan yuttuysa) true.</summary>
        public bool DamagePlayer(float amount)
        {
            if (!Started || IsOver || IntroActive || player.IsDashing || levelUpBusy || Elapsed < invulnerableUntil) return false;
            if (RegionDirector.Instance != null && RegionDirector.Instance.Transitioning) return false;
            if (ShieldReady)
            {
                lastShield = Elapsed;
                ShieldBlocked?.Invoke();
                return true;
            }
            float dealt = amount * (1f - Stats.Armor) * Stats.IncomingMul(player.Moving);
            if (VampirKalkani > 0f)
            {
                float soak = Mathf.Min(VampirKalkani, dealt);
                VampirKalkani -= soak;
                dealt -= soak;
                if (dealt <= 0f) { ShieldBlocked?.Invoke(); return true; }
            }
            // Dev Yürek: bölge başına bir kez ölümcül darbede %30 canla kalır
            int bolge = RegionDirector.Instance != null ? RegionDirector.Instance.PortalsTaken : 0;
            if (dealt >= PlayerHealth.Current && Stats.IsEvolved(PassiveId.Dayaniklilik) && devYurekBolge != bolge && PlayerHealth.Current > 0f)
            {
                devYurekBolge = bolge;
                PlayerHealth.Revive(PasifEvrimInfo.DevYurekKalan, Elapsed + ReviveInvulnerable - PlayerInvulnerability);
                LastDealt = dealt;
                var fx = Effects.Instance;
                var p = player.transform.position;
                if (fx) { fx.Ring(p + Vector3.up * 0.15f, 5f, new Color(1f, 0.35f, 0.35f), 0.6f, 0.7f); fx.LightFlash(p + Vector3.up * 2f, new Color(1f, 0.4f, 0.4f), 6f, 10f, 0.6f); }
                FollowCamera.Shake(0.4f);
                PlayerHit?.Invoke();
                return true;
            }
            if (!PlayerHealth.TakeDamage(dealt, Elapsed)) return false;
            LastDealt = dealt;
            PlayerHit?.Invoke();
            if (EnemyRules.IsHeavyHit(dealt, PlayerHealth.Max)) HeavyHit?.Invoke(dealt);
            FrostHeart();
            return true;
        }

        float nextFrostHeart;
        readonly List<Enemy> frostBuffer = new List<Enemy>(64);

        /// <summary>Buz Kalbi: hasar alınca yakındaki düşmanları yavaşlatır.</summary>
        void FrostHeart()
        {
            if (Stats.FrostHeartSlow <= 0f || Elapsed < nextFrostHeart || EnemyManager.Instance == null) return;
            nextFrostHeart = Elapsed + PlayerStats.FrostHeartCooldown;
            var c = player.transform.position;
            float slow = Stats.FrostHeartSlow * Stats.DurationMul;
            EnemyManager.Instance.Within(c, PlayerStats.FrostHeartRadius, frostBuffer);
            foreach (var e in frostBuffer) if (e.index >= 0) e.slow = Mathf.Max(e.slow, slow);
            var fx = Effects.Instance;
            var ice = new Color(0.55f, 0.85f, 1f);
            if (fx)
            {
                fx.Ring(c + Vector3.up * 0.12f, PlayerStats.FrostHeartRadius, ice, 0.5f, 0.5f);
                fx.SparkCircle(c + Vector3.up * 0.4f, PlayerStats.FrostHeartRadius * 0.7f, ice, 30);
            }
            GameAudio.Play("shield", 0.5f, 0.05f, 0.1f, 1.5f);
        }

        IEnumerator ChoiceRoutine(ChoiceSource source, List<UpgradeOption> options)
        {
            levelUpBusy = true;
            CurrentSource = source;
            ChoiceStarting?.Invoke(source);
            for (float t = 0f; t < SlowMoDuration; t += Time.unscaledDeltaTime)
            {
                Time.timeScale = Mathf.Lerp(1f, 0.1f, t / SlowMoDuration);
                yield return null;
            }
            Time.timeScale = 0f;
            freeReroll = source == ChoiceSource.LevelUp && Stats.IsEvolved(PassiveId.Talih);
            currentChoices = options ?? UpgradePicker.Pick(skills, Stats, rng, luck: Stats.Luck, banned: banned);

            ChoiceOpened?.Invoke(currentChoices);
        }

        public void Choose(int index)
        {
            if (currentChoices == null || index < 0 || index >= currentChoices.Count) return;
            var c = currentChoices[index];
            currentChoices = null;
            switch (c.Kind)
            {
                case UpgradeKind.Skill:
                    skills[c.Skill] = c.TargetLevel;
                    kayit.Aldi(c.Skill, Elapsed);
                    Stats.AddSkillDamage(c.Skill, RarityInfo.SkillDamageBonus(c.Rarity));
                    SkillLeveled?.Invoke(c.Skill, skills[c.Skill]);
                    break;
                case UpgradeKind.Evolution:
                    Stats.Evolve(c.Skill);
                    SkillEvolved?.Invoke(c.Skill);
                    break;
                case UpgradeKind.Passive:
                    Stats.Apply(c.Passive, c.Multiplier);
                    kayit.Aldi(c.Passive, Elapsed);
                    if (c.Passive == PassiveId.Dayaniklilik) PlayerHealth.SetMax(Stats.MaxHealth, fill: true);
                    break;
                case UpgradeKind.Heal:
                    PlayerHealth.Heal(40f);
                    break;
                case UpgradeKind.Item:
                    Items.Add(c.Item);
                    kayit.Aldi(c.Item, Elapsed);
                    Stats.ApplyItem(c.Item);
                    if (c.Item == ItemId.KanTasi) KanAyi.Hasten(Elapsed, 30f);
                    if (c.Item == ItemId.KristalKalp) { PlayerHealth.SetMax(Stats.MaxHealth, fill: false); PlayerHealth.Heal(25f); }
                    ItemGained?.Invoke(c.Item);
                    break;
                case UpgradeKind.Boon:
                    float a = Stats.ApplyBoon(c.Boon, c.Multiplier);
                    if (c.Boon == BoonId.Atilma) Atilma.HakEkle();
                    if (c.Boon == BoonId.Can) { PlayerHealth.SetMax(Stats.MaxHealth, fill: false); PlayerHealth.Heal(a); }
                    break;
            }
            ChoiceClosed?.Invoke(index);
            StartCoroutine(ResumeRoutine());
        }

        IEnumerator ResumeRoutine()
        {
            for (float t = 0f; t < CloseDuration; t += Time.unscaledDeltaTime) yield return null;
            for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
            {
                if (!IsPaused && !IsOver) Time.timeScale = Mathf.Lerp(0.2f, 1f, t / 0.25f);
                yield return null;
            }
            if (!IsPaused && !IsOver) Time.timeScale = 1f;
            levelUpBusy = false;
        }

        /// <summary>Boss düştü: kalan düşmanlar dağılır, kısa süre sonra zafer ekranı.</summary>
        IEnumerator VictoryRoutine()
        {
            victoryPending = true;
            while (levelUpBusy) yield return null;
            if (EnemyManager.Instance) EnemyManager.Instance.KillAll();
            for (float t = 0f; t < VictoryDelay; t += Time.deltaTime) yield return null;
            if (!IsOver) End(true);
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            PauseChanged?.Invoke(paused);
        }

        void End(bool won)
        {
            StopAllCoroutines();
            currentChoices = null;
            levelUpBusy = false;
            IsOver = true;
            Won = won;
            int bosses = BossDirector.Instance != null ? BossDirector.Instance.Defeated : 0;
            KulEarned = ZorlukKurallari.Kul(KulInfo.Earn(Kills, Elapsed, MiniBossKills, bosses, won), Difficulty);

            var summary = new RunSummary
            {
                mode = Mode, difficulty = Difficulty, character = Character, won = won, seconds = Elapsed, kills = Kills,
                miniBosses = MiniBossKills, bosses = bosses, evolutions = Stats.EvolvedCount,
                portals = RegionDirector.Instance != null ? RegionDirector.Instance.PortalsTaken : 0,
                weapons = skills.Count, maxedWeapons = skills.Values.Count(l => l >= SkillInfo.MaxLevel),
                trialsWon = TrialsWon, spiritsCaught = SpiritsCaught, bloodMoons = KanAyi.Completed,
            };
            var fresh = AchievementBook.Shared.Evaluate(summary);
            NewAchievements = fresh;
            AchievementKul = AchievementBook.TotalReward(fresh);
            KulBank.Shared.Add(KulEarned + AchievementKul);
            if (Mode == RunMode.Sonsuz && Elapsed > EndlessRecord) { NewRecord = EndlessRecord > 0f || Elapsed > 60f; EndlessRecord = Elapsed; }
            SonKayit = new GecmisKaydi
            {
                zaman = DateTime.Now.Ticks, kahraman = Character, mod = Mode, zorluk = Difficulty, kazandi = won,
                sure = Elapsed, seviye = Xp.Level, oldurme = Kills, kul = KulEarned + AchievementKul,
            };
            if (OtoOyuncu.Instance == null) KosuGecmisi.Kaydet(SonKayit);
            Time.timeScale = 0f;
            RunEnded?.Invoke(won);
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            CharacterSelectUI.SkipMainMenu = true; // yeniden denerken ana menü atlanır
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>Ana menüye döner: sahne yeniden yüklenir, menü atlanmaz.</summary>
        public void MainMenu()
        {
            Time.timeScale = 1f;
            CharacterSelectUI.SkipMainMenu = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
