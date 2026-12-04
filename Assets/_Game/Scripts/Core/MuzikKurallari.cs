namespace KulSunagi
{
    /// <summary>
    /// Hangi anda hangi parça çalar (Harun'un seçimi): açılış → menu, savaş → savas/savas2/savas3 sırayla,
    /// Kan Ayı → gokkizar, Kemik Lordu ve diğer büyük bosslar → lord, Kül Ejderhası → ejderha,
    /// zafer → zafer, ölüm → olum. Ara bosslarda savaş müziği sürer.
    /// </summary>
    public static class MuzikKurallari
    {
        public static readonly string[] Savas = { "savas", "savas2", "savas3" };
        /// <summary>Savaş parçası bitmeden bu kadar önce sıradakine geçilir (yumuşak geçiş).</summary>
        public const float BattleOverlap = 2f;

        public static string Track(bool started, bool over, bool won, bool bigBoss, bool dragon, bool bloodMoon, int battle)
        {
            if (!started) return "menu";
            if (over) return won ? "zafer" : "olum";
            if (bigBoss) return dragon ? "ejderha" : "lord";
            if (bloodMoon) return "gokkizar";
            return Savas[((battle % Savas.Length) + Savas.Length) % Savas.Length];
        }

        public static bool IsBattle(string track) => System.Array.IndexOf(Savas, track) >= 0;

        /// <summary>Savaş parçaları döngüye girmez; bitmesine az kalınca sıradakine geçilir. Diğerleri döner.</summary>
        public static bool ShouldAdvance(string track, float time, float length) =>
            IsBattle(track) && length > 0f && time >= length - BattleOverlap;
    }
}
