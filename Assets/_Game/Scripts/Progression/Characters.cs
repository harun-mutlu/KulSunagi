using System;

namespace KulSunagi
{
    /// <summary>Seçilebilir kahramanlar: her biri farklı silahla ve farklı bir güçle başlar.</summary>
    public enum CharacterId { Buyucu, Sovalye, Barbar, Haydut }

    public static class CharacterInfo
    {
        public static readonly CharacterId[] All = (CharacterId[])Enum.GetValues(typeof(CharacterId));

        public static string Name(CharacterId id) => id switch
        {
            CharacterId.Sovalye => "Şövalye",
            CharacterId.Barbar => "Barbar",
            CharacterId.Haydut => "Haydut",
            _ => "Büyücü",
        };

        public static string Role(CharacterId id) => id switch
        {
            CharacterId.Sovalye => "Dayanıklı savunmacı",
            CharacterId.Barbar => "Yakın dövüş ustası",
            CharacterId.Haydut => "Hızlı ve ölümcül",
            _ => "Uzak menzilli büyü",
        };

        public static SkillId StartSkill(CharacterId id) => id switch
        {
            CharacterId.Sovalye => SkillId.Bicak,
            CharacterId.Barbar => SkillId.Balta,
            CharacterId.Haydut => SkillId.Hancer,
            _ => SkillId.Kivilcim,
        };

        public static string Bonus(CharacterId id) => id switch
        {
            CharacterId.Sovalye => "+40 maks can\nAlınan hasar -%10",
            CharacterId.Barbar => "+%20 hasar\n+20 maks can",
            CharacterId.Haydut => "+%12 hareket hızı\n+%10 kritik şansı",
            _ => "+%12 silah alanı\n-%8 bekleme süresi",
        };

        /// <summary>Kahramanın başlangıç güçlerini istatistiklere uygular.</summary>
        public static void Apply(CharacterId id, PlayerStats s)
        {
            switch (id)
            {
                case CharacterId.Sovalye: s.AddMaxHealth(40f); s.AddArmor(0.10f); break;
                case CharacterId.Barbar: s.AddDamage(0.20f); s.AddMaxHealth(20f); break;
                case CharacterId.Haydut: s.AddMoveSpeed(0.12f); s.AddCrit(0.10f); break;
                default: s.AddArea(0.12f); s.AddCooldown(0.08f); break;
            }
        }
    }
}
