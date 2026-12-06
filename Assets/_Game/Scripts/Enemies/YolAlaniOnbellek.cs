using System;
using System.Collections.Generic;
using System.Threading;

namespace KulSunagi
{
    /// <summary>
    /// Her haritanın yol alanını tek bir düşük öncelikli arka plan iş parçacığında, sırayla ve bir kez hesaplar.
    /// Harita geçişinde alan hazırsa beklemeden verilir; hazır değilse o harita sıranın başına alınır (ana iş parçacığı hiç beklemez).
    /// </summary>
    public sealed class YolAlaniOnbellek<T> where T : class
    {
        readonly Func<HaritaVerisi, T> uret;
        readonly Dictionary<HaritaVerisi, T> hazir = new Dictionary<HaritaVerisi, T>();
        readonly LinkedList<HaritaVerisi> sira = new LinkedList<HaritaVerisi>();
        readonly HashSet<HaritaVerisi> istendi = new HashSet<HaritaVerisi>();
        readonly object kilit = new object();
        Thread isci;

        public YolAlaniOnbellek(Func<HaritaVerisi, T> uret) => this.uret = uret;

        /// <summary>Haritanın hesabını sıraya koyar (öncelikliyse başa); zaten istendiyse yalnız önceliği yükselir.</summary>
        public void Baslat(HaritaVerisi h, bool oncelikli = false)
        {
            if (h == null) return;
            lock (kilit)
            {
                if (hazir.ContainsKey(h)) return;
                if (istendi.Add(h)) { if (oncelikli) sira.AddFirst(h); else sira.AddLast(h); }
                else if (oncelikli && sira.Remove(h)) sira.AddFirst(h);
                if (isci != null) return;
                isci = new Thread(Calis) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "YolAlani" };
                isci.Start();
            }
        }

        /// <summary>Hazırsa haritanın alanı, değilse null.</summary>
        public T Al(HaritaVerisi h)
        {
            if (h == null) return null;
            lock (kilit) return hazir.TryGetValue(h, out var a) ? a : null;
        }

        void Calis()
        {
            while (true)
            {
                HaritaVerisi h;
                lock (kilit)
                {
                    if (sira.Count == 0) { isci = null; return; }
                    h = sira.First.Value;
                    sira.RemoveFirst();
                }
                T a = null;
                try { a = uret(h); }
                catch (Exception e) { UnityEngine.Debug.LogException(e); }
                lock (kilit)
                {
                    if (a != null) hazir[h] = a;
                    else istendi.Remove(h);
                }
            }
        }
    }
}
