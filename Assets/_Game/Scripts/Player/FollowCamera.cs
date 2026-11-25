using UnityEngine;
using UnityEngine.InputSystem;

namespace KulSunagi
{
    /// <summary>Oyuncuyu yukarıdan takip eden kamera. Sağ tık basılıyken fare ya da Q/E ile döner.</summary>
    public sealed class FollowCamera : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] float distance = 18f;
        [SerializeField] float pitch = 48f;
        [SerializeField] float yaw;
        [SerializeField] float mouseSensitivity = 0.2f;
        [SerializeField] float keyRotateSpeed = 110f;
        [SerializeField] float followSharpness = 10f;

        InputAction look, orbit, rotate;
        float trauma;
        float noiseSeed;

        public static FollowCamera Instance { get; private set; }
        public Transform Target { get => target; set => target = value; }

        /// <summary>Kamerayı sarsar; miktarlar birikir, 1'de doyar.</summary>
        public static void Shake(float amount)
        {
            if (Instance != null) Instance.trauma = Mathf.Min(1f, Instance.trauma + amount * GameSettings.ShakeScale);
        }

        void Awake()
        {
            Instance = this;
            noiseSeed = Random.value * 100f;
            look = new InputAction("Look", binding: "<Mouse>/delta");
            orbit = new InputAction("Orbit", binding: "<Mouse>/rightButton");
            rotate = new InputAction("Rotate");
            rotate.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/q").With("Positive", "<Keyboard>/e");
            rotate.AddBinding("<Gamepad>/rightStick/x");
        }

        void OnEnable() { look.Enable(); orbit.Enable(); rotate.Enable(); }
        void OnDisable() { look.Disable(); orbit.Disable(); rotate.Disable(); }
        void OnDestroy() { look.Dispose(); orbit.Dispose(); rotate.Dispose(); }

        void Start() => SnapToTarget();

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                if (orbit.IsPressed()) yaw += look.ReadValue<Vector2>().x * mouseSensitivity;
                yaw += rotate.ReadValue<float>() * keyRotateSpeed * dt;
            }
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            basePosition = Vector3.Lerp(basePosition, Desired(rot), dt > 0f ? 1f - Mathf.Exp(-followSharpness * dt) : 0f);

            trauma = Mathf.Max(0f, trauma - 1.5f * Time.unscaledDeltaTime);
            float s = trauma * trauma;
            float tt = Time.unscaledTime * 22f;
            var offset = new Vector3(Mathf.PerlinNoise(noiseSeed, tt) - 0.5f, Mathf.PerlinNoise(noiseSeed + 7f, tt) - 0.5f, 0f) * (1.4f * s);
            float roll = (Mathf.PerlinNoise(noiseSeed + 13f, tt) - 0.5f) * 6f * s;
            transform.rotation = rot * Quaternion.Euler(0f, 0f, roll);
            transform.position = basePosition + rot * offset;
        }

        Vector3 basePosition;

        Vector3 Desired(Quaternion rot) => target.position + Vector3.up - rot * Vector3.forward * distance;

        public void SnapToTarget()
        {
            if (target == null) return;
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            basePosition = Desired(rot);
            transform.SetPositionAndRotation(basePosition, rot);
        }
    }
}
