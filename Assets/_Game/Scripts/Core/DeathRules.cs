namespace KulSunagi
{
    public enum DeathOutcome { Prompt, AutoRevive, End }

    /// <summary>Oyuncu düşünce ne olur: dirilme hakkı varsa ekranda oyuncuya sorulur (test botu soramaz, eskisi gibi dirilir).</summary>
    public static class DeathRules
    {
        public static DeathOutcome Outcome(int revivesLeft, bool botPlaying)
            => revivesLeft <= 0 ? DeathOutcome.End : botPlaying ? DeathOutcome.AutoRevive : DeathOutcome.Prompt;

        public static string ReviveLabel(int revivesLeft) => $"Diril  (kalan hak: {revivesLeft})";
    }
}
