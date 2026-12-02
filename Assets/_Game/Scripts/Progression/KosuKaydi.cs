using System;
using System.Collections.Generic;

namespace KulSunagi
{
    /// <summary>
    /// Bir koşu boyunca silah, pasif ve eşya başına tutulan kayıt: kaç kez alındı, ilk ne zaman alındı, silah kaç düşman öldürdü.
    /// Tab ekranındaki ayrıntı kutusu buradan okur.
    /// </summary>
    public sealed class KosuKaydi
    {
        static readonly int SilahSayisi = Enum.GetValues(typeof(SkillId)).Length;
        static readonly int PasifSayisi = Enum.GetValues(typeof(PassiveId)).Length;

        readonly int[] silahOldurme = new int[SilahSayisi];
        readonly int[] silahAlinma = new int[SilahSayisi];
        readonly float[] silahIlk = new float[SilahSayisi];
        readonly int[] pasifAlinma = new int[PasifSayisi];
        readonly float[] pasifIlk = new float[PasifSayisi];
        readonly Dictionary<ItemId, float> esyaIlk = new Dictionary<ItemId, float>();

        public KosuKaydi() => Sifirla();

        public void Sifirla()
        {
            Array.Clear(silahOldurme, 0, SilahSayisi);
            Array.Clear(silahAlinma, 0, SilahSayisi);
            Array.Clear(pasifAlinma, 0, PasifSayisi);
            for (int i = 0; i < SilahSayisi; i++) silahIlk[i] = -1f;
            for (int i = 0; i < PasifSayisi; i++) pasifIlk[i] = -1f;
            esyaIlk.Clear();
        }

        public void Oldurdu(SkillId id) => silahOldurme[(int)id]++;
        public int KillsOf(SkillId id) => silahOldurme[(int)id];

        public void Aldi(SkillId id, float t) { if (silahAlinma[(int)id]++ == 0) silahIlk[(int)id] = t; }
        public void Aldi(PassiveId id, float t) { if (pasifAlinma[(int)id]++ == 0) pasifIlk[(int)id] = t; }
        public void Aldi(ItemId id, float t) { if (!esyaIlk.ContainsKey(id)) esyaIlk[id] = t; }

        public int Alinma(SkillId id) => silahAlinma[(int)id];
        public int Alinma(PassiveId id) => pasifAlinma[(int)id];

        /// <summary>İlk alındığı saniye; alınmadıysa -1.</summary>
        public float Since(SkillId id) => silahIlk[(int)id];
        public float Since(PassiveId id) => pasifIlk[(int)id];
        public float Since(ItemId id) => esyaIlk.TryGetValue(id, out var t) ? t : -1f;

        /// <summary>Elde edildiğinden beri saniyelik hasar (ilk saniyede şişmesin diye en az 1 sn'ye bölünür).</summary>
        public static float Dps(float damage, float now, float since) => since < 0f ? 0f : damage / Math.Max(1f, now - since);
    }
}
