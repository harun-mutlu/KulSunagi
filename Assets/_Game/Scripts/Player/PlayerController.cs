using UnityEngine;
using UnityEngine.InputSystem;

namespace KulSunagi
{
    /// <summary>Kameraya göre hareket, zıplama ve atılma.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        public const float JumpVelocity = 9f;
        public const float Gravity = 26f;
        public const float DashDuration = 0.18f;
        public const float DashSpeedMul = 3.2f;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int GroundedHash = Animator.StringToHash("Grounded");
        static readonly int DashHash = Animator.StringToHash("Dash");
        static readonly int DeadHash = Animator.StringToHash("Dead");

        [SerializeField] Transform cameraTransform;
        [Tooltip("CharacterId sırasıyla kahraman modelleri; yalnızca seçilen açık kalır.")]
        [SerializeField] GameObject[] models;

        CharacterController cc;
        Animator anim;
        InputAction move, jump, dash;
        float vy, dashTimer, airTime;
        int airJumpsUsed;
        Vector3 lastDir = Vector3.forward;

        static readonly int CastHash = Animator.StringToHash("Cast");

        /// <summary>Silah kolu atış animasyonu (bacaklar ve gövde koşmaya devam eder).</summary>
        public void PlayCast() { if (anim) anim.SetTrigger(CastHash); }

        Transform weaponTip, weaponHand;

        /// <summary>Mermilerin çıktığı nokta: silahın ucu, yoksa silahlı el, yoksa göğüs hizası.</summary>
        public Vector3 CastOrigin =>
            weaponTip ? weaponTip.position : weaponHand ? weaponHand.position : transform.position + Vector3.up * 1.5f;

        static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        /// <summary>Seçilen kahramanın modelini açar, diğerlerini kapatır.</summary>
        public void SetCharacter(CharacterId id)
        {
            if (models == null || models.Length == 0) return;
            int i = Mathf.Clamp((int)id, 0, models.Length - 1);
            for (int k = 0; k < models.Length; k++) if (models[k]) models[k].SetActive(k == i);
            activeModel = models[i] ? models[i].transform : null;
            if (activeModel) modelBaseY = activeModel.localPosition.y;
            anim = models[i] ? models[i].GetComponentInChildren<Animator>() : null;
            weaponTip = activeModel ? FindDeep(activeModel, "SilahUcu") : null;
            weaponHand = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (anim == null) return;
            // Seçim ekranında dünya durur ama kahraman nefes almaya devam etsin
            var run = RunManager.Instance;
            anim.updateMode = run != null && run.Started ? AnimatorUpdateMode.Normal : AnimatorUpdateMode.UnscaledTime;
            anim.Rebind();
            anim.Update(0f);
        }

        Transform activeModel;
        float modelBaseY;
        /// <summary>Giriş animasyonunda modelin yerden yüksekliği (gövde yerinde kalır).</summary>
        public float IntroLift { get; set; }

        public bool IsDashing => dashTimer > 0f;
        float lastDashAt = -100f;
        /// <summary>Son atılma bu kadar saniye içinde mi başladı? (Atılmayla geçilen boss saldırıları.)</summary>
        /// <summary>Oyuncu bu karede hareket ediyor mu (Rüzgâr Adımı).</summary>
        public bool Moving { get; private set; }
        /// <summary>Yere iniş (havada kalınan süre).</summary>
        public event System.Action<float> Landed;

        public bool DashedWithin(float seconds) => Time.time - lastDashAt <= seconds;

        /// <summary>Oto Oyuncu (bot) girişi: doluysa klavye yerine bu dünya yönü kullanılır.</summary>
        public Vector3? BotWorldDir;
        /// <summary>Bot bir sonraki karede atılsın.</summary>
        public bool BotDash;
        /// <summary>Oto Oyuncu: bu kare zıpla.</summary>
        public bool BotJump;
        /// <summary>Dışarıdan itme (m/sn), örn. Ayaz Rüzgârı. Her kare yeniden yazılır.</summary>
        public Vector3 ExternalPush;

        /// <summary>Oyuncuyu bir noktaya ışınlar (bölge geçişi).</summary>
        public void Teleport(Vector3 p)
        {
            if (cc == null) cc = GetComponent<CharacterController>();
            cc.enabled = false;
            // Hedef zeminin altında kalmasın (arazi): en az yer + 5 cm
            float g = Zemin.Yukseklik(p.x, p.z) + 0.05f;
            transform.position = new Vector3(p.x, Mathf.Max(p.y, g), p.z);
            cc.enabled = true;
        }
        /// <summary>Atılma hakkı varsa 0, yoksa sıradaki hakkın dolmasına kalan süre.</summary>
        public float DashCooldownRemaining => RunManager.Instance != null ? RunManager.Instance.Atilma.SonrakiHazir : 0f;
        /// <summary>Arazi yüzeyine göre yükseklik (tepede duran oyuncu yerde sayılır).</summary>
        public float HeightAboveGround { get { var p = transform.position; return p.y - Zemin.Yukseklik(p.x, p.z); } }

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (models != null && models.Length > 0) SetCharacter(RunManager.LastCharacter);
            else anim = GetComponentInChildren<Animator>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

