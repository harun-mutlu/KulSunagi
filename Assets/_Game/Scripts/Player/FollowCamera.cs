using UnityEngine;
using UnityEngine.InputSystem;

namespace KulSunagi
{
    /// <summary>Kamera açısı/uzaklığı kuralları (saf, test edilebilir).</summary>
    public static class KameraKurallari
    {
        public const float MinPitch = 15f, MaxPitch = 82f, DefaultPitch = 48f;
        public const float MinDistance = 8f, MaxDistance = 34f, DefaultDistance = 18f;
        /// <summary>Tekerleğin bir tıkında uzaklık bu oranla çarpılır.</summary>
        public const float ZoomStep = 0.88f;
        /// <summary>Kameranın yerden en az yüksekliği ve oyuncuya en fazla yaklaşması.</summary>
        public const float Clearance = 1.0f, MinClear = 3f;
        /// <summary>Kamera arena sınırının en fazla bu kadar dışına çıkar (ötesi kayalık + yamaç ormanı)...</summary>
        public const float BoundaryMargin = 2f;
        /// <summary>...meğer ki yerden bu kadar yüksekte, ağaçların üstünde olsun.</summary>
        public const float BoundaryHeight = 14f;
        /// <summary>Engel kalkınca kameranın geri açılma keskinliği (öne çekilme anında).</summary>
        public const float ClearRelease = 3f;

        /// <summary>
        /// İmleç yalnız menüde, kart seçiminde, duraklamada, dirilme ve oyun sonu ekranında görünür;
        /// oynanışta gizli ve kilitlidir, fare hareketi kamerayı doğrudan çevirir.
        /// </summary>
        public static bool ImlecSerbest(bool basladi, bool bitti, bool duraklama, bool kartlar, bool dirilme)
            => !basladi || bitti || duraklama || kartlar || dirilme;

        /// <summary>Giriş animasyonunda (iniş, tur, 3-2-1) fare ve klavye kamerayı çeviremez; BAŞLA! anında açılır.</summary>
        public static bool GirdiAcik(bool girisOynuyor) => !girisOynuyor;

        public static float Yaw(float yaw, float delta) => Mathf.Repeat(yaw + delta, 360f);

        public static float Pitch(float pitch, float delta) => Mathf.Clamp(pitch + delta, MinPitch, MaxPitch);

        /// <summary>Tekerlek: ileri (artı) yaklaştırır. Değerin büyüklüğü önemsiz (Windows'ta tık başına 120 gelir), her kare en fazla bir adım.</summary>
        public static float Zoom(float distance, float scroll)
        {
            if (Mathf.Abs(scroll) < 0.01f) return distance;
            float d = scroll > 0f ? distance * ZoomStep : distance / ZoomStep;
            return Mathf.Clamp(d, MinDistance, MaxDistance);
        }

        /// <summary>Kare hızından bağımsız üstel yaklaşma; hedefi aşmaz.</summary>
        public static float Damp(float current, float target, float sharpness, float dt)
            => Mathf.Lerp(current, target, 1f - Mathf.Exp(-sharpness * dt));

        /// <summary>Açı için <see cref="Damp"/>: kısa yoldan döner (350° → 10° ileri 20°).</summary>
        public static float DampAngle(float current, float target, float sharpness, float dt)
            => Mathf.Repeat(current + Mathf.DeltaAngle(current, target) * (1f - Mathf.Exp(-sharpness * dt)), 360f);

        /// <summary>Engel mesafesi: yakına anında, uzağa yavaşça (engel kalkınca kamera geri fırlamasın).</summary>
        public static float ClearSmooth(float current, float allowed, float dt)
            => allowed <= current ? allowed : Damp(current, allowed, ClearRelease, dt);

        /// <summary>Alan derinliği: kameranın gerçek uzaklığındaki oyuncu net, çok ötesi yumuşakça bulanık.</summary>
        public static (float start, float end) DofRange(float focus) => (focus + 6f, focus + 40f);

