using System;

namespace KulSunagi
{
    public enum SkillId { Kivilcim, Bicak, Halka, Yildirim, Balta, Hancer, Alev, Buz, Meteor, Kasirga, Zincir }

    /// <summary>Kül Kasırgası: düşmanlara doğru sürüklenen, çevresini içine çekip öğüten hortumlar.</summary>
    public static class TornadoStats
    {
        public const float Range = 12f;
        public const float Duration = 4f;
        public const float Speed = 4.5f;
        /// <summary>Hedefe dönme hızı (radyan/sn): keskin dönmez, sürüklenir.</summary>
        public const float TurnRate = 1.6f;
        public const float Tick = 0.4f;
        public const float Pull = 5f;
        /// <summary>Hasar yarıçapının bu katı içindekiler çekilir.</summary>
        public const float PullRange = 1.8f;
        public static int Count(int level) => 1 + level / 3;
        public static float Damage(int level) => 6f + 2.5f * level;
        public static float Radius(int level, float areaMul) => (1.6f + 0.1f * level) * areaMul;
        public static float Cooldown(int level, float cooldownMul) => System.Math.Max(2.5f, 5f - 0.35f * level) * cooldownMul;
    }

    /// <summary>Kor Zinciri: en yakın düşmana çarpıp sıradakilere seken ateş zinciri; her sekmede biraz zayıflar.</summary>
    public static class ChainStats
    {
        public const float Range = 11f;
        /// <summary>Bir düşmandan diğerine sekebileceği en uzak mesafe.</summary>
        public const float HopRange = 5f;
        /// <summary>Bir atışta çıkan zincir sayısı: 1, 3. seviyede 2, 6. seviyede 3 (2026-12-07 bot dengesi: tek zincir sürüde yetişemiyordu).</summary>
        public static int Zincirler(int level) => 1 + level / 3;
        public static int Hops(int level) => 4 + 2 * level; // 2026-12-06 bot dengesi: tek zincir sürüde az kesiyordu, daha uzun seker
        public static float Damage(int level) => (14f + 5f * level) * 2.6f; // 2026-12-06 bot dengesi: sürüde neredeyse hiç öldürmüyordu
        /// <summary>h'inci sekmenin (0 = ilk vuruş) hasar çarpanı.</summary>
        public static float Falloff(int hop) => System.Math.Max(0.6f, 1f - 0.07f * hop);
        public static float Cooldown(int level, float cooldownMul) => System.Math.Max(0.7f, 1.6f - 0.15f * level) * cooldownMul;
    }

    /// <summary>Göktaşı: düşman kümelerine gökten düşen, yere değdiği yerde alan hasarı veren kor taşları.</summary>
    public static class MeteorStats
    {
        public const float Range = 15f;
        /// <summary>Gökten yere düşme süresi; bu sürede yerde hedef halkası görünür.</summary>
        public const float FallTime = 0.55f;
        public const float FallHeight = 16f, FallBack = 5f;

        /// <summary>Taşın düşmeye başladığı yer: hedefin üstünde, kameranın arkasından (kamera nereye dönerse dönsün gökten iner gibi görünür).</summary>
        public static UnityEngine.Vector3 FallOrigin(UnityEngine.Vector3 target, UnityEngine.Vector3 cameraForward, float side)
        {
            var f = new UnityEngine.Vector3(cameraForward.x, 0f, cameraForward.z);
            f = f.sqrMagnitude < 1e-6f ? UnityEngine.Vector3.forward : f.normalized;
            var right = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, f);
            return target + right * side + UnityEngine.Vector3.up * FallHeight - f * FallBack;
        }

