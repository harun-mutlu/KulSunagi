using UnityEngine;

namespace KulSunagi
{
    public enum EnemyKind { Minion, Elite, Boss, Rogue, Mage, Spider, SpiderSmall, Bug, Scorpion, Exploder, ShieldBearer, Archer, Dragon, Knight, Hound,
        MagmaSlime, MagmaSlimeSmall, EmberSpirit, ObsidianGolem, KorAkrebi, BlightQueen, ForestTroll, MushroomGiant, FrostStalker, FrozenKing, ShroudWraith, MagmaGiant,
        IceElemental, FireElemental }

    /// <summary>Tek bir düşman: istatistikleri, vuruş parlaması ve animasyon tetikleri. Hareketi EnemyManager yönetir.</summary>
    public sealed class Enemy : MonoBehaviour
    {
        static readonly int RunState = Animator.StringToHash("Kos");
        static readonly int DieHash = Animator.StringToHash("Die");
        static readonly int AttackHash = Animator.StringToHash("Attack");
        static readonly int SpawnHash = Animator.StringToHash("Spawn");
        static readonly int HizHash = Animator.StringToHash("Hiz");
        static readonly int UcusHash = Animator.StringToHash("Ucus");
        int hareketParam = -1; // -1 bilinmiyor, 0 yok, 1 var (Hiz/Ucus parametreleri: yalnız ejderha)
        bool modelTabanVar;
        Vector3 modelTaban;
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
        /// <summary>Düşerken dikey hız (m/s); yerdeyken 0 (uçurumdan atlama).</summary>
        [HideInInspector] public float fallV;
        /// <summary>Konumun bu karedeki önbelleği (ızgaraya eklenirken ve hareket ederken güncellenir).</summary>
        [HideInInspector] public Vector3 pos;
        /// <summary>Takılma sayacı: son ilerleme noktası ve orada geçen süre.</summary>
        [HideInInspector] public Vector3 takilmaCapa;
        [HideInInspector] public float takilmaSure;
        [HideInInspector] public int index = -1;
        /// <summary>Ait olduğu havuz: tür × 2 + görünüş (orman modeli 1).</summary>
        [HideInInspector] public int havuz;
        [HideInInspector] public bool external;
        /// <summary>Ara boss (dev elit): büyük, çok canlı, ölünce fazladan sandık.</summary>
        [HideInInspector] public bool champion;
        /// <summary>Elit özelliği ve onun sayacı (çağırma, nabız).</summary>
        [HideInInspector] public EliteAffix affix;
        /// <summary>Meydan Okuma Sunağı'nın çağırdığı elit ise o denemenin numarası (0: değil).</summary>
        [HideInInspector] public int trialId;
        [HideInInspector] public float affixTimer, affixPulse;
        /// <summary>Kor Yağmuru zamanlayıcısı (elite özelliğinin zamanlayıcısıyla çakışmasın).</summary>
        [HideInInspector] public float rainTimer;
        /// <summary>Kefen Hayaleti soluklaşma süresi; sıfırdan büyükken hasar almaz, vurmaz.</summary>
        [HideInInspector] public float phaseTimer;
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
        /// <summary>Geç oyunda atılma: bitiş anı ve bir sonraki hazır olma anı (koşu saniyesi).</summary>
        [HideInInspector] public float atilmaBitis, atilmaHazir;
        /// <summary>Kurt Şövalye hücumu: eksi = gerilme (kalan süre), artı = atılma (kalan süre), 0 = yürüyor.</summary>
        [HideInInspector] public float charge;
        [HideInInspector] public Vector3 chargeDir;
        /// <summary>Kül Tazısı sıçrayışının kalkış noktası (iniş noktası <see cref="chargeDir"/>'de tutulur).</summary>
        [HideInInspector] public Vector3 leapFrom;

        Vector3 Size => baseScale * sizeMul;

        /// <summary>Pişirilmiş animasyon: atanmışsa Animator ve iskelet yerine SuruCizici toplu çizer.</summary>
        public VatVeri vat;
        /// <summary>Pişirici örnek alırken düşmanın kendi Animator'ını kullanması için.</summary>
        public static bool VatDevreDisi;
        bool vatAktif;
        Transform vatKok;
        int vatKlip;
        float vatBas;
        Color tint = Color.white;

        public Transform VatKok => vatKok;
        public float VatOlcek => vatKok.lossyScale.x;
        public Vector4 VatTint => tint;
        /// <summary>Vuruş parlaması: hafif ve 0,08 sn'de sönen (tam güç kalabalığı bembeyaz siluete çeviriyordu).</summary>
        public Vector4 VatFlash
        {
            get
            {
                if (flash <= 0f) return Vector4.zero;
                float k = VatKurallari.Parlama(flash / 0.08f);
                return new Vector4(k, k * 0.92f, k * 0.85f, 0f);
            }
        }

