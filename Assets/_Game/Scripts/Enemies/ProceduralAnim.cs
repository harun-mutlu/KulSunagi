using UnityEngine;

namespace KulSunagi
{
    /// <summary>İskeleti olmayan düşmanların kodla yapılan animasyonu: balçık zıplar, yarasa kanat çırpar.</summary>
    public sealed class ProceduralAnim : MonoBehaviour
    {
        public enum Mode { Slime, Bat, Knight }

        public Mode mode;
        public Transform body;
        public Transform wingLeft, wingRight;
        public float hopSpeed = 7f;
        public float flyHeight = 1.4f;

        Enemy enemy;
        Vector3 bodyBase;
        float phase;

        void Awake()
        {
            enemy = GetComponent<Enemy>();
            if (body) bodyBase = body.localPosition;
        }

        void OnEnable()
        {
            phase = Random.value * 10f;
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
                // Kurt Şövalye: ağır adımlarla sallanır; gerilirken geriye yaslanır, atılırken öne eğilir
                if (dying) { body.localPosition = bodyBase; return; }
                float c = enemy != null ? enemy.charge : 0f;
                float lean = c < 0f ? -14f : c > 0f ? 22f : 0f;
                float step = Mathf.Sin(t * hopSpeed);
                body.localPosition = bodyBase + Vector3.up * (Mathf.Abs(step) * (c != 0f ? 0.02f : 0.1f));
                body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(lean, 0f, c != 0f ? 0f : step * 5f), 0.25f);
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
    }
}
