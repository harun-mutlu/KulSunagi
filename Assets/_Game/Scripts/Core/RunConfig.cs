using UnityEngine;

namespace KulSunagi
{
    /// <summary>Sahne kurucunun doldurduğu, koşunun kullandığı prefab ve malzemeler.</summary>
    [CreateAssetMenu(menuName = "Kül Sunağı/Koşu Ayarları")]
    public sealed class RunConfig : ScriptableObject
    {
        /// <summary>Zemin ve dış süsleme için yarım genişlik.</summary>
        public const float MapHalf = Zemin.HaritaYarisi;
        /// <summary>Oynanabilir dairesel alanın yarıçapı; kayalıklar bunun hemen dışında.</summary>
        public const float ArenaRadius = Zemin.OynanisYaricapi;

        public GameObject enemyPrefab;
        public GameObject elitePrefab;
        public GameObject bossPrefab;
        public GameObject roguePrefab;
        public GameObject magePrefab;
        public GameObject spiderPrefab;
        public GameObject spiderSmallPrefab;
        public GameObject bugPrefab;
        public GameObject scorpionPrefab;
        /// <summary>Kor Hortlağı (patlayan), Kalkanlı İskelet, Okçu İskelet.</summary>
        public GameObject exploderPrefab, shieldPrefab, archerPrefab;
        public GameObject dragonPrefab;
        public GameObject knightPrefab;
        /// <summary>Kül Tazısı (elit); yoksa Ruh Ayısı.</summary>
        public GameObject houndPrefab;
        /// <summary>Lav mobları, bölge eliteleri ve Magma Devi; boşsa PrefabFor yedeğe düşer.</summary>
        public GameObject magmaSlimePrefab, magmaSlimeSmallPrefab, emberSpiritPrefab, golemPrefab, korAkrebiPrefab, queenPrefab,
            trollPrefab, mushroomPrefab, stalkerPrefab, frozenKingPrefab, wraithPrefab, magmaGiantPrefab;
        /// <summary>Ateş ve Buz Elementali: lav eliti ve mezarlık ara bossu.</summary>
        public GameObject iceElementalPrefab, fireElementalPrefab;

        [Header("Arayüz")]
        public Font titleFont;
        public Font bodyFont;
        public Sprite cardFill, cardBorder, cardGlow, circleSoft, shineBand, pip;
        public Sprite[] skillIcons;
        public Sprite[] passiveIcons;
        public Sprite healIcon;
        public Sprite[] itemIcons;
        public Sprite[] boonIcons;
        public Sprite[] characterPortraits;

        [Header("Dünya")]
        public GameObject chestPrefab;
        public Mesh axeMesh;
        public Material[] axeMaterials;
        public Mesh daggerMesh;
        public Material[] daggerMaterials;
        /// <summary>Evrim Tüccarı modeli (Legacy animasyonlu) ve malzemesi.</summary>
        public GameObject tuccarModel;
        public Material tuccarMaterial;

        public Sprite SkillIcon(SkillId id) => skillIcons != null && (int)id < skillIcons.Length ? skillIcons[(int)id] : null;
        public Sprite PassiveIcon(PassiveId id) => passiveIcons != null && (int)id < passiveIcons.Length ? passiveIcons[(int)id] : null;
        public Sprite ItemIcon(ItemId id) => itemIcons != null && (int)id < itemIcons.Length ? itemIcons[(int)id] : null;
        public Sprite BoonIcon(BoonId id) => boonIcons != null && (int)id < boonIcons.Length ? boonIcons[(int)id] : null;
        public Sprite Portrait(CharacterId id) => characterPortraits != null && (int)id < characterPortraits.Length ? characterPortraits[(int)id] : null;

        public Mesh bladeMesh;
        public Material[] bladeMaterials;
        public Material bladeMaterial;
        public Mesh projectileMesh;
        public Material[] projectileMaterials;
        public Material trailMaterial;
        public Material enemyOrbMaterial;
        public Mesh gemMesh;
        public Material projectileMaterial;
        public Material gemMaterial;
        public Material gemBigMaterial;
        public Material effectMaterial;