        /// <summary>
        /// Pişirilmiş mesh'in bağlı olduğu dönüşüm: uçan (kodla süzülen) düşmanlarda gövde, diğerlerinde kök.
        /// Balçık ve şövalye gibi kodla bükülen modeller pişirilemez (null).
        /// </summary>
        public static Transform VatKokuBul(GameObject go)
        {
            var pa = go.GetComponent<ProceduralAnim>();
            if (pa == null) return go.transform;
            if (pa.mode == ProceduralAnim.Mode.Bat && pa.body != null && pa.wingLeft == null && pa.wingRight == null) return pa.body;
            return null;
        }

        Animator anim;
        Renderer[] renderers;
        MaterialPropertyBlock mpb;
        bool shadowsOn = true;
        Color[][] partBase, partEmission;
        Color? emissionOverride;
        float emissionMul = 1f;
        float flash;

        void Awake()
        {
            baseScale = transform.localScale;
            anim = GetComponentInChildren<Animator>();
            renderers = GetComponentsInChildren<Renderer>(true);
            mpb = new MaterialPropertyBlock();
            // Her parçanın kendi rengi ve ışıması (çok malzemeli modellerde göz/alev gövdeyle aynı olmasın)
            partBase = new Color[renderers.Length][];
            partEmission = new Color[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                var mats = renderers[i].sharedMaterials;
                partBase[i] = new Color[mats.Length];
                partEmission[i] = new Color[mats.Length];
                for (int k = 0; k < mats.Length; k++)
                {
                    var m = mats[k];
                    partBase[i][k] = m != null && m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white;
                    partEmission[i][k] = m != null && m.HasProperty(EmissionId) ? m.GetColor(EmissionId) : Color.black;
                }
            }
            if (vat != null && vat.mesh != null && !VatDevreDisi && !EnemyRules.IsBoss(kind))
            {
                vatKok = VatKokuBul(gameObject);
                vatAktif = vatKok != null;
            }
            if (vatAktif)
            {
                if (anim != null) anim.enabled = false;
                foreach (var r in renderers)
                    if (r is SkinnedMeshRenderer || r is MeshRenderer) r.enabled = false;
            }
        }

        void OnDisable() { if (vatAktif) SuruCizici.Cikar(this); }

        /// <summary>Bu karenin animasyon kareleri; tek seferlik klip bitince koşuya döner.</summary>
        public Vector4 VatAnim(float now)
        {
            var k = vat.klipler[vatKlip];
            float t = now - vatBas;
            if (VatKurallari.Bitti(k, t))
            {
                vatKlip = VatVeri.Kos;
                vatBas = now;
                k = vat.klipler[vatKlip];
                t = 0f;
            }
            return VatKurallari.Kare(k, t);
        }

        void VatOyna(int klip)
        {
            if (vatKlip == VatVeri.Olum || !vat.klipler[klip].Var) return;
            vatKlip = klip;
            vatBas = Time.time;
        }

        /// <summary>Düşük kalitede sürü canavarlarının gölgesini kapatır; bosslar hep gölge düşürür.</summary>
        public void GolgeAyarla()
        {
            bool on = GorselAyarlar.EnemyShadows || EnemyRules.IsBoss(kind);
            if (on == shadowsOn || renderers == null) return;
            shadowsOn = on;
            var mode = on ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var r in renderers) if (!(r is ParticleSystemRenderer) && !(r is TrailRenderer)) r.shadowCastingMode = mode;
        }