            // Tuşlar Ayarlar → Kontroller'den değişebilir; eylemler paylaşılır, burada kapatılmaz/atılmaz
            move = Kontroller.Hareket;
            jump = Kontroller.Al(Eylem.Zipla);
            dash = Kontroller.Al(Eylem.Atil);
        }


        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var run = RunManager.Instance;
            bool dead = run != null && run.PlayerHealth.IsDead;
            if (anim) anim.SetBool(DeadHash, PlayerAnimRules.DeadFlag(dead));
            if (dead) return;
            if (activeModel)
            {
                var lp = activeModel.localPosition;
                if (Mathf.Abs(lp.y - (modelBaseY + IntroLift)) > 1e-4f) { lp.y = modelBaseY + IntroLift; activeModel.localPosition = lp; }
            }
            if (run != null && run.IntroActive)
            {
                // Girişte hareket yok: süzülürken havada, inince ayakta bekler
                if (anim) { anim.SetFloat(SpeedHash, 0f); anim.SetBool(GroundedHash, IntroLift < 0.05f); }
                return;
            }



            Vector2 input = move.ReadValue<Vector2>();
            Vector3 fwd = Vector3.forward, right = Vector3.right;
            if (cameraTransform != null)
            {
                fwd = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
                right = Vector3.Cross(Vector3.up, fwd);
            }
            Vector3 dir = Vector3.ClampMagnitude(right * input.x + fwd * input.y, 1f);
            Moving = dir.sqrMagnitude > 0.04f;
            if (BotWorldDir.HasValue) { var b = BotWorldDir.Value; b.y = 0f; dir = Vector3.ClampMagnitude(b, 1f); }

            float speed = run != null ? run.MoveSpeedNow : 7f;
            if (run != null) run.Atilma.Tik(dt, run.Stats.DashCooldownMul);
            bool wantDash = dash.WasPressedThisFrame() || BotDash;
            BotDash = false;
            // Atılırken yeni atılma hak yemez; hak yoksa basış boşa gider
            if (wantDash && dashTimer <= 0f && (run == null || run.Atilma.Kullan()))
            {
                dashTimer = DashDuration;
                lastDashAt = Time.time;

                if (anim) anim.SetTrigger(DashHash);
                GameAudio.Play("dash", 0.7f, 0.1f);
            }
            if (dashTimer > 0f)
            {
                dashTimer -= dt;
                speed *= DashSpeedMul;
                if (dir.sqrMagnitude < 0.01f) dir = lastDir;
            }

            if (dir.sqrMagnitude > 0.001f)
            {
                lastDir = dir.normalized;
                var target = Quaternion.LookRotation(lastDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-15f * dt));
            }

            bool grounded = cc.isGrounded;
            if (grounded && vy < 0f) vy = -2f;
            var stats = run != null ? run.Stats : null;
            float jumpV = JumpVelocity * (stats != null ? stats.JumpSpeedMul : 1f);
            if (grounded) airJumpsUsed = 0;
            // Boşluk basılı tutulursa her yere değişte yeniden zıplar.
            bool botJump = BotJump;
            BotJump = false;
            if (grounded && (jump.IsPressed() || botJump)) vy = jumpV;
            else if (!grounded && airTime > 0.08f && jump.WasPressedThisFrame() && stats != null && airJumpsUsed < stats.AirJumps)
            {
                // Kanatlı Çizme: havada ek zıplama
                airJumpsUsed++;
                vy = jumpV * 0.9f;
                var fx = Effects.Instance;
                if (fx) fx.Ring(transform.position + Vector3.up * 0.1f, 1.4f, new Color(0.75f, 0.9f, 1f), 0.3f, 0.3f);
                GameAudio.Play("dash", 0.4f, 0.1f);
            }
            vy -= Gravity * (vy < 0f && stats != null ? stats.FallGravityMul : 1f) * dt;
            // Uzun Atlayış: havadayken daha hızlı ilerle
            if (airTime > 0.08f && stats != null) speed *= stats.AirSpeedMul;

            cc.Move((dir * speed + ExternalPush + Vector3.up * vy) * dt);

            var p = transform.position;
            var clamped = RunConfig.ClampToArena(p, 1.5f);
            if ((clamped - p).sqrMagnitude > 0.0001f)
            {
                cc.enabled = false;
                transform.position = clamped;
                cc.enabled = true;
            }

            // Yere değme kare kare titreyebilir; kısa havada kalmaları animasyona yansıtma.
            if (cc.isGrounded && airTime > 0.15f) Landed?.Invoke(airTime);
            airTime = cc.isGrounded ? 0f : airTime + dt;
            if (anim)
            {
                anim.SetFloat(SpeedHash, dir.magnitude, 0.08f, dt);
                anim.SetBool(GroundedHash, airTime < 0.15f);
            }
        }
    }
}

namespace KulSunagi
{
    /// <summary>Oyuncu animasyon kuralları (saf).</summary>
    public static class PlayerAnimRules
    {
        /// <summary>"Ölü" animasyonu yalnız ölüyken açık; dirilince kapanır (yoksa karakter yatarak koşar).</summary>
        public static bool DeadFlag(bool isDead) => isDead;
    }
}