        /// <summary>
        /// Oyuncudan kameraya giden ışın boyunca yeri örnekler; tepe/dağ araya girerse ya da kamera alçaktan
        /// arena sınırının (<paramref name="arenaRadius"/>) ötesindeki kayalık/ormana girecekse onun önüne çeker.
        /// </summary>
        public static float ClearDistance(System.Func<float, float, float> height, Vector3 pivot, Vector3 back, float distance,
                                          float arenaRadius = float.PositiveInfinity)
        {
            const float step = 0.5f;
            float edge2 = (arenaRadius + BoundaryMargin) * (arenaRadius + BoundaryMargin);
            bool Blocked(float t)
            {
                var q = pivot + back * t;
                float h = height(q.x, q.z);
                return q.y < h + Clearance || (q.x * q.x + q.z * q.z > edge2 && q.y < h + BoundaryHeight);
            }
            for (float t = step; t <= distance; t += step)
            {
                if (!Blocked(t)) continue;
                // Engelin başladığı yeri incelt: 0.5 m'lik basamaklarla kare kare sıçramasın
                float lo = t - step, hi = t;
                for (int i = 0; i < 5; i++) { float mid = (lo + hi) * 0.5f; if (Blocked(mid)) hi = mid; else lo = mid; }
                return Mathf.Max(MinClear, lo);
            }
            return distance;
        }
    }