        public GameObject PrefabFor(EnemyKind kind) => kind switch
        {
            EnemyKind.Minion => enemyPrefab,
            EnemyKind.Elite => elitePrefab,
            EnemyKind.Boss => bossPrefab,
            EnemyKind.Rogue => roguePrefab,
            EnemyKind.Mage => magePrefab,
            EnemyKind.Spider => spiderPrefab,
            EnemyKind.SpiderSmall => spiderSmallPrefab,
            EnemyKind.Scorpion => scorpionPrefab,
            EnemyKind.Exploder => exploderPrefab != null ? exploderPrefab : enemyPrefab,
            EnemyKind.ShieldBearer => shieldPrefab != null ? shieldPrefab : bossPrefab,
            EnemyKind.Archer => archerPrefab != null ? archerPrefab : roguePrefab,
            EnemyKind.Dragon => dragonPrefab != null ? dragonPrefab : bossPrefab,
            EnemyKind.Knight => knightPrefab != null ? knightPrefab : elitePrefab,
            EnemyKind.Hound => houndPrefab != null ? houndPrefab : elitePrefab,
            EnemyKind.MagmaSlime => Or(magmaSlimePrefab, enemyPrefab),
            EnemyKind.MagmaSlimeSmall => Or(magmaSlimeSmallPrefab, Or(magmaSlimePrefab, enemyPrefab)),
            EnemyKind.EmberSpirit => Or(emberSpiritPrefab, magePrefab),
            EnemyKind.ObsidianGolem => Or(golemPrefab, Or(shieldPrefab, bossPrefab)),
            EnemyKind.KorAkrebi => Or(korAkrebiPrefab, scorpionPrefab),
            EnemyKind.BlightQueen => Or(queenPrefab, elitePrefab),
            EnemyKind.ForestTroll => Or(trollPrefab, elitePrefab),
            EnemyKind.MushroomGiant => Or(mushroomPrefab, elitePrefab),
            EnemyKind.FrostStalker => Or(stalkerPrefab, elitePrefab),
            EnemyKind.FrozenKing => Or(frozenKingPrefab, elitePrefab),
            EnemyKind.ShroudWraith => Or(wraithPrefab, elitePrefab),
            EnemyKind.MagmaGiant => Or(magmaGiantPrefab, bossPrefab),
            EnemyKind.IceElemental => Or(iceElementalPrefab, Or(spiderPrefab, elitePrefab)),
            EnemyKind.FireElemental => Or(fireElementalPrefab, elitePrefab),

            _ => bugPrefab,
        };

        static GameObject Or(GameObject a, GameObject b) => a != null ? a : b;

        /// <summary>
        /// Küllü Orman görünüşleri (Harun 2026-12-06): iskelet ailesi Donmuş Mezarlık'ta kalır; ormanda doğan sıradanlar
        /// bu modelleri giyer. Davranış ve istatistik türünkiyle aynıdır. Boş olan tür ormanda da eski modelle gelir.
        /// </summary>
        [Header("Küllü Orman görünüşleri")]
        public GameObject ormanMinionPrefab, ormanRoguePrefab, ormanKnightPrefab, ormanShieldPrefab, ormanArcherPrefab, ormanMagePrefab, ormanBugPrefab;

        GameObject OrmanGorunusu(EnemyKind kind) => kind switch
        {
            EnemyKind.Minion => ormanMinionPrefab,
            EnemyKind.Rogue => ormanRoguePrefab,
            EnemyKind.Knight => ormanKnightPrefab,
            EnemyKind.ShieldBearer => ormanShieldPrefab,
            EnemyKind.Archer => ormanArcherPrefab,
            EnemyKind.Mage => ormanMagePrefab,
            EnemyKind.Bug => ormanBugPrefab,
            _ => null,
        };

        /// <summary>Türün bu bölgedeki görünüşü: 1 orman modeli, 0 türün kendi modeli (havuzlar buna göre ayrılır).</summary>
        public int Gorunus(EnemyKind kind, RegionId region) => region == RegionId.KulluOrman && OrmanGorunusu(kind) != null ? 1 : 0;

        public GameObject PrefabFor(EnemyKind kind, RegionId region) => Gorunus(kind, region) == 1 ? OrmanGorunusu(kind) : PrefabFor(kind);

        /// <summary>Noktayı oynanabilir dairenin içine çeker.</summary>
        public static Vector3 ClampToArena(Vector3 p, float margin = 1f)
        {
            var flat = new Vector2(p.x, p.z);
            float max = ArenaRadius - margin;
            if (flat.sqrMagnitude > max * max) flat = flat.normalized * max;
            return new Vector3(flat.x, p.y, flat.y);
        }
    }
}
