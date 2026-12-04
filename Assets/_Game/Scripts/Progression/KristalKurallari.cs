namespace KulSunagi
{
    public enum KristalTuru { Kucuk, Buyuk, Kume }

    /// <summary>
    /// Kristal türleri ve birleşme: haritada çok kristal birikince yeni düşen küçük kristal yakındaki küçük kristale/kümeye katılır,
    /// tek bir "küme" (birkaç parçalı kristal) olur. Büyük kristaller hiç birleşmez.
    /// </summary>
    public static class KristalKurallari
    {
        public const int BuyukDeger = 4;
        /// <summary>Haritada bu kadar kristal varken birleşme başlar.</summary>
        public const int BirlesmeEsigi = 120;
        public const float BirlesmeYaricapi = 2.5f;

        public static KristalTuru Tur(int value) => value >= BuyukDeger ? KristalTuru.Buyuk : KristalTuru.Kucuk;

        public static bool Birlesebilir(int liveCount, KristalTuru yeni, KristalTuru hedef, bool hedefUcuyor, float mesafe) =>
            liveCount >= BirlesmeEsigi && yeni == KristalTuru.Kucuk && hedef != KristalTuru.Buyuk && !hedefUcuyor && mesafe <= BirlesmeYaricapi;
    }
}
