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
        public const float DashCooldown = 1.2f;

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
        float vy, dashTimer, dashCd, airTime;
        int airJumpsUsed;
        Vector3 lastDir = Vector3.forward;

        static readonly int CastHash = Animator.StringToHash("Cast");

        /// <summary>Üst gövde büyü atma animasyonu (bacaklar koşmaya devam eder).</summary>
        public void PlayCast() { if (anim) anim.SetTrigger(CastHash); }

        /// <summary>Seçilen kahramanın modelini açar, diğerlerini kapatır.</summary>
        public void SetCharacter(CharacterId id)
        {
            if (models == null || models.Length == 0) return;
            int i = Mathf.Clamp((int)id, 0, models.Length - 1);
            for (int k = 0; k < models.Length; k++) if (models[k]) models[k].SetActive(k == i);
            anim = models[i] ? models[i].GetComponentInChildren<Animator>() : null;
            if (anim == null) return;
            // Seçim ekranında dünya durur ama kahraman nefes almaya devam etsin
            var run = RunManager.Instance;
            anim.updateMode = run != null && run.Started ? AnimatorUpdateMode.Normal : AnimatorUpdateMode.UnscaledTime;
            anim.Rebind();
            anim.Update(0f);
        }

        public bool IsDashing => dashTimer > 0f;

        /// <summary>Oto Oyuncu (bot) girişi: doluysa klavye yerine bu dünya yönü kullanılır.</summary>
        public Vector3? BotWorldDir;
        /// <summary>Bot bir sonraki karede atılsın.</summary>
        public bool BotDash;
        /// <summary>Oto Oyuncu: bu kare zıpla.</summary>
        public bool BotJump;

        /// <summary>Oyuncuyu bir noktaya ışınlar (bölge geçişi).</summary>
        public void Teleport(Vector3 p)
        {
            if (cc == null) cc = GetComponent<CharacterController>();
            cc.enabled = false;
            transform.position = p;
            cc.enabled = true;
        }
        public float DashCooldownRemaining => Mathf.Max(0f, dashCd);
        public float HeightAboveGround => transform.position.y;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (models != null && models.Length > 0) SetCharacter(RunManager.LastCharacter);
            else anim = GetComponentInChildren<Animator>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

            move = new InputAction("Move");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");

            jump = new InputAction("Jump", binding: "<Keyboard>/space");
            jump.AddBinding("<Gamepad>/buttonSouth");

            dash = new InputAction("Dash", binding: "<Keyboard>/leftShift");
            dash.AddBinding("<Keyboard>/rightShift");
            dash.AddBinding("<Gamepad>/buttonEast");
        }

        void OnEnable() { move.Enable(); jump.Enable(); dash.Enable(); }
        void OnDisable() { move.Disable(); jump.Disable(); dash.Disable(); }
        void OnDestroy() { move.Dispose(); jump.Dispose(); dash.Dispose(); }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var run = RunManager.Instance;
            if (run != null && run.PlayerHealth.IsDead)
            {
                if (anim) anim.SetBool(DeadHash, true);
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
            if (BotWorldDir.HasValue) { var b = BotWorldDir.Value; b.y = 0f; dir = Vector3.ClampMagnitude(b, 1f); }

            float speed = run != null ? run.Stats.MoveSpeed : 7f;
            dashCd -= dt;
            bool wantDash = dash.WasPressedThisFrame() || BotDash;
            BotDash = false;
            if (wantDash && dashCd <= 0f)
            {
                dashTimer = DashDuration;
                dashCd = DashCooldown * (run != null ? run.Stats.DashCooldownMul : 1f);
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
            vy -= Gravity * dt;
            // Uzun Atlayış: havadayken daha hızlı ilerle
            if (airTime > 0.08f && stats != null) speed *= stats.AirSpeedMul;

            cc.Move((dir * speed + Vector3.up * vy) * dt);

            var p = transform.position;
            var clamped = RunConfig.ClampToArena(p, 1.5f);
            if ((clamped - p).sqrMagnitude > 0.0001f)
            {
                cc.enabled = false;
                transform.position = clamped;
                cc.enabled = true;
            }

            // Yere değme kare kare titreyebilir; kısa havada kalmaları animasyona yansıtma.
            airTime = cc.isGrounded ? 0f : airTime + dt;
            if (anim)
            {
                anim.SetFloat(SpeedHash, dir.magnitude, 0.08f, dt);
                anim.SetBool(GroundedHash, airTime < 0.15f);
            }
        }
    }
}
