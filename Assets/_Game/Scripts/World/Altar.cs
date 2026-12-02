using System;
using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Meydan Okuma Sunağı kuralları: dolunca elitler çağırır; süre bitmeden hepsi ölürse çifte ödül.</summary>
    public static class TrialRules
    {
        public const float TimeLimit = 40f;
        public const float SpawnDistance = 9f;
        /// <summary>Çağrılan elitler normalden zayıf: ilk meydan okuma ~1. dakikada, silahlar henüz zayıfken gelir.</summary>
        public const float HealthMul = 0.55f;

        /// <summary>Çağrılan elit sayısı: başta 2, her 2,5 dakikada bir fazla, en çok 7.</summary>
        public static int Count(float t) => Mathf.Clamp(2 + (int)(t / 150f), 2, 7);
        public static bool Won(int remaining, float timeLeft) => remaining <= 0 && timeLeft >= 0f;
        public static bool Lost(int remaining, float timeLeft) => remaining > 0 && timeLeft < 0f;
    }

    /// <summary>
    /// Haritadaki sunak: oyuncu halkanın içinde durdukça dolar, dolunca ödül verir ve söner.
    /// Güç sunağı üç kutsama arasından seçtirir; hazine sunağı bir eşya, silah sunağı üç silah kartı verir.
    /// Türler haritada sabittir (meydan okuma sunağı artık güç sunağından dönüşmez).
    /// </summary>
    public sealed class Altar : MonoBehaviour
    {
        public enum AltarType { Guc, Hazine, Sinav, Miknatis, Silah }

        /// <summary>Uyanma sırasına (ve meydan okuma yuvasına) giren sunak mı. Mıknatıs sunakları bölge başında birlikte uyanır.</summary>
        public static bool SirayaGirer(AltarType t) => t != AltarType.Miknatis;

        /// <summary>Meydan okuma başladı (elit sayısı), bitti (kazandı mı).</summary>
        public static event Action<int> TrialStarted;
        public static event Action<bool> TrialEnded;
        /// <summary>Süren meydan okuma (yoksa null).</summary>
        public static Altar ActiveTrial { get; private set; }
        static int trialCounter;

        public const float Radius = 3.4f;
        public const float ChargeTime = 3f;
        /// <summary>Bölge başladıktan bu kadar sonra ilk sunak uyanır; sonrakiler bu aralıkla.
        /// (Bot testi: 8 sunağın hepsi ilk dakikada toplanıyordu; 30 sn aralıkla da kalabalıkta uyanıp çoğu alınamıyordu.)</summary>
        public const float FirstWake = 8f, WakeInterval = 18f;
        /// <summary>slot'uncu (0'dan) sunağın bölge başından kaç sn sonra uyandığı.</summary>
        public static float WakeDelay(int slot) => FirstWake + Mathf.Max(0, slot) * WakeInterval;
        /// <summary>Haritadaki sırayı karıştırır: art arda uyananlar komşu açılarda olmasın.</summary>
        public static int SlotOf(int index, int count)
        {
            if (count <= 1) return 0;
            int k = 3;
            while (Ebob(k, count) != 1) k++;
            return (index * k) % count;
        }
        static int Ebob(int a, int b) { while (b != 0) (a, b) = (b, a % b); return a; }
        const int RingPoints = 72;

        public static readonly List<Altar> All = new List<Altar>();

        public AltarType type;
        public Transform crystal;
        public Light glow;

        float charge, pulse, crystalBaseY, fade = 1f;
        bool used, awake;
        AltarType baseType;
        bool baseSet;
        int trialId, trialLeftCount;
        float trialEnd;
        float wakeAt;
        LineRenderer ringBase, ringFill;
        Renderer[] crystalRenderers;
        MaterialPropertyBlock block;

        public bool Used => used;
        public bool IsAwake => awake;
        /// <summary>Uyanmasına kalan oyun süresi (sn).</summary>
        public float WakeIn => RunManager.Instance != null ? Mathf.Max(0f, wakeAt - RunManager.Instance.Elapsed) : 0f;
        public float Charge => charge;
        public Color Tint => type switch
        {
            AltarType.Hazine => new Color(1f, 0.75f, 0.3f),
            AltarType.Sinav => new Color(1f, 0.3f, 0.25f),
            AltarType.Miknatis => new Color(0.35f, 1f, 0.55f),
            AltarType.Silah => new Color(1f, 0.55f, 0.18f),
            _ => new Color(0.75f, 0.4f, 1f),
        };
        public string Title => type switch
        {
            AltarType.Hazine => "Hazine Sunağı",
            AltarType.Sinav => "Meydan Okuma Sunağı",
            AltarType.Miknatis => "Mıknatıs Sunağı",
            AltarType.Silah => "Silah Sunağı",
            _ => "Güç Sunağı",
        };
        public int TrialRemaining => trialLeftCount;
        public float TrialTimeLeft => RunManager.Instance != null ? Mathf.Max(0f, trialEnd - RunManager.Instance.Elapsed) : 0f;

        void OnEnable() => All.Add(this);
        void OnDisable()
        {
            All.Remove(this);
            if (ActiveTrial == this) ActiveTrial = null;
        }

        void Start()
        {
            var run = RunManager.Instance;
            var mat = run != null ? run.Config.trailMaterial : null;
            ringBase = Ring("HalkaZemin", mat, 0.09f);
            ringFill = Ring("HalkaDolum", mat, 0.22f);
            ringBase.positionCount = RingPoints + 1;
            for (int i = 0; i <= RingPoints; i++) ringBase.SetPosition(i, RingPos(i / (float)RingPoints));
            if (crystal) crystalBaseY = crystal.localPosition.y;
            crystalRenderers = crystal ? crystal.GetComponentsInChildren<Renderer>() : new Renderer[0];
            block = new MaterialPropertyBlock();
            ScheduleWake(0f);
        }

        void ScheduleWake(float regionStart)
        {
            awake = false;
            if (!baseSet) { baseType = type; baseSet = true; }
            // Sıra yalnız ödül sunakları arasında: mıknatıs sunakları meydan okuma yuvasını kaydırmasın
            int index = 0, count = 0;
            foreach (var a in All)
            {
                if (!SirayaGirer(a.baseSet ? a.baseType : a.type)) continue;
                if (a == this) index = count;
                count++;
            }
            int slot = SirayaGirer(baseType) ? SlotOf(index, count) : 0;
            type = baseType;
            wakeAt = regionStart + WakeDelay(slot);
            if (block != null) ApplyTint(0.18f);
        }

        /// <summary>Yeni bölgeye geçince sunak yeniden kullanılabilir olur.</summary>
        public void ResetForRegion()
        {
            if (ActiveTrial == this) EndTrial(false, silent: true);
            used = false;
            charge = 0f;
            fade = 1f;
            if (crystal) crystal.localPosition = new Vector3(0f, crystalBaseY, 0f);
            ScheduleWake(RunManager.Instance != null ? RunManager.Instance.Elapsed : 0f);
        }

        LineRenderer Ring(string name, Material mat, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.useWorldSpace = true;
            lr.widthMultiplier = width;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        Vector3 RingPos(float t)
        {
            float a = t * Mathf.PI * 2f + Mathf.PI / 2f;
            // Her nokta arazinin kendi yüksekliğine oturur (eğimde çemberin bir yanı toprağa gömülmesin)
            float x = transform.position.x + Mathf.Cos(a) * Radius, z = transform.position.z + Mathf.Sin(a) * Radius;
            return new Vector3(x, Zemin.Yukseklik(x, z) + 0.12f, z);
        }

        void ApplyTint(float strength)
        {
            var c = Tint;
            foreach (var r in crystalRenderers)
            {
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", Color.Lerp(new Color(0.25f, 0.25f, 0.28f), c, strength));
                block.SetColor("_EmissionColor", c * (2.4f * strength));
                r.SetPropertyBlock(block);
            }
            if (glow) { glow.color = c; glow.intensity = 3.5f * strength; }
            var rc = c; rc.a = 0.35f * strength;
            ringBase.startColor = ringBase.endColor = rc;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            if (dt <= 0f || run == null || !run.Started) return;
            float time = Time.time;

            if (ActiveTrial == this) UpdateTrial(run);
            if (used)
            {
                // Sönmüş sunak: kristal yavaşça kararır ve yere iner
                fade = Mathf.MoveTowards(fade, 0f, dt * 0.8f);
                ApplyTint(fade * 0.25f);
                if (crystal) crystal.localPosition = new Vector3(0f, Mathf.Lerp(crystalBaseY - 0.6f, crystalBaseY, fade), 0f);
                ringFill.positionCount = 0;
                return;
            }

            if (!awake)
            {
                // Uyuyan sunak: sönük kristal yerde, halka dolmaz
                if (crystal) crystal.localPosition = new Vector3(0f, crystalBaseY - 0.5f, 0f);
                ringFill.positionCount = 0;
                if (glow) glow.intensity = 0.6f;
                if (run.Elapsed < wakeAt) return;
                Wake();
            }

            var p = run.Player.transform.position;
            float dx = p.x - transform.position.x, dz = p.z - transform.position.z;
            bool inside = dx * dx + dz * dz < Radius * Radius && !run.IsChoosing && !run.IsOver;
            charge = inside ? Mathf.Min(1f, charge + dt / ChargeTime) : Mathf.Max(0f, charge - dt / ChargeTime * 0.6f);

            if (crystal)
            {
                crystal.localPosition = new Vector3(0f, crystalBaseY + Mathf.Sin(time * 1.6f) * 0.15f + charge * 0.4f, 0f);
                crystal.localRotation = Quaternion.Euler(0f, time * (30f + 300f * charge), 0f);
            }
            if (glow) glow.intensity = 3.5f + charge * 6f + Mathf.Sin(time * 3f) * 0.4f;

            // Dolum yayı: halkanın üstünde ilerleyen parlak çizgi
            int n = Mathf.CeilToInt(charge * RingPoints);
            ringFill.positionCount = n > 0 ? n + 1 : 0;
            for (int i = 0; i <= n && n > 0; i++) ringFill.SetPosition(i, RingPos(i / (float)RingPoints) + Vector3.up * 0.02f);
            var fc = Color.Lerp(Tint, Color.white, charge * 0.4f);
            ringFill.startColor = ringFill.endColor = fc;

            pulse -= dt;
            var fx = Effects.Instance;
            if (inside && pulse <= 0f && fx)
            {
                pulse = 0.3f;
                fx.Sparks(transform.position + Vector3.up * (2.6f + charge * 0.4f), Tint, 3);
            }
            if (charge >= 1f) Activate(run);
        }

        void Wake()
        {
            awake = true;
            ApplyTint(1f);
            var fx = Effects.Instance;
            if (fx)
            {
                fx.Ring(transform.position + Vector3.up * 0.12f, Radius * 1.6f, Tint, 0.6f, Radius);
                fx.LightFlash(transform.position + Vector3.up * 2.6f, Tint, 6f, 10f, 0.4f);
            }
            GameAudio.Play("sparkle", 0.35f, 0.03f);
        }

        void Activate(RunManager run)
        {
            used = true;
            var fx = Effects.Instance;
            var top = crystal ? crystal.position : transform.position + Vector3.up * 2.6f;
            if (fx)
            {
                fx.Ring(transform.position + Vector3.up * 0.12f, Radius * 2.2f, Tint, 0.7f, Radius);
                fx.SparkCircle(top, 1.2f, Tint, 40);
                fx.LightFlash(top, Tint, 10f, 14f, 0.6f);
                fx.Burst(top, Tint, 24);
            }
            FollowCamera.Shake(0.3f);
            GameAudio.Play("altar", 0.9f, 0.02f, 0.1f, 0.8f);
            GameAudio.Play("sparkle", 0.6f, 0.03f);
            if (type == AltarType.Sinav) StartTrial(run);
            else if (type == AltarType.Hazine) run.QueueReward(ChoiceSource.Treasure, run.RollItem());
            else if (type == AltarType.Miknatis) { if (GemManager.Instance) GemManager.Instance.AttractAll(); }
            else if (type == AltarType.Silah) run.QueueReward(ChoiceSource.Silah, run.RollWeapons());
            else run.QueueReward(ChoiceSource.Altar, run.RollBoons());
        }

        void StartTrial(RunManager run)
        {
            var enemies = EnemyManager.Instance;
            if (enemies == null) { run.QueueReward(ChoiceSource.Altar, run.RollBoons()); return; }
            if (ActiveTrial != null && ActiveTrial != this) ActiveTrial.EndTrial(false, silent: true);
            ActiveTrial = this;
            trialId = ++trialCounter;
            trialEnd = run.Elapsed + TrialRules.TimeLimit;
            int n = TrialRules.Count(run.Elapsed);
            float a0 = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            var fx = Effects.Instance;
            for (int i = 0; i < n; i++)
            {
                float a = a0 + i / (float)n * Mathf.PI * 2f;
                var pos = RunConfig.ClampToArena(transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * TrialRules.SpawnDistance, 1f);
                var e = enemies.Spawn(EnemyRules.PickElite(RegionDirector.Instance != null ? RegionDirector.Instance.Current : RegionId.KulluOrman, UnityEngine.Random.value), pos);

                e.hp = e.maxHp *= TrialRules.HealthMul;
                e.trialId = trialId;
                enemies.ApplyAffix(e, EliteAffixRules.Pick(run.Elapsed, 0f, UnityEngine.Random.value));
                if (fx) { fx.Ring(pos + Vector3.up * 0.1f, 2.4f, Tint, 0.5f, 1f); fx.Burst(pos + Vector3.up, Tint, 10); }
            }
            trialLeftCount = n;
            TrialStarted?.Invoke(n);
            GameAudio.Play("shield", 0.8f, 0.05f, 0.1f, 0.6f);
        }

        int CountTrialAlive()
        {
            int n = 0;
            var enemies = EnemyManager.Instance;
            if (enemies == null) return 0;
            foreach (var e in enemies.Active) if (e.trialId == trialId) n++;
            return n;
        }

        void UpdateTrial(RunManager run)
        {
            trialLeftCount = CountTrialAlive();
            float left = trialEnd - run.Elapsed;
            if (TrialRules.Won(trialLeftCount, left)) EndTrial(true);
            else if (TrialRules.Lost(trialLeftCount, left)) EndTrial(false);
        }

        void EndTrial(bool won, bool silent = false)
        {
            if (ActiveTrial == this) ActiveTrial = null;
            // Kalan elitler sıradan elit olarak devam eder
            var enemies = EnemyManager.Instance;
            if (enemies != null) foreach (var e in enemies.Active) if (e.trialId == trialId) e.trialId = 0;
            trialLeftCount = 0;
            if (silent) return;
            var run = RunManager.Instance;
            var fx = Effects.Instance;
            var top = crystal ? crystal.position : transform.position + Vector3.up * 2.6f;
            if (won && run != null)
            {
                if (fx) { fx.SparkCircle(top, 1.6f, new Color(1f, 0.85f, 0.4f), 50); fx.LightFlash(top, new Color(1f, 0.85f, 0.4f), 12f, 16f, 0.7f); }
                GameAudio.Play("altar", 1f, 0.02f, 0.1f, 1f);
                run.QueueReward(ChoiceSource.Treasure, run.RollItem());
                run.QueueReward(ChoiceSource.Altar, run.RollBoons());
            }
            else GameAudio.Play("dash", 0.5f, 0.05f, 0.3f, 0.4f);
            TrialEnded?.Invoke(won);
        }

        /// <summary>Teşhis: bu sunağı meydan okumaya çevirip hemen başlatır.</summary>
        public void DebugStartTrial()
        {
            type = AltarType.Sinav;
            used = true;
            awake = true;
            StartTrial(RunManager.Instance);
        }
    }
}
