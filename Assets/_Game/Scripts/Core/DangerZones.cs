using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Önceden işaretlenen tehlikeler (lav, boss vuruşları, akrep kuyruğu, patlayan hortlak, şövalye hücumu).
    /// Oyun mantığını etkilemez; Oto Oyuncu (bot) kaçmak için okur.
    /// </summary>
    /// <summary>Yerde beliren hasar işaretlerinin ortak kuralı: patlamadan önce kaçmaya yetecek kadar uyarı.</summary>
    public static class UyariKurallari
    {
        /// <summary>En kısa uyarı süresi (sn). Eskiden 1.0-1.15 sn'ydi; koşarken kaçmak neredeyse imkânsızdı.</summary>
        public const float EnAz = 1.6f;
    }

    public static class DangerZones
    {
        public struct Zone
        {
            public Vector3 pos;
            public float radius, until, born;
        }

        static readonly List<Zone> zones = new List<Zone>();

        /// <summary>Bu yarıçapta, bu kadar (oyun) saniyesi sürecek bir tehlike işaretle.</summary>
        public static void Mark(Vector3 pos, float radius, float duration)
        {
            pos.y = 0f;
            zones.Add(new Zone { pos = pos, radius = radius, until = Time.time + duration + 0.15f, born = Time.time });
        }

        /// <summary>Süresi dolanları atıp kalanları verir.</summary>
        public static List<Zone> Active()
        {
            float now = Time.time;
            for (int i = zones.Count - 1; i >= 0; i--)
                if (zones[i].until < now) zones.RemoveAt(i);
            return zones;
        }

        public static void Clear() => zones.Clear();
    }
}
