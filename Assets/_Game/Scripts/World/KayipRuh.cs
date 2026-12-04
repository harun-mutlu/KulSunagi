using System;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Kayıp Ruh'un verdiği lütuf.</summary>
    public enum RuhLutfu { Miknatis, Hiz, Sifa }

    /// <summary>Kayıp Ruh kuralları (her bölge): arada beliren, oyuncudan kaçan ruh; yakalanınca lütuf verir.</summary>
    public static class KayipRuhRules
    {
        public const float FirstDelay = 25f, IntervalMin = 40f, IntervalMax = 55f;
        public const float Lifetime = 15f;
        public const float SpawnDistance = 7f;
        /// <summary>Kaçış hızı: oyuncunun temel hızından (~7) yavaş, yakalanabilir.</summary>
        public const float FleeSpeed = 3.6f, WanderSpeed = 1.6f, FleeRange = 7.5f;
        public const float CatchRadius = 1.5f;
        public const float SpeedBoost = 1.3f, SpeedBoostTime = 10f, HealFraction = 0.3f;

        /// <summary>Ruh her bölgede belirir (eskiden yalnız Küllü Orman).</summary>
        public static bool Bolgede(RegionId r) => true;

        public static RuhLutfu Pick(float roll) => (RuhLutfu)Mathf.Clamp((int)(roll * 3f), 0, 2);

        /// <summary>Ruhun hızı (+ uzaklaşır, - yaklaşır): oyuncu yakınsa kaçar, uzaksa merakla ona doğru süzülür.</summary>
        public static float Speed(float distance) => distance < FleeRange ? FleeSpeed : -WanderSpeed;

        public static string Name(RuhLutfu l) => l switch
        {
            RuhLutfu.Miknatis => "Kristal Çekimi",
            RuhLutfu.Hiz => "Ruh Adımı",
            _ => "Ruh Şifası",
        };

        public static string Description(RuhLutfu l) => l switch
        {
            RuhLutfu.Miknatis => "haritadaki bütün kristaller sana uçuyor",
            RuhLutfu.Hiz => $"{SpeedBoostTime:0} sn +%{(SpeedBoost - 1f) * 100f:0} hız",
            _ => $"canının %{HealFraction * 100f:0}'ı yenilendi",
        };
    }

    /// <summary>Kayıp Ruh. RegionDirector her bölgede her kare çağırır.</summary>
    public sealed class KayipRuh
    {
        public static event Action Appeared;
        public static event Action<RuhLutfu> Caught;
        public static event Action Escaped;

        /// <summary>Eflatun: oyunda başka hiçbir şey bu renkte değil (kristaller turkuaz ve yeşil, efektler beyaz/turuncu).</summary>
        public static readonly Color Glow = new Color(1f, 0.35f, 0.9f);

        float timer = KayipRuhRules.FirstDelay;
        float age = -1f, sparkTimer, wobble;
        Vector3 pos;
        Transform body;
        Light light;
        Material mat;
        static readonly int FadeId = Shader.PropertyToID("_Fade");
        TrailRenderer trail;
        /// <summary>Canavarların (2,6–3,2 m) başının üstünde süzülür ki kalabalıkta görünsün.</summary>
        const float Height = 3.6f, Size = 1.6f;

        public bool Active => age >= 0f;
        public Vector3 Position => pos;
        public void ForceSoon() => timer = 0f;
        public string Debug => Active ? $"ruh {age:0.0} sn, uzaklık {Vector3.Distance(pos, RunManager.Instance.Player.transform.position):0.0}" : $"ruh yok, bekleme {timer:0.0}";

        public void Reset()
        {
            timer = KayipRuhRules.FirstDelay;
            Hide();
        }

        void Hide()
        {
            age = -1f;
            if (body) body.gameObject.SetActive(false);
        }

        public void Tick(RunManager run, float dt)
        {
            var player = run.Player.transform.position;
            if (!Active)
            {
                timer -= dt;
                if (timer > 0f || run.IsChoosing) return;
                Spawn(player);
                return;
            }
            age += dt;
            var flat = new Vector3(pos.x - player.x, 0f, pos.z - player.z);
            float d = flat.magnitude;
            if (d < KayipRuhRules.CatchRadius) { Catch(run); return; }
            if (age > KayipRuhRules.Lifetime) { Escape(); return; }

            // Oyuncudan uzaklaşır, yana kıvrılarak (düz çizgide kolay yakalanmasın)
            wobble += dt;
            var away = d > 0.001f ? flat / d : Vector3.forward;
            var side = new Vector3(-away.z, 0f, away.x) * Mathf.Sin(wobble * 1.7f) * 0.8f;
            float sp = KayipRuhRules.Speed(d);
            var move = (away * Mathf.Sign(sp) + side).normalized * Mathf.Abs(sp) * dt;
            var next = RunConfig.ClampToArena(pos + move, 3f);
            // Kenara sıkışınca kenar boyunca kayar
            if ((next - pos).sqrMagnitude < move.sqrMagnitude * 0.25f) next = RunConfig.ClampToArena(pos + side.normalized * KayipRuhRules.FleeSpeed * dt, 3f);
            pos = Zemin.Yere(next);

            float bob = Height + Mathf.Sin(Time.time * 3f) * 0.3f;
            body.position = pos + Vector3.up * bob;
            float fade = Mathf.Clamp01((KayipRuhRules.Lifetime - age) / 3f);
            body.localScale = Vector3.one * (Size + Mathf.Sin(Time.time * 7f) * 0.1f) * (0.4f + 0.6f * fade);
            light.intensity = (6f + 2f * Mathf.Sin(Time.time * 5f)) * fade;
            mat.SetFloat(FadeId, fade);
            trail.widthMultiplier = Size * 0.55f * fade;

            sparkTimer -= dt;
            if (sparkTimer <= 0f && Effects.Instance)
            {
                sparkTimer = 0.12f;
                Effects.Instance.Sparks(body.position, new Color(1f, 0.2f, 0.8f), 2);
            }
        }

        void Spawn(Vector3 player)
        {
            if (body == null) Build();
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            var p = EnemyManager.SpawnPoint(player, KayipRuhRules.SpawnDistance, a, 4f);
            pos = Zemin.Yere(p);
            age = 0f;
            wobble = UnityEngine.Random.value * 6f;
            body.gameObject.SetActive(true);
            body.position = pos + Vector3.up * Height;
            trail.Clear();
            if (Effects.Instance) Effects.Instance.Ring(pos + Vector3.up * 0.1f, 2.5f, Glow, 0.6f, 0.3f);
            GameAudio.Play("sparkle", 0.5f, 0.05f, 0.1f, 1.3f);
            Appeared?.Invoke();
        }

        void Catch(RunManager run)
        {
            var lutuf = KayipRuhRules.Pick(UnityEngine.Random.value);
            switch (lutuf)
            {
                case RuhLutfu.Miknatis: if (GemManager.Instance) GemManager.Instance.AttractAll(); break;
                case RuhLutfu.Hiz: run.GrantSpeedBoost(KayipRuhRules.SpeedBoostTime); break;
                default: run.PlayerHealth.Heal(run.PlayerHealth.Max * KayipRuhRules.HealFraction); break;
            }
            var fx = Effects.Instance;
            if (fx)
            {
                fx.SparkCircle(body.position, 1.2f, Glow, 36);
                fx.LightFlash(body.position, Glow, 8f, 10f, 0.4f);
                fx.Ring(pos + Vector3.up * 0.1f, 3.5f, Glow, 0.5f, 0.5f);
            }
            GameAudio.Play("altar", 0.6f, 0.03f, 0.1f, 1.4f);
            Hide();
            timer = UnityEngine.Random.Range(KayipRuhRules.IntervalMin, KayipRuhRules.IntervalMax);
            Caught?.Invoke(lutuf);
        }

        void Escape()
        {
            if (Effects.Instance) Effects.Instance.Burst(body.position, Glow, 12);
            Hide();
            timer = UnityEngine.Random.Range(KayipRuhRules.IntervalMin, KayipRuhRules.IntervalMax);
            Escaped?.Invoke();
        }

        void Build()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "KayipRuh";
            UnityEngine.Object.Destroy(go.GetComponent<Collider>());
            var r = go.GetComponent<MeshRenderer>();
            // İçten parlayan, kenarı titreyen eflatun ışık (eklemeli; düz beyaz küre değil)
            mat = new Material(Resources.Load<Shader>("RuhIsigi")) { name = "KayipRuh" };
            mat.SetColor("_Color", new Color(0.85f, 0.08f, 0.7f));
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Glow;
            light.range = 12f;
            light.shadows = LightShadows.None;
            // Arkasında sönerek kaybolan parıltı izi
            trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = RunManager.Instance.Config.trailMaterial;
            trail.time = 1.1f;
            trail.minVertexDistance = 0.15f;
            trail.widthCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.7f, 0.95f), 0f), new GradientColorKey(Glow, 0.4f) },
                      new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = g;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            body = go.transform;
            go.SetActive(false);
        }
    }
}
