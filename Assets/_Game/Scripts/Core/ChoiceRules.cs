namespace KulSunagi
{
    /// <summary>Seviye kartlarında Ele / Yeniden Seç düğmelerinin kuralları.</summary>
    public static class ChoiceRules
    {
        public static string RightsNote(int banishes, int rerolls) => $"Eleme hakkı: {banishes}     Yeniden seçme: {rerolls}";

        /// <summary>İlgili Kül geliştirmesi hiç alınmamışsa düğme görünmez.</summary>
        public static bool ShowButtons(int owned) => owned > 0;

        /// <summary>Yalnız seviye atlama kartlarında ve hak kaldıysa tıklanır (yoksa sönük).</summary>
        public static bool Usable(ChoiceSource source, int left) => source == ChoiceSource.LevelUp && left > 0;
    }
}
