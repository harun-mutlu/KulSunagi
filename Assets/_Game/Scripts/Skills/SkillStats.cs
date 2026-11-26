using System;

namespace KulSunagi
{
    public enum SkillId { Kivilcim, Bicak, Halka, Yildirim, Balta, Hancer, Alev, Buz, Meteor }

    /// <summary>Göktaşı: düşman kümelerine gökten düşen, yere değdiği yerde alan hasarı veren kor taşları.</summary>
    public static class MeteorStats
    {
        public const float Range = 15f;
        /// <summary>Gökten yere düşme süresi; bu sürede yerde hedef halkası görünür.</summary>
        public const float FallTime = 0.55f;
        public static int Count(int level) => 1 + (level - 1) / 2;
        public static float Damage(int level) => 30f + 12f * level;
        public static float Radius(int level, float areaMul) => (2.2f + 0.15f * level) * areaMul;
        public static float Cooldown(int level, float cooldownMul) => System.Math.Max(1.8f, 3.4f - 0.25f * level) * cooldownMul;
    }

    /// <summary>Savrulan Balta: dışarı fırlayıp dönerek geri gelen baltalar; gidişte ve dönüşte keser.</summary>
    public static class AxeStats
    {
        public const float Speed = 15f;
        public static int Count(int level) => 1 + (level - 1) / 2;
        public static float Damage(int level) => 16f + 7.5f * level;
        public static float Cooldown(int level, float cooldownMul) => Math.Max(1.1f, 2.6f - 0.2f * level) * cooldownMul;
        public static float Range(int level) => 8.5f + 0.6f * level;
        public static float HitRadius(float areaMul) => 1.1f * areaMul;
    }

    /// <summary>Hançer Yağmuru: baktığın yöne yelpaze halinde hançer fırlatır.</summary>
    public static class DaggerStats
    {
        public const float Speed = 27f;
        public const float Lifetime = 1.1f;
        /// <summary>Hedef arama menzili.</summary>
        public const float Range = 17f;
        public const float RetargetRange = 9f;
        /// <summary>Dönüş hızı (radyan/sn).</summary>
        public const float TurnRate = 14f;
        public static int Count(int level) => 2 + level;
        public static float Damage(int level) => 6f + 3f * level;
        public static float Cooldown(int level, float cooldownMul) => Math.Max(0.45f, 1.05f - 0.08f * level) * cooldownMul;
        public static int Pierce(int level) => 1 + level / 3;
    }

    /// <summary>Dönen Bıçaklar: etrafında dönen hançerler.</summary>
    public static class BladeStats
    {
        public const float HitInterval = 0.45f;
        public static int Count(int level) => level + 1;
        public static float Radius(int level, float areaMul) => (3.0f + 0.25f * level) * areaMul;
        public static float Damage(int level) => 7f + 4.5f * level;
        public static float AngularSpeed(int level) => 2.6f + 0.25f * level;
    }

    /// <summary>Şok Halkası: aralıklarla genişleyen enerji dalgası.</summary>
    public static class ShockStats
    {
        public const float Knockback = 7f;
        public static float Cooldown(int level, float cooldownMul) => Math.Max(1.2f, 3.0f - 0.25f * level) * cooldownMul;
        public static float Radius(int level, float areaMul) => (5f + 0.8f * level) * areaMul;
        public static float Damage(int level) => 10f + 6f * level;
    }

    /// <summary>Yıldırım: menzildeki rastgele düşmanlara düşer.</summary>
    public static class LightningStats
    {
        public const float Range = 20f;
        public static float Cooldown(int level, float cooldownMul) => Math.Max(0.95f, 2.2f - 0.2f * level) * cooldownMul;
        public static int Strikes(int level) => level;
        public static float Damage(int level) => 20f + 7.5f * level;
        public static float Radius(float areaMul) => 2.0f * areaMul;
    }

    /// <summary>Alev İzi: yürüdüğün yere yanan kor lekeleri bırakır; üstündeki düşmanlar yanar.</summary>
    public static class FlameStats
    {
        public const float TickInterval = 0.5f;
        public const int MaxPatches = 48;
        /// <summary>Bir yanma vuruşunun hasarı (her yarım saniyede).</summary>
        public static float Damage(int level) => 4f + 2.5f * level;
        public static float Radius(int level, float areaMul) => (1.3f + 0.1f * level) * areaMul;
        public static float Duration(int level) => 2f + 0.3f * level;
        /// <summary>Yeni leke: oyuncu yarıçapın yarısından fazla yürüdüyse (şerit kesintisiz görünsün) ya da bir süredir yeni leke düşmediyse.</summary>
        public static bool ShouldDrop(float moved, float sinceDrop, float radius) => moved >= radius * 0.6f || sinceDrop >= 1.2f;
    }

