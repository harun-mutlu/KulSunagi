using System;

namespace KulSunagi
{
    /// <summary>Can. Hasar sonrası isteğe bağlı kısa dokunulmazlık süresi vardır.</summary>
    public sealed class Health
    {
        float lastHitTime = float.NegativeInfinity;

        public Health(float max, float invulnerableFor = 0f)
        {
            Max = max;
            Current = max;
            InvulnerableFor = invulnerableFor;
        }

        public float Max { get; private set; }
        public float Current { get; private set; }
        public float InvulnerableFor { get; }
        public bool IsDead => Current <= 0f;
        public float Fraction => Max <= 0f ? 0f : Current / Max;

        /// <summary>Hasar işlendiyse true döner (ölü ya da dokunulmazken false).</summary>
        public bool TakeDamage(float amount, float now)
        {
            if (IsDead || amount <= 0f) return false;
            if (now - lastHitTime < InvulnerableFor) return false;
            lastHitTime = now;
            Current = Math.Max(0f, Current - amount);
            return true;
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Math.Min(Max, Current + amount);
        }

        /// <summary>Ölüyken (ya da değilken) canı Max'ın verilen oranına getirir; dokunulmazlık yeniden başlar.</summary>
        public void Revive(float fraction, float now)
        {
            Current = Math.Max(1f, Max * Math.Clamp(fraction, 0f, 1f));
            lastHitTime = now;
        }

        public void SetMax(float max, bool fill)
        {
            Max = max;
            Current = fill ? max : Math.Min(Current, max);
        }
    }
}
