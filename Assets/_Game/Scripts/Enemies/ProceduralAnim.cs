using UnityEngine;

namespace KulSunagi
{
    /// <summary>İskeleti olmayan düşmanların kodla yapılan animasyonu: balçık zıplar, yarasa kanat çırpar.</summary>
    public sealed class ProceduralAnim : MonoBehaviour
    {
        public enum Mode { Slime, Bat, Knight, Float, Wraith }

        public Mode mode;
        public Transform body;
        public Transform wingLeft, wingRight;
        /// <summary>Kurt Şövalye: kodla eklenen kalça kemikleri (bacaklar bunlara bağlı).</summary>
        public Transform legLeft, legRight;
        public float hopSpeed = 7f;
        public float flyHeight = 1.4f;
        /// <summary>Kor Ruhu: titreyen alev dilleri.</summary>
        public Transform[] flames;
        /// <summary>Kefen Hayaleti: rüzgârda salınan etek (gövdenin alt parçası).</summary>
        public Transform skirt;

        Enemy enemy;
        Vector3 bodyBase, lastPos;
        Vector3[] flameBase;
        Quaternion skirtBase = Quaternion.identity;
        float phase, gait, pace, lean;
        /// <summary>Bir tam adım döngüsünde (sol + sağ) alınan yol, metre.</summary>
        const float Stride = 2.6f;

        void Awake()
        {
            enemy = GetComponent<Enemy>();
            if (body) bodyBase = body.localPosition;
            if (skirt) skirtBase = skirt.localRotation;
            if (flames != null)
            {
                flameBase = new Vector3[flames.Length];
                for (int i = 0; i < flames.Length; i++) flameBase[i] = flames[i] ? flames[i].localScale : Vector3.one;
            }
        }

        void OnEnable()
        {
            phase = Random.value * 10f;
            gait = phase;
            pace = lean = 0f;
            lastPos = transform.position;
            if (legLeft) legLeft.localRotation = Quaternion.identity;
            if (legRight) legRight.localRotation = Quaternion.identity;
            if (body)
            {
                body.localScale = Vector3.one;
                body.localPosition = bodyBase;
            }
        }