        public static int Count(int level) => 1 + (level - 1) / 2;
        public static float Damage(int level) => (30f + 12f * level) * 0.85f; // 2026-12-06 bot dengesi: kalabalıkta en güçlülerdendi
        public static float Radius(int level, float areaMul) => (2.2f + 0.15f * level) * areaMul;
        public static float Cooldown(int level, float cooldownMul) => System.Math.Max(1.8f, 3.4f - 0.25f * level) * cooldownMul;
    }

    /// <summary>Savrulan Balta: dışarı fırlayıp dönerek geri gelen baltalar; gidişte ve dönüşte keser.</summary>
    public static class AxeStats
    {
        public const float Speed = 15f;
        public static int Count(int level) => 1 + (level - 1) / 2;
        public static float Damage(int level) => (16f + 7.5f * level) * 0.68f; // 2026-12-06 bot dengesi: sürüde en çok öldüren
        public static float Cooldown(int level, float cooldownMul) => Math.Max(1.1f, 2.6f - 0.2f * level) * cooldownMul;
        public static float Range(int level) => 8.5f + 0.6f * level;
        public static float HitRadius(float areaMul) => 1.1f * areaMul;
    }

    /// <summary>Hançer Yağmuru: baktığın yöne yelpaze halinde hançer fırlatır.</summary>
    public static class DaggerStats
    {
        public const float Speed = 27f;
        public const float Lifetime = 1.4f; // 2026-12-07 bot dengesi: sürünün içinden geçsin
        /// <summary>Hedef arama menzili.</summary>
        public const float Range = 17f;
        public const float RetargetRange = 9f;
        /// <summary>Dönüş hızı (radyan/sn).</summary>
        public const float TurnRate = 14f;
        public static int Count(int level) => 2 + level / 3; // 2026-12-06 bot dengesi: az ama güçlü hançer; 8 hançer bossta 4 kat vuruyordu
        public static float Damage(int level) => (6f + 3f * level) * 1.6f; // 2026-12-06 bot dengesi: 10. dakika düşmanını tek hançerde düşürsün
        public static float Cooldown(int level, float cooldownMul) => Math.Max(0.8f, 1.3f - 0.08f * level) * cooldownMul;
        public static int Pierce(int level) => 4 + level; // 2026-12-07 bot dengesi: bossa tek vurur, sürüyü deler
    }

    /// <summary>Dönen Bıçaklar: etrafında dönen hançerler.</summary>
    public static class BladeStats
    {
        public const float HitInterval = 0.45f;
        public static int Count(int level) => level + 1;
        public static float Radius(int level, float areaMul) => (3.0f + 0.25f * level) * areaMul;
        public static float Damage(int level) => (7f + 4.5f * level) * 0.8f; // 2026-12-03 denge: %20 zayıf
        public static float AngularSpeed(int level) => 2.6f + 0.25f * level;
    }

    /// <summary>Şok Halkası: aralıklarla genişleyen enerji dalgası.</summary>
    public static class ShockStats
    {
        public const float Knockback = 7f;
        public static float Cooldown(int level, float cooldownMul) => Math.Max(1.2f, 3.0f - 0.25f * level) * cooldownMul;
        public static float Radius(int level, float areaMul) => (5f + 0.8f * level) * areaMul;
        public static float Damage(int level) => (10f + 6f * level) * 0.8f; // 2026-12-03 denge: %20 zayıf
    }

    /// <summary>Yıldırım: menzildeki rastgele düşmanlara düşer.</summary>
    public static class LightningStats
    {
        public const float Range = 20f;
        public static float Cooldown(int level, float cooldownMul) => Math.Max(0.95f, 2.2f - 0.2f * level) * cooldownMul;
        public static int Strikes(int level) => level;
        public static float Damage(int level) => (20f + 7.5f * level) * 0.72f; // 2026-12-06 bot dengesi: sürüde çok güçlü
        public static float Radius(float areaMul) => 2.0f * areaMul;
    }

    /// <summary>
    /// Alev Çemberi (Harun 2026-12-06): oyuncunun çevresinde dönen küçük alev halkası; her saniye yakındaki birkaç düşmanı
    /// tutuşturur, yanan düşman birkaç saniye yanar. Evrimde (Cehennem Çemberi) daha çok düşman tutuşur ve halkanın yaktığı
    /// her düşmandan ateş bir kez yanındakine sıçrar.
    /// </summary>
    public static class FlameStats
    {
        public const float TickInterval = 0.5f;
        public const float TutusmaAraligi = 1f;
        public const float SekmeMenzili = 4f;
        /// <summary>Tutuşmadan ilk yanma vuruşuna kadar geçen süre (sn): düşman ölmeden önce yandığı görülür.</summary>
        public const float IlkVurus = 0.3f;
        /// <summary>Bir yanma vuruşunun hasarı (her yarım saniyede).</summary>
        public static float Damage(int level) => (4f + 2.5f * level) * 2f; // 2026-12-06 bot dengesi
        /// <summary>Yanma süresi (sn).</summary>
        public static float Duration(int level) => 2.6f + 0.3f * level;
        /// <summary>Halkanın tutuşturabildiği uzaklık (m).</summary>
        public static float Menzil(int level, float areaMul) => (6.5f + 0.5f * level) * areaMul;
        /// <summary>Dönen alev halkasının görünen yarıçapı (m): çok küçük.</summary>
        public static float HalkaYaricapi(float areaMul) => 1.1f * Math.Min(areaMul, 1.3f);
        /// <summary>Bir saniyede tutuşturulan düşman: 3, 5, 7, 9, 11, 15; evrimde +6 (2026-12-07 bot dengesi).</summary>
        public static int TutusmaSayisi(int level, bool evrimli) => (level >= 6 ? 15 : 1 + 2 * level) + (evrimli ? 6 : 0);
        /// <summary>Ateş yalnız evrimde ve yalnız halkanın doğrudan yaktığı düşmandan sıçrar (tek sekme).</summary>
        public static bool Sekebilir(bool evrimli, bool sekmedenYandi) => evrimli && !sekmedenYandi;
    }

    /// <summary>Buz Mızrağı: en yakın düşmana doğru delip geçen buz ışını; vurduklarını yavaşlatır.</summary>
    public static class FrostStats
    {
        public const float Range = 16f;
        public static int Count(int level) => 1 + (level - 1) / 2;
        public static float Damage(int level) => (16f + 9f * level) * 1.35f; // 2026-12-06 bot dengesi: sürüde ve bossta zayıftı
        public static float Cooldown(int level, float cooldownMul) => Math.Max(0.9f, 2.1f - 0.18f * level) * cooldownMul;
        public static float Length(int level) => 13f + 0.8f * level;
        public static float HalfWidth(float areaMul) => 0.55f * areaMul;
        public static float SlowTime(int level) => 1.6f + 0.15f * level;

        /// <summary>Ebedi Kış: i. mızrağın yönü. İlki hedefe, kalanlar oyuncunun çevresine eşit aralıkla (yıldız).</summary>
        public static UnityEngine.Vector3 YildizYonu(UnityEngine.Vector3 ilk, int i, int sayi)
        {
            ilk.y = 0f;
            ilk = ilk.sqrMagnitude > 0.0001f ? ilk.normalized : UnityEngine.Vector3.forward;
            return UnityEngine.Quaternion.Euler(0f, 360f * i / Math.Max(1, sayi), 0f) * ilk;
        }

        /// <summary>Ebedi Kış dondurması: sıradan düşman 1 sn durur; elit, şampiyon ve boss yalnız yavaşlar.</summary>
        public static float DonmaSuresi(EnemyKind kind, bool champion, bool evrimli) =>
            evrimli && !EnemyRules.IsBigGame(kind, champion) ? 1f : 0f;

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
        public static string Title(SkillId id) => id switch
        {
            SkillId.Kivilcim => "Kıvılcım Oku",
            SkillId.Bicak => "Dönen Bıçaklar",
            SkillId.Halka => "Şok Halkası",
            SkillId.Balta => "Savrulan Balta",
            SkillId.Hancer => "Hançer Yağmuru",
            SkillId.Alev => "Alev Çemberi",
            SkillId.Buz => "Buz Mızrağı",
            SkillId.Meteor => "Göktaşı",
            SkillId.Kasirga => "Kül Kasırgası",
            SkillId.Zincir => "Kor Zinciri",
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
            SkillId.Kasirga => TornadoStats.Damage(l),
            SkillId.Zincir => ChainStats.Damage(l),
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
            SkillId.Kasirga => $"{TornadoStats.Count(l)} hortum",
            SkillId.Zincir => $"{ChainStats.Hops(l)} sekme",
            _ => null,
        };

        /// <summary>Kartta gösterilen somut gelişme: "Hasar 20 → 26 · 1 → 2 balta".</summary>
        public static string UpgradeLine(SkillId id, int from, int to)
        {
            string s = $"Hasar {Damage(id, from):0} → {Damage(id, to):0}";
            string a = CountText(id, from), b = CountText(id, to);
            if (a != null && a != b) s += $", {a} → {b}";
            return s;
        }

        public static string Description(SkillId id) => id switch
        {
            SkillId.Kivilcim => "En yakın düşmanlara delip geçen ateş okları atar.",
            SkillId.Bicak => "Etrafında kılıçlar döner. Her seviyede bir tane daha eklenir.",
            SkillId.Halka => "Genişleyen bir dalga yakındaki düşmanları geri savurur.",
            SkillId.Balta => "Hedefe uçup geri dönen balta. Gidişte de dönüşte de keser.",
            SkillId.Hancer => "Hançerler bir düşmana kilitlenir ve peşini bırakmaz.",
            SkillId.Alev => "Etrafında dönen küçük alev halkası yakındaki düşmanları tutuşturur.",
            SkillId.Buz => "Önündeki herkesi delip geçen buz mızrağı. Vurduğunu yavaşlatır.",
            SkillId.Meteor => "Kalabalık düşman gruplarının üstüne gökten kor taşları yağar.",
            SkillId.Kasirga => "Kül hortumları düşmanlara doğru ilerler, yakındakileri içine çekip öğütür.",
            SkillId.Zincir => "Kor zinciri düşmandan düşmana sekip her birini yakar.",
            _ => "Yakındaki düşmanlara gökten yıldırım düşürür.",
        };
    }
}
