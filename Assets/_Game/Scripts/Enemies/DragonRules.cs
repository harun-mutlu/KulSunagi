using UnityEngine;

namespace KulSunagi
{
    public enum DragonAttack { Breath, Rain, Tail, Wall }

    /// <summary>Kül Ejderhası'nın saldırı kuralları (saf, test edilebilir). Hasarlar 4. dakika ölçeğinde; boss gibi geç geldikçe büyür.</summary>
    public static class DragonRules
    {
        /// <summary>Hareket animasyonu: hız / taban hız (0 bekle, 1 yürü, 2,2 koş).</summary>
        public const float YurumeOraniTavan = 3f;
        public static float YurumeOrani(float hiz, float tabanHiz) => tabanHiz <= 0.01f ? 1f : UnityEngine.Mathf.Clamp(hiz / tabanHiz, 0f, YurumeOraniTavan);

        /// <summary>Ateş yağmurunda havalanır: bu kadar yükselir, yağmur düşünce iner.</summary>
        public const float UcusYuksekligi = 6f;
        public const float UcusTirmanis = 8f;
        public const float YagmurUcusSuresi = RainWindup + 0.5f;
        public static float UcusHedefi(float ucusKalan) => ucusKalan > 0f ? UcusYuksekligi : 0f;

        /// <summary>Ateş nefesi: önündeki koni, işaretten sonra bir süre yakar.</summary>
        public const float BreathRange = 11f;
        public const float BreathHalfAngle = 26f;
        public const float BreathWindup = 1.1f;
        public const float BreathDuration = 1.4f;
        public const float BreathTick = 0.25f;
        public const float BreathDamage = 7f;

        /// <summary>Ateş yağmuru: oyuncunun çevresine düşen işaretli halkalar.</summary>
        public const int RainCount = 6;
        public const float RainRadius = 2.6f;
        public const float RainWindup = 1.4f;
        public const float RainDamage = 18f;

        /// <summary>Kuyruk savurma: yakındaysan çevresine vurur.</summary>
        public const float TailRadius = 6.5f;
        public const float TailWindup = 0.8f;
        public const float TailDamage = 22f;

        /// <summary>Ejderha yalnız bu mesafedeki oyuncuya saldırır; daha uzaktaysa saldırmadan peşinden yürür.
        /// (Oyuncu geri bildirimi: yağmur nerede olursan ol üstüne düşüyordu, koşarak kaçılamıyordu.)</summary>
        public const float AttackReach = 18f;
        public static bool CanAttack(float distance) => distance <= AttackReach;

        /// <summary>İki saldırı arası dinlenme.</summary>
        public const float Rest = 3.2f;

        public static bool InBreath(Vector3 origin, Vector3 forward, Vector3 point)
        {
            var d = point - origin;
            d.y = 0f;
            forward.y = 0f;
            float dist = d.magnitude;
            if (dist > BreathRange) return false;
            if (dist < 1.5f) return true;
            return Vector3.Angle(forward, d) <= BreathHalfAngle;
        }

        /// <summary>Mesafeye göre saldırı: dibindeysen kuyruk, uzaktaysan yağmur, ortada nefes ve yağmur sırayla.</summary>
        public static DragonAttack Pick(float distance, int counter)
        {
            if (distance < TailRadius - 1f) return DragonAttack.Tail;
            // Uzakta: yağmur ve ateş duvarı sırayla; orta mesafede nefes → yağmur → duvar
            if (distance > BreathRange + 2f) return counter % 2 == 0 ? DragonAttack.Rain : DragonAttack.Wall;
            return (counter % 3) switch { 0 => DragonAttack.Breath, 1 => DragonAttack.Rain, _ => DragonAttack.Wall };
        }
    }
}