    /// <summary>Buz Mızrağı: en yakın düşmana doğru delip geçen buz ışını; vurduklarını yavaşlatır.</summary>
    public static class FrostStats
    {
        public const float Range = 16f;
        public static int Count(int level) => 1 + (level - 1) / 2;
        public static float Damage(int level) => 16f + 9f * level;
        public static float Cooldown(int level, float cooldownMul) => Math.Max(0.9f, 2.1f - 0.18f * level) * cooldownMul;
        public static float Length(int level) => 13f + 0.8f * level;
        public static float HalfWidth(float areaMul) => 0.55f * areaMul;
        public static float SlowTime(int level) => 1.6f + 0.15f * level;

        /// <summary>(px,pz) noktası, (ox,oz)'dan birim (dx,dz) yönüne uzanan mızrağın içinde mi.</summary>
        public static bool InLance(float ox, float oz, float dx, float dz, float length, float halfWidth, float px, float pz)
        {
            float rx = px - ox, rz = pz - oz;
            float along = rx * dx + rz * dz;
            if (along < 0f || along > length) return false;
            return Math.Abs(rx * dz - rz * dx) <= halfWidth;
        }
    }

    public static class SkillInfo
    {
        public const int MaxLevel = 6;
        /// <summary>Aynı anda taşınabilecek en çok silah.</summary>
        public const int MaxWeapons = 6;

        public static string Title(SkillId id) => id switch
        {
            SkillId.Kivilcim => "Kıvılcım Oku",
            SkillId.Bicak => "Dönen Bıçaklar",
            SkillId.Halka => "Şok Halkası",
            SkillId.Balta => "Savrulan Balta",
            SkillId.Hancer => "Hançer Yağmuru",
            SkillId.Alev => "Alev İzi",
            SkillId.Buz => "Buz Mızrağı",
            SkillId.Meteor => "Göktaşı",
            _ => "Yıldırım",
        };

        public static float Damage(SkillId id, int l) => id switch
        {
            SkillId.Kivilcim => SparkBoltStats.Damage(l),
            SkillId.Bicak => BladeStats.Damage(l),
            SkillId.Halka => ShockStats.Damage(l),
            SkillId.Balta => AxeStats.Damage(l),
            SkillId.Hancer => DaggerStats.Damage(l),
            SkillId.Alev => FlameStats.Damage(l),
            SkillId.Buz => FrostStats.Damage(l),
            SkillId.Meteor => MeteorStats.Damage(l),
            _ => LightningStats.Damage(l),
        };

        /// <summary>Adet (ok, kılıç, balta...) — halka için null.</summary>
        static string CountText(SkillId id, int l) => id switch
        {
            SkillId.Kivilcim => $"{SparkBoltStats.Count(l)} ok",
            SkillId.Bicak => $"{BladeStats.Count(l)} kılıç",
            SkillId.Balta => $"{AxeStats.Count(l)} balta",
            SkillId.Hancer => $"{DaggerStats.Count(l)} hançer",
            SkillId.Yildirim => $"{LightningStats.Strikes(l)} şimşek",
            SkillId.Buz => $"{FrostStats.Count(l)} mızrak",
            SkillId.Meteor => $"{MeteorStats.Count(l)} taş",
            _ => null,
        };

        /// <summary>Kartta gösterilen somut gelişme: "Hasar 20 → 26 · 1 → 2 balta".</summary>
        public static string UpgradeLine(SkillId id, int from, int to)
        {
            string s = $"Hasar {Damage(id, from):0} → {Damage(id, to):0}";
            string a = CountText(id, from), b = CountText(id, to);
            if (a != null && a != b) s += $"  ·  {a} → {b}";
            return s;
        }

        public static string Description(SkillId id) => id switch
        {
            SkillId.Kivilcim => "En yakın düşmanlara delip geçen ateş okları atar.",
            SkillId.Bicak => "Etrafında dönen kılıçlar; her seviye bir tane daha.",
            SkillId.Halka => "Genişleyen enerji dalgası; yakındakileri savurur.",
            SkillId.Balta => "Hedefe uçup geri dönen balta; iki yönde de keser.",
            SkillId.Hancer => "Düşmanlara kilitlenip peşlerinden giden hançerler.",
            SkillId.Alev => "Yürüdüğün yere yanan kor bırakır; üstündekiler yanar.",
            SkillId.Buz => "Sıradaki herkesi delen buz ışını; vurduklarını yavaşlatır.",
            SkillId.Meteor => "Düşman kümelerine gökten kor taşları düşer; alan hasarı verir.",
            _ => "Yakındaki düşmanlara gökten yıldırım düşürür.",
        };
    }
}