        void OnEnable()
        {
            flash = 0f;
            hitTimer = 0f;
            stun = 0f;
            deathTimer = 0f;
            attackTimer = Random.Range(1.5f, 3f);
            phaseTimer = 0f;
            phase = Random.value * 10f;
            external = false;
            tinted = false;
            ResetEmission();
            if (modelTabanVar) Kaldir(0f);
            if (vatAktif)
            {
                vatKlip = VatVeri.Kos;
                vatBas = Time.time - Random.value * vat.klipler[VatVeri.Kos].sure;
                SuruCizici.Ekle(this);
            }
            else if (anim != null && anim.runtimeAnimatorController != null)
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

        /// <summary>Bosslarda parlama sönük ve seyrek: sürekli vuruş alan boss bembeyaz kalıyordu.</summary>
        public const float BossFlash = 0.35f, BossFlashGap = 0.3f;
        float flashGap;

        public void Flash()
        {
            hitTimer = 0.1f;
            bool boss = EnemyRules.IsBoss(kind);
            if (boss && flashGap > 0f) return;
            flash = 0.08f;
            if (boss) flashGap = BossFlashGap;
            float g = boss ? BossFlash : 1.6f;
            emissionOverride = new Color(g, g, g); emissionMul = 1f; ApplyBlocks();
        }

        public void Tick(float dt)
        {
            if (flashGap > 0f) flashGap -= dt;
            if (flash > 0f)
            {
                flash -= dt;
                if (flash <= 0f) ResetEmission();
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
            if (modelTabanVar) Kaldir(0f);
            ResetEmission();
            flash = 0f; // ölen düşman artık Tick almaz: parlama sıfırlanmazsa VAT'ta ölüm boyunca bembeyaz kalır
            transform.localScale = Size;
            if (vatAktif) { VatOyna(VatVeri.Olum); return; }
            // Ekran dışında doğup hiç çizilmemiş iskeletin Animator'ı henüz başlamamış olabilir.
            if (anim && anim.isInitialized) anim.SetTrigger(DieHash);
        }

        bool HareketParametreleri()
        {
            if (!anim || !anim.isInitialized) return false;
            if (hareketParam < 0)
            {
                hareketParam = 0;
                foreach (var p in anim.parameters) if (p.nameHash == HizHash) hareketParam = 1;
            }
            return hareketParam == 1;
        }

        /// <summary>Hareket animasyonu karışımı (bekle / yürü / koş).</summary>
        public void AnimHiz(float oran, float dt) { if (HareketParametreleri()) anim.SetFloat(HizHash, oran, 0.25f, dt); }

        public void AnimUcus(bool ucuyor)
        {
            if (!HareketParametreleri() || anim.GetBool(UcusHash) == ucuyor) return;
            anim.SetBool(UcusHash, ucuyor);
            if (ucuyor) anim.ResetTrigger(AttackHash);
        }

        /// <summary>Modeli kökten bu kadar metre yukarı kaldırır (çarpışma ve konum yerde kalır).</summary>
        public void Kaldir(float metre)
        {
            if (!anim) return;
            var m = anim.transform;
            if (!modelTabanVar) { modelTaban = m.localPosition; modelTabanVar = true; }
            m.localPosition = modelTaban + Vector3.up * (metre / Mathf.Max(0.01f, transform.localScale.y));
        }

        public void PlayAttack() { if (vatAktif) VatOyna(VatVeri.Saldiri); else if (anim && anim.isInitialized) anim.SetTrigger(AttackHash); }
        public void PlaySpawn() { if (vatAktif) VatOyna(VatVeri.Dogus); else if (anim && anim.isInitialized) anim.SetTrigger(SpawnHash); }
        /// <summary>Animatörde adlı bir tetik (Magma Devi: Vurus, Halka, Cagir); tetik yoksa saldırı klibine düşer.</summary>
        public void PlayTrigger(string name)
        {
            if (vatAktif || !anim || !anim.isInitialized) { PlayAttack(); return; }
            foreach (var p in anim.parameters)
                if (p.name == name && p.type == AnimatorControllerParameterType.Trigger) { anim.SetTrigger(name); return; }
            anim.SetTrigger(AttackHash);
        }
        /// <summary>Kendi ışımasını k katına indirir (0 = söndü); havuza dönünce sıfırlanır.</summary>
        public void FadeEmission(float k) { emissionOverride = null; emissionMul = Mathf.Clamp01(k); ApplyBlocks(); }

        /// <summary>Modelin rengini değiştirir (bölge ara bossları); havuza dönünce sıfırlanır.</summary>
        public void SetTint(Color c)
        {
            if (renderers == null) return;
            tinted = c != Color.white;
            tint = c;
            if (vatAktif) return;
            ApplyBlocks();
        }

        /// <summary>Havuzdan yeniden çıkınca önceki rengi (ara boss / elit özelliği) temizler.</summary>
        public void ClearTint() { if (tinted) SetTint(Color.white); }

        void ResetEmission() { emissionOverride = null; emissionMul = 1f; ApplyBlocks(); }

        /// <summary>Renk ve ışımayı her malzemeye ayrı yazar: renk parçanın kendi rengiyle çarpılır, temizlenince blokta renk kalmaz.</summary>
        void ApplyBlocks()
        {
            if (renderers == null || vatAktif || partBase == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                for (int k = 0; k < partBase[i].Length; k++)
                {
                    mpb.Clear();
                    if (tinted) mpb.SetColor(BaseColorId, partBase[i][k] * tint);
                    mpb.SetColor(EmissionId, emissionOverride ?? partEmission[i][k] * emissionMul);
                    r.SetPropertyBlock(mpb, k);
                }
            }
        }
    }
}