    /// <summary>
    /// Oyuncuyu takip eden kamera. Sol ya da sağ tık basılıyken fareyle 360° döner ve eğilir, Q/E ile döner,
    /// tekerlekle yaklaşır/uzaklaşır, orta tık varsayılan açıya döndürür. Seçilen açı koşular arasında korunur.
    /// Yalnız takip noktası gecikmeli izler; kamera o noktanın etrafında katı bir yörüngede döner (döndürürken sallanmaz).
    /// </summary>
    public sealed class FollowCamera : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] float distance = 18f;
        [SerializeField] float pitch = 48f;
        [SerializeField] float yaw;
        [SerializeField] float mouseSensitivity = 0.2f;
        [SerializeField] float keyRotateSpeed = 110f;
        [SerializeField] float followSharpness = 10f;
        /// <summary>Açıların hedefe oturma keskinliği: fare girdisinin kare kare titreşimini süzer, gecikme hissettirmez.</summary>
        [SerializeField] float rotateSharpness = 22f;
        [SerializeField] float zoomSharpness = 10f;

        InputAction look, rotate, zoom, reset;
        float targetDistance, currentDistance, clearDistance;
        float smoothYaw, smoothPitch;
        Vector3 followPoint, basePosition;

        // Koşular arasında (aynı oturumda) korunan seçim
        static bool hasSaved;
        static float savedYaw, savedPitch, savedDistance;
        float trauma;
        float noiseSeed;

        public static FollowCamera Instance { get; private set; }
        /// <summary>Giriş turunun açısı (derece); oyuncunun kendi açısına eklenir, tur bitince 0.</summary>
        public static float IntroYawOffset;

        public Transform Target { get => target; set => target = value; }
        /// <summary>Kameradan oyuncuya gerçek uzaklık (engel nedeniyle öne çekilmiş olabilir); alan derinliği odağı.</summary>
        public float FocusDistance => clearDistance > 0f ? clearDistance : distance;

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
            zoom = new InputAction("Zoom", binding: "<Mouse>/scroll/y");
            reset = new InputAction("ResetCam", binding: "<Mouse>/middleButton");
            rotate = Kontroller.KameraCevir; // paylaşılır (Ayarlar → Kontroller)
            if (hasSaved) { yaw = savedYaw; pitch = savedPitch; distance = savedDistance; }
            pitch = Mathf.Clamp(pitch, KameraKurallari.MinPitch, KameraKurallari.MaxPitch);
            distance = Mathf.Clamp(distance, KameraKurallari.MinDistance, KameraKurallari.MaxDistance);
            targetDistance = currentDistance = distance;
        }

        void OnEnable() { look.Enable(); zoom.Enable(); reset.Enable(); }
        void OnDisable() { look.Disable(); zoom.Disable(); reset.Disable(); Imlec(true); }
        void OnDestroy() { look.Dispose(); zoom.Dispose(); reset.Dispose(); }

        /// <summary>Oyun durumuna göre imleci gösterir ya da gizleyip kilitler. Kilit yeni açıldıysa bu kare bakış okunmaz (sıçrama olmasın).</summary>
        bool ImlecGuncelle()
        {
            var run = RunManager.Instance;
            bool serbest = run == null || KameraKurallari.ImlecSerbest(run.Started, run.IsOver, run.IsPaused, run.CanChoose, run.AwaitingRevive);
            bool kilitliydi = Cursor.lockState == CursorLockMode.Locked;
            Imlec(serbest);
            return !serbest && kilitliydi && Application.isFocused;
        }

        static void Imlec(bool serbest)
        {
            var mod = serbest ? CursorLockMode.None : CursorLockMode.Locked;
            if (Cursor.lockState != mod) Cursor.lockState = mod;
            if (Cursor.visible != serbest) Cursor.visible = serbest;
        }


        void Start() => SnapToTarget();

        void LateUpdate()
        {
            bool bak = ImlecGuncelle();
            if (target == null) return;
            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                var run = RunManager.Instance;
                if (KameraKurallari.GirdiAcik(run != null && run.IntroActive))
                {
                    if (bak)
                    {
                        var m = look.ReadValue<Vector2>();
                        float sens = mouseSensitivity * GameSettings.MouseSens;
                        yaw = KameraKurallari.Yaw(yaw, m.x * sens);
                        pitch = KameraKurallari.Pitch(pitch, -m.y * sens);
                    }
                    yaw = KameraKurallari.Yaw(yaw, rotate.ReadValue<float>() * keyRotateSpeed * dt);
                    targetDistance = KameraKurallari.Zoom(targetDistance, zoom.ReadValue<float>());
                    if (reset.WasPressedThisFrame())
                    {
                        yaw = 0f; pitch = KameraKurallari.DefaultPitch; targetDistance = KameraKurallari.DefaultDistance;
                    }
                }
                smoothYaw = KameraKurallari.DampAngle(smoothYaw, yaw, rotateSharpness, dt);
                smoothPitch = KameraKurallari.Damp(smoothPitch, pitch, rotateSharpness, dt);
                currentDistance = KameraKurallari.Damp(currentDistance, targetDistance, zoomSharpness, dt);
                distance = currentDistance;
                followPoint = Vector3.Lerp(followPoint, target.position, 1f - Mathf.Exp(-followSharpness * dt));
                hasSaved = true; savedYaw = yaw; savedPitch = pitch; savedDistance = targetDistance;
            }
            var rot = Quaternion.Euler(smoothPitch, smoothYaw + IntroYawOffset, 0f);
            float allowed = Allowed(rot);
            clearDistance = dt > 0f ? KameraKurallari.ClearSmooth(clearDistance, allowed, dt) : Mathf.Min(clearDistance, allowed);
            basePosition = Pivot - rot * Vector3.forward * clearDistance;

            trauma = Mathf.Max(0f, trauma - 1.5f * Time.unscaledDeltaTime);
            float s = trauma * trauma;
            float tt = Time.unscaledTime * 22f;
            var offset = new Vector3(Mathf.PerlinNoise(noiseSeed, tt) - 0.5f, Mathf.PerlinNoise(noiseSeed + 7f, tt) - 0.5f, 0f) * (1.4f * s);
            float roll = (Mathf.PerlinNoise(noiseSeed + 13f, tt) - 0.5f) * 6f * s;
            transform.rotation = rot * Quaternion.Euler(0f, 0f, roll);
            transform.position = basePosition + rot * offset;
        }

        Vector3 Pivot => followPoint + Vector3.up;

        /// <summary>Bu açıda tepe/dağ ya da sınır ormanı araya girmeden gidilebilecek en uzak mesafe.</summary>
        float Allowed(Quaternion rot)
            => KameraKurallari.ClearDistance(Zemin.Yukseklik, Pivot, -(rot * Vector3.forward), distance, RunConfig.ArenaRadius);

        /// <summary>Fareyle sürükleme gibi hedef açıyı kaydırır (teşhis için; yumuşatma normal çalışır).</summary>
        public void Nudge(float dYaw, float dPitch)
        {
            yaw = KameraKurallari.Yaw(yaw, dYaw);
            pitch = KameraKurallari.Pitch(pitch, dPitch);
        }

        /// <summary>Açıyı ve uzaklığı doğrudan ayarlar (teşhis/sinematik için), sınırlara uyar.</summary>

        public void SetView(float newYaw, float newPitch, float newDistance)
        {
            yaw = KameraKurallari.Yaw(newYaw, 0f);
            pitch = KameraKurallari.Pitch(newPitch, 0f);
            targetDistance = currentDistance = distance = Mathf.Clamp(newDistance, KameraKurallari.MinDistance, KameraKurallari.MaxDistance);
            SnapToTarget();
        }

        public string Describe() => $"yaw {yaw:0} eğim {pitch:0} uzaklık {currentDistance:0.0} gerçek {FocusDistance:0.0} kamera-yer {transform.position.y - Zemin.Yukseklik(transform.position.x, transform.position.z):0.0}";

        public void SnapToTarget()
        {
            if (target == null) return;
            followPoint = target.position;
            smoothYaw = yaw; smoothPitch = pitch;
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            clearDistance = Allowed(rot);
            basePosition = Pivot - rot * Vector3.forward * clearDistance;
            transform.SetPositionAndRotation(basePosition, rot);
        }
    }
}
