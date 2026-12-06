namespace KulSunagi
{
    /// <summary>
    /// Silah evrimleri: silah en üst seviyeye ulaşınca tek başına evrimleşebilir;
    /// seviye kartlarında bir kez "Evrim" kartı çıkar. Evrimleşen silah daha çok hasar verir ve kendine özgü bir güç kazanır.
    /// </summary>
    public static class EvolutionInfo
    {
        /// <summary>Evrimleşen silahın hasar çarpanı.</summary>
        public const float DamageMul = 1.5f;

        /// <summary>Eski eş pasif eşlemesi: evrim koşulu değil, yalnız test botu kart puanlarken kullanır.</summary>
        public static PassiveId Partner(SkillId id) => id switch
        {
            SkillId.Kivilcim => PassiveId.Keskinlik,
            SkillId.Bicak => PassiveId.Dayaniklilik,
            SkillId.Halka => PassiveId.Genislik,
            SkillId.Balta => PassiveId.Guc,
            SkillId.Hancer => PassiveId.Ceviklik,
            SkillId.Alev => PassiveId.Atilganlik,
            SkillId.Buz => PassiveId.Zirh,
            SkillId.Meteor => PassiveId.Yaylanma,
            SkillId.Kasirga => PassiveId.Miknatis,
            SkillId.Zincir => PassiveId.Talih,
            _ => PassiveId.SeriEl,
        };

        public static string Title(SkillId id) => id switch
        {
            SkillId.Kivilcim => "Cehennem Oku",
            SkillId.Bicak => "Kılıç Fırtınası",
            SkillId.Halka => "Deprem Dalgası",
            SkillId.Balta => "Kan Baltası",
            SkillId.Hancer => "Gölge Hançerleri",
            SkillId.Alev => "Cehennem Çemberi",
            SkillId.Buz => "Ebedi Kış",
            SkillId.Meteor => "Yıldız Yağmuru",
            SkillId.Kasirga => "Kül Hortumu",
            SkillId.Zincir => "Ejder Zinciri",
            _ => "Gök Gürültüsü",
        };

        public static string Description(SkillId id) => id switch
        {
            SkillId.Kivilcim => "+%50 hasar, +2 ok, oklar 5 düşman daha deler",
            SkillId.Bicak => "+%50 hasar, +3 kılıç",
            SkillId.Halka => "+%50 hasar, dalga neredeyse iki kat sık çıkar",
            SkillId.Balta => "+%50 hasar, +2 balta",
            SkillId.Hancer => "+%50 hasar, +3 hançer, 2 düşman daha deler",
            SkillId.Alev => "+%50 hasar, daha çok düşman tutuşur, ateş bir kez yanındakine sıçrar",
            SkillId.Buz => "+%50 hasar, +2 mızrak, her yöne açılır ve dondurur",
            SkillId.Meteor => "+%50 hasar, +3 göktaşı",
            SkillId.Kasirga => "+%50 hasar, +2 hortum",
            SkillId.Zincir => "+%50 hasar, +3 sekme",
            _ => "+%50 hasar, +3 şimşek",
        };

        /// <summary>Evrimin eklediği mermi / kılıç / şimşek sayısı.</summary>
        public static int CountBonus(SkillId id) => id switch
        {
            SkillId.Kivilcim => 2,
            SkillId.Bicak => 3,
            SkillId.Balta => 2,
            SkillId.Hancer => 3,
            SkillId.Yildirim => 3,
            SkillId.Buz => 2,
            SkillId.Meteor => 3,
            SkillId.Kasirga => 2,
            SkillId.Zincir => 3,
            _ => 0,
        };

        public static int PierceBonus(SkillId id) => id switch
        {
            SkillId.Kivilcim => 5,
            SkillId.Hancer => 2,
            _ => 0,
        };

        /// <summary>Bekleme süresi çarpanı.</summary>
        public static float CooldownMul(SkillId id) => id == SkillId.Halka ? 0.55f : 1f;

        /// <summary>Alan çarpanı (Cehennem Çemberi menzili genişler).</summary>
        public static float AreaMul(SkillId id) => id == SkillId.Alev ? 1.4f : 1f;

        public static bool CanEvolve(int skillLevel, bool evolved) => !evolved && skillLevel >= SkillInfo.MaxLevel;
    }
}