        void Update()
        {
            if (body == null) return;
            float t = Time.time + phase;
            bool dying = enemy != null && enemy.index < 0;

            if (mode == Mode.Knight)
            {
                KnightGait(dying, t);
                return;
            }

            if (mode == Mode.Float || mode == Mode.Wraith)
            {
                FloatBob(dying, t);
                if (mode == Mode.Wraith && skirt && !dying)
                    skirt.localRotation = skirtBase * Quaternion.Euler(Mathf.Sin(t * 2.4f) * 9f, 0f, Mathf.Sin(t * 1.9f + 0.8f) * 7f);
                return;
            }

            if (mode == Mode.Slime)
            {
                if (dying)
                {
                    // Ölünce yayvanlaşıp kaybolur
                    float k = Mathf.Clamp01(enemy.deathTimer / 0.35f);
                    body.localScale = new Vector3(1f + k * 0.8f, Mathf.Max(0.02f, 1f - k), 1f + k * 0.8f);
                    body.localPosition = bodyBase;
                    return;
                }
                float s = Mathf.Abs(Mathf.Sin(t * hopSpeed * 0.5f));
                float squash = s < 0.15f ? 0.75f + s : 1f;
                body.localPosition = bodyBase + Vector3.up * (s * 0.45f);
                body.localScale = new Vector3(1f + (1f - squash) * 0.6f, squash + s * 0.15f, 1f + (1f - squash) * 0.6f);
            }
            else
            {
                if (dying)
                {
                    float k = Mathf.Clamp01(enemy.deathTimer / 0.5f);
                    body.localPosition = bodyBase + Vector3.up * (flyHeight * (1f - k));
                    body.localRotation = Quaternion.Euler(k * 160f, 0f, k * 90f);
                    body.localScale = Vector3.one * (1f - k * 0.6f);
                    return;
                }
                body.localPosition = bodyBase + Vector3.up * (flyHeight + Mathf.Sin(t * 3.1f) * 0.25f);
                body.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.3f) * 10f, 0f, Mathf.Sin(t * 1.7f) * 12f);
                float flap = Mathf.Sin(t * 22f) * 55f;
                if (wingLeft) wingLeft.localRotation = Quaternion.Euler(0f, 0f, flap);
                if (wingRight) wingRight.localRotation = Quaternion.Euler(0f, 0f, -flap);
            }
        }

        /// <summary>Süzülme: gövde yerden yukarıda 0,15 m / 1,6 Hz salınır, alev dilleri titrer; ölünce söner.</summary>
        void FloatBob(bool dying, float t)
        {
            if (dying)
            {
                float k = Mathf.Clamp01(enemy.deathTimer / 0.5f);
                body.localPosition = bodyBase + Vector3.up * (k * 0.6f);
                body.localScale = Vector3.one * Mathf.Max(0.02f, 1f - k);
                return;
            }
            body.localPosition = bodyBase + Vector3.up * (Mathf.Sin(t * 1.6f * 2f * Mathf.PI) * 0.15f);
            body.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.9f) * 12f, 0f);
            if (flames == null || flameBase == null) return;
            for (int i = 0; i < flames.Length; i++)
            {
                if (flames[i] == null) continue;
                float f = 1f + Mathf.Sin(t * 9f + i * 1.7f) * 0.18f + Mathf.Sin(t * 23f + i) * 0.07f;
                flames[i].localScale = Vector3.Scale(flameBase[i], new Vector3(1f / Mathf.Sqrt(f), f, 1f / Mathf.Sqrt(f)));
            }
        }

        /// <summary>
        /// Kurt Şövalye yürüyüşü: adım hızı gerçek yürüme hızından gelir (kaymaz). Bacaklar kalçadan öne-arkaya
        /// salınır, gövde her adımda yükselip alçalır, ağırlık basan bacağa kayar, omuzlar ters döner.
        /// Hücumda koşar ve öne eğilir; gerilirken durup geriye yaslanır.
        /// </summary>
        void KnightGait(bool dying, float t)
        {
            float dt = Time.deltaTime;
            var pos = transform.position;
            if (dying || dt <= 0f)
            {
                lastPos = pos;
                if (dying)
                {
                    body.localPosition = bodyBase;
                    if (legLeft) legLeft.localRotation = Quaternion.identity;
                    if (legRight) legRight.localRotation = Quaternion.identity;
                }
                return;
            }
            float moved = new Vector2(pos.x - lastPos.x, pos.z - lastPos.z).magnitude;
            lastPos = pos;
            float speed = moved > 3f ? 0f : moved / dt; // havuzdan yeniden doğunca sıçrama sayılmasın
            pace = Mathf.Lerp(pace, speed, 1f - Mathf.Exp(-10f * dt));
            gait += pace / Stride * Mathf.PI * 2f * dt;

            float c = enemy != null ? enemy.charge : 0f;
            float walk = c < 0f ? 0f : Mathf.Clamp01(pace / 2.2f);
            float s = Mathf.Sin(gait), co = Mathf.Cos(gait);
            float swing = s * (c > 0f ? 34f : 25f) * walk;
            if (legLeft) legLeft.localRotation = Quaternion.Euler(swing, 0f, 0f);
            if (legRight) legRight.localRotation = Quaternion.Euler(-swing, 0f, 0f);

            // Bacaklar dikken gövde en yüksekte; durunca hafif nefes
            float bob = Mathf.Abs(co) * 0.09f * walk + Mathf.Sin(t * 1.7f) * 0.025f * (1f - walk);
            body.localPosition = bodyBase + Vector3.up * bob;
            float target = c < 0f ? -14f : c > 0f ? 24f : 7f * walk;
            lean = Mathf.Lerp(lean, target, 1f - Mathf.Exp(-8f * dt));
            body.localRotation = Quaternion.Euler(lean, s * 6f * walk, -s * 4f * walk);
        }
    }
}
