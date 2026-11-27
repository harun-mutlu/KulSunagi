using UnityEngine;

namespace KulSunagi
{
    public enum EnemyKind { Minion, Elite, Boss, Rogue, Mage, Spider, SpiderSmall, Bug, Scorpion, Exploder, ShieldBearer, Archer, Dragon, Knight, Hound }

    /// <summary>Tek bir düşman: istatistikleri, vuruş parlaması ve animasyon tetikleri. Hareketi EnemyManager yönetir.</summary>
    public sealed class Enemy : MonoBehaviour
    {
        static readonly int RunState = Animator.StringToHash("Kos");
        static readonly int DieHash = Animator.StringToHash("Die");
        static readonly int AttackHash = Animator.StringToHash("Attack");
        static readonly int SpawnHash = Animator.StringToHash("Spawn");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public EnemyKind kind;
        /// <summary>Modelin kendi ölüm animasyonu var mı; yoksa EnemyManager yana devirir.</summary>
        public bool hasDeathAnim = true;
        [HideInInspector] public Quaternion deathStartRotation;

        [HideInInspector] public float hp, maxHp, speed, damage, radius;
        [HideInInspector] public int xp;
        [HideInInspector] public float hitTimer, stun, deathTimer, attackTimer, phase;
        [HideInInspector] public Vector3 knockback;
        [HideInInspector] public int index = -1;
        [HideInInspector] public bool external;
        /// <summary>Ara boss (dev elit): büyük, çok canlı, ölünce fazladan sandık.</summary>
        [HideInInspector] public bool champion;
        /// <summary>Elit özelliği ve onun sayacı (çağırma, nabız).</summary>
        [HideInInspector] public EliteAffix affix;
        /// <summary>Meydan Okuma Sunağı'nın çağırdığı elit ise o denemenin numarası (0: değil).</summary>
        [HideInInspector] public int trialId;
        [HideInInspector] public float affixTimer, affixPulse;
        bool tinted;
        /// <summary>Bir sonraki temas vuruşunun en erken zamanı (koşu süresi).</summary>
        [HideInInspector] public float nextContact;
        /// <summary>Kor Hortlağı fitili (0: yanmıyor, pozitif: kalan süre, negatif: patladı).</summary>
        [HideInInspector] public float fuse;
        [HideInInspector] public Vector3 baseScale;
        /// <summary>Ara boss büyütmesi; vuruş esnemesi ve ölüm bu boyuta döner.</summary>
        [HideInInspector] public float sizeMul = 1f;
        /// <summary>Buz yavaşlatmasının kalan süresi.</summary>
        [HideInInspector] public float slow;
        /// <summary>Kurt Şövalye hücumu: eksi = gerilme (kalan süre), artı = atılma (kalan süre), 0 = yürüyor.</summary>
        [HideInInspector] public float charge;
        [HideInInspector] public Vector3 chargeDir;
        /// <summary>Kül Tazısı sıçrayışının kalkış noktası (iniş noktası <see cref="chargeDir"/>'de tutulur).</summary>
        [HideInInspector] public Vector3 leapFrom;

        Vector3 Size => baseScale * sizeMul;

        Animator anim;
        Renderer[] renderers;
        MaterialPropertyBlock mpb;
        Color baseEmission;
        float flash;

        void Awake()
        {
            baseScale = transform.localScale;
            anim = GetComponentInChildren<Animator>();
            renderers = GetComponentsInChildren<Renderer>(true);
            mpb = new MaterialPropertyBlock();
            var mat = renderers.Length > 0 ? renderers[0].sharedMaterial : null;
            baseEmission = mat != null && mat.HasProperty(EmissionId) ? mat.GetColor(EmissionId) : Color.black;
        }

        void OnEnable()
        {
            flash = 0f;
            hitTimer = 0f;
            stun = 0f;
            deathTimer = 0f;
            attackTimer = Random.Range(1.5f, 3f);
            phase = Random.value * 10f;
            external = false;
            mpb?.Clear();
            SetEmission(baseEmission);
            if (anim != null && anim.runtimeAnimatorController != null)
            {
                // Havuzdan dönen nesnede Animator'ı yeniden bağla ve hemen bir kare işlet;
                // aksi halde Play() boşa düşüp karakter T-pozunda kalabiliyor.
                anim.enabled = true;
                anim.Rebind();
                anim.speed = kind == EnemyKind.Boss ? 0.8f : 1f;
                anim.Play(RunState, 0, Random.value);
                anim.Update(0f);
            }
        }

        public void Flash()
        {
            flash = 0.08f;
            hitTimer = 0.1f;
            SetEmission(new Color(1.6f, 1.6f, 1.6f));
        }

        public void Tick(float dt)
        {
            if (flash > 0f)
            {
                flash -= dt;
                if (flash <= 0f) SetEmission(baseEmission);
            }
            if (hitTimer > 0f)
            {
                hitTimer -= dt;
                float k = EnemyRules.IsBoss(kind) ? 0.05f : 0.18f;
                var size = Size;
                transform.localScale = hitTimer > 0f ? new Vector3(size.x * (1f + k), size.y * (1f - k * 0.8f), size.z * (1f + k)) : size;
            }
        }

        public void PlayDeath()
        {
            SetEmission(baseEmission);
            transform.localScale = Size;
            // Ekran dışında doğup hiç çizilmemiş iskeletin Animator'ı henüz başlamamış olabilir.
            if (anim && anim.isInitialized) anim.SetTrigger(DieHash);
        }

        public void PlayAttack() { if (anim && anim.isInitialized) anim.SetTrigger(AttackHash); }
        public void PlaySpawn() { if (anim && anim.isInitialized) anim.SetTrigger(SpawnHash); }

        /// <summary>Modelin rengini değiştirir (bölge ara bossları); havuza dönünce sıfırlanır.</summary>
        public void SetTint(Color c)
        {
            if (renderers == null) return;
            tinted = c != Color.white;
            mpb.SetColor(BaseColorId, c);
            foreach (var r in renderers) r.SetPropertyBlock(mpb);
        }

        /// <summary>Havuzdan yeniden çıkınca önceki rengi (ara boss / elit özelliği) temizler.</summary>
        public void ClearTint() { if (tinted) SetTint(Color.white); }

        void SetEmission(Color c)
        {
            if (renderers == null) return;
            mpb.SetColor(EmissionId, c);
            foreach (var r in renderers) r.SetPropertyBlock(mpb);
        }
    }
}
