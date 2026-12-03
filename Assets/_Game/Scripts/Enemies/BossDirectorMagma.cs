using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Magma Devi (büyük boss) ve Lav ara bossu olan zayıf hali: vuruş + lav birikintisi, ateş halkası, kor yağmuru.</summary>
    public sealed partial class BossDirector
    {
        /// <summary>Bir Magma Devi'nin saldırı durumu (büyük boss ve ara boss ayrı tutar).</summary>
        sealed class MagmaDurum
        {
            public int counter;
            public float cd = 2.5f, t = -1f, wait;
            public MagmaAttack attack;
            public bool animDone, struck;
            public Vector3 at;
            public readonly List<(Vector3 pos, float time, bool done)> rain = new List<(Vector3, float, bool)>();
            public int wavesLeft;
            public bool[] waveHit = new bool[2];
            public void Reset() { counter = 0; cd = 2.5f; t = -1f; wait = 0f; rain.Clear(); wavesLeft = 0; }
        }

        readonly MagmaDurum bossMagma = new MagmaDurum(), miniMagma = new MagmaDurum();
        /// <summary>Yer vuruşlarından kalan lav birikintileri.</summary>
        public readonly LavBirikintileri LavHavuzlari = new LavBirikintileri();
        readonly List<LineRenderer> poolLines = new List<LineRenderer>();
        const int PoolSegments = 40;
        float poolFx;
        Enemy fading;
        float fadeT;

        static readonly Color Lava = new Color(1f, 0.35f, 0.05f);

        /// <summary>Birikintileri ve sönmekte olan bossu bırakır (boss öldü, harita değişti, düşmanlar temizlendi).</summary>
        public void LavTemizle()
        {
            LavHavuzlari.Clear();
            foreach (var l in poolLines) if (l) l.enabled = false;
        }

        float MagmaBaseDamage(Enemy e, bool mini, RunManager run) => mini ? e.damage : SlamDamage * LateDamage(run.Elapsed);

        void MagmaTick(MagmaDurum s, Enemy e, bool mini, RunManager run, Effects fx, Vector3 player, float dt)
        {
            if (e == null || e.index < 0) return;
            var bp = Flat(e.transform.position);
            var pf = Flat(player);
            float dist = Vector3.Distance(pf, bp);
            bool enraged = MagmaDeviKurallari.Enraged(e.hp, e.maxHp);
            float baseDmg = MagmaBaseDamage(e, mini, run);

            if (s.t < 0f)
            {
                s.cd -= dt;
                if (s.cd > 0f) return;
                s.attack = MagmaDeviKurallari.Next(s.counter, mini);
                // Vuruş için yaklaşmak gerekir; oyuncu uzak durursa birkaç saniye sonra sıradakine geçer
                if (s.attack == MagmaAttack.Vurus && dist > MagmaDeviKurallari.SlamRange)
                {
                    s.wait += dt;
                    if (s.wait < 3f) return;
                    s.counter++;
                    s.attack = MagmaDeviKurallari.Next(s.counter, mini);
                }
                s.wait = 0f;
                s.counter++;
                s.t = 0f;
                s.animDone = s.struck = false;
                e.transform.rotation = Quaternion.LookRotation(dist > 0.1f ? (pf - bp) : Flat(e.transform.forward), Vector3.up);
                switch (s.attack)
                {
                    case MagmaAttack.Vurus:
                        s.at = bp;
                        e.stun = MagmaDeviKurallari.SlamWarn + 0.5f;
                        DangerZones.Mark(bp, MagmaDeviKurallari.SlamRadius, MagmaDeviKurallari.SlamWarn);
                        if (fx) fx.Warn(bp, MagmaDeviKurallari.SlamRadius, Red, MagmaDeviKurallari.SlamWarn);
                        GameAudio.Play("boss_warning", 0.45f, 0.05f, 0.4f, 0.75f);
                        break;
                    case MagmaAttack.Halka:
                        s.at = bp;
                        e.stun = MagmaDeviKurallari.RingWindup + 0.8f;
                        e.PlayTrigger("Halka");
                        s.animDone = true;
                        if (fx) fx.Warn(bp, MagmaDeviKurallari.RingStart + 0.5f, Fire, MagmaDeviKurallari.RingWindup);
                        GameAudio.Play("boss_warning", 0.4f, 0.05f, 0.4f, 0.65f);
                        break;
                    case MagmaAttack.Yagmur:
                        e.stun = 1.2f;
                        e.PlayTrigger("Cagir");
                        s.animDone = true;
                        s.rain.Clear();
                        s.wavesLeft = MagmaDeviKurallari.RainWaves(enraged) - 1;
                        s.waveHit[0] = s.waveHit[1] = false;
                        RainWave(s, pf, 0f, fx);
                        GameAudio.Play("boss_warning", 0.45f, 0.05f, 0.5f, 1.3f);
                        break;
                }
                return;
            }

            s.t += dt;
            switch (s.attack)
            {
                case MagmaAttack.Vurus:
                    if (!s.animDone && s.t >= MagmaDeviKurallari.SlamWarn - MagmaDeviKurallari.SlamAnimHit)
                    {
                        s.animDone = true;
                        e.PlayTrigger("Vurus");
                    }
                    if (s.t < MagmaDeviKurallari.SlamWarn) break;
                    if (Vector3.Distance(pf, s.at) < MagmaDeviKurallari.SlamRadius) run.DamagePlayer(baseDmg * MagmaDeviKurallari.SlamDamageMul);
                    LavHavuzlari.Add(s.at);
                    FollowCamera.Shake(0.5f);
                    GameAudio.Play("boss_slam", 0.95f, 0.06f, 0.3f, 0.8f);
                    if (fx)
                    {
                        fx.Ring(s.at + Vector3.up * 0.15f, MagmaDeviKurallari.SlamRadius + 1f, Fire, 0.45f, 1f);
                        fx.SparkCircle(s.at + Vector3.up * 0.4f, MagmaDeviKurallari.PoolRadius, FireHot, 34);
                        fx.Burst(s.at + Vector3.up * 0.3f, FireDark, 26);
                        fx.LightFlash(s.at + Vector3.up * 2f, Fire, 9f, 13f, 0.35f);
                    }
                    MagmaEnd(s, enraged);
                    break;

                case MagmaAttack.Halka:
                    if (s.t < MagmaDeviKurallari.RingWindup) break;
                    Shockwaves.Spawn(s.at, MagmaDeviKurallari.RingStart, baseDmg * MagmaDeviKurallari.RingDamageMul);
                    FollowCamera.Shake(0.35f);
                    GameAudio.Play("boss_slam", 0.7f, 0.06f, 0.3f, 1.05f);
                    if (fx)
                    {
                        fx.SparkCircle(s.at + Vector3.up * 0.5f, MagmaDeviKurallari.RingStart, Fire, 36);
                        fx.LightFlash(s.at + Vector3.up * 2.5f, Fire, 8f, 12f, 0.3f);
                    }
                    MagmaEnd(s, enraged);
                    break;

                case MagmaAttack.Yagmur:
                    if (s.wavesLeft > 0 && s.t >= MagmaDeviKurallari.RainWaveGap * (MagmaDeviKurallari.RainWaves(true) - s.wavesLeft))
                    {
                        s.wavesLeft--;
                        RainWave(s, pf, s.t, fx);
                    }
                    bool all = true;
                    for (int i = 0; i < s.rain.Count; i++)
                    {
                        var r = s.rain[i];
                        if (r.done) continue;
                        if (s.t < r.time) { all = false; continue; }
                        s.rain[i] = (r.pos, r.time, true);
                        int wave = i / MagmaDeviKurallari.RainCount;
                        if (!s.waveHit[wave] && Vector3.Distance(pf, r.pos) < MagmaDeviKurallari.RainRadius)
                        {
                            s.waveHit[wave] = true;
                            run.DamagePlayer(baseDmg * MagmaDeviKurallari.RainDamageMul);
                        }
                        if (fx)
                        {
                            var g = Zemin.Yere(r.pos, 0.3f);
                            fx.Burst(g, FireDark, 10);
                            fx.SparkCircle(g, MagmaDeviKurallari.RainRadius * 0.7f, Fire, 12);
                            fx.Ring(Zemin.Yere(r.pos, 0.15f), MagmaDeviKurallari.RainRadius + 0.5f, FireHot, 0.3f, 0.5f);
                        }
                        if (i % 4 == 0) GameAudio.Play("boss_slam", 0.45f, 0.1f, 0.2f, 1.25f);
                        FollowCamera.Shake(0.12f);
                    }
                    if (all && s.wavesLeft <= 0) MagmaEnd(s, enraged);
                    break;
            }
        }

        void RainWave(MagmaDurum s, Vector3 pf, float start, Effects fx)
        {
            float angle = Random.value * Mathf.PI * 2f;
            for (int k = 0; k < MagmaDeviKurallari.RainCount; k++)
            {
                var p = RunConfig.ClampToArena(MagmaDeviKurallari.RainPoint(pf, k, angle), 1.5f);
                float delay = EnemyRules.KorYagmuru.DelayOf(k);
                s.rain.Add((p, start + delay, false));
                DangerZones.Mark(p, MagmaDeviKurallari.RainRadius, delay);
                if (fx) fx.Warn(Zemin.Yere(p), MagmaDeviKurallari.RainRadius, Fire, delay);
            }
        }

        static void MagmaEnd(MagmaDurum s, bool enraged)
        {
            s.t = -1f;
            s.cd = MagmaDeviKurallari.Cooldown(enraged);
        }

        /// <summary>Birikintileri yaşlandırır, içinde duran oyuncuyu yakar, çizer; ölen Magma Devi'nin ışımasını söndürür.</summary>
        void UpdateMagma(RunManager run, Effects fx, Vector3 player, float dt)
        {
            if (fading != null)
            {
                fadeT += dt;
                fading.FadeEmission(1f - fadeT);
                if (fadeT >= 1f || fading.index >= 0 && !fading.gameObject.activeInHierarchy) fading = null;
            }

            if (LavHavuzlari.Count == 0 && poolLines.Count == 0) return;
            bool low = run.Player.HeightAboveGround < 0.6f;
            if (LavHavuzlari.Tick(dt, low ? player : new Vector3(1e6f, 0f, 0f)))
            {
                var src = Boss != null && Boss.kind == EnemyKind.MagmaGiant ? Boss : Mini;
                float dmg = (src != null ? MagmaBaseDamage(src, src == Mini, run) : SlamDamage) * MagmaDeviKurallari.PoolTickDamageMul;
                run.DamagePlayer(dmg);
            }

            var list = LavHavuzlari.Active;
            while (poolLines.Count < MagmaDeviKurallari.MaxPools) poolLines.Add(FlatLine("LavBirikintisi", PoolSegments, true));
            poolFx -= dt;
            bool puff = poolFx <= 0f;
            if (puff) poolFx = 0.2f;
            for (int i = 0; i < poolLines.Count; i++)
            {
                var line = poolLines[i];
                if (i >= list.Count) { line.enabled = false; continue; }
                var b = list[i];
                float life = 1f - b.age / MagmaDeviKurallari.PoolLife;
                float grow = Mathf.Clamp01(b.age / 0.35f);
                float r = MagmaDeviKurallari.PoolRadius * (0.55f + 0.45f * grow);
                for (int s = 0; s < PoolSegments; s++)
                {
                    float a = s / (float)PoolSegments * Mathf.PI * 2f;
                    float wob = 1f + 0.06f * Mathf.Sin(a * 5f + b.age * 2.3f);
                    line.SetPosition(s, Zemin.Yere(b.pos + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * wob, 0.1f));
                }
                float pulse = 0.75f + 0.25f * Mathf.Sin(b.age * 6f);
                var c = Color.Lerp(FireDark, Lava, Mathf.Min(1f, life * 1.6f)) * pulse;
                c.a = 1f;
                line.startColor = line.endColor = c;
                line.widthMultiplier = 0.55f;
                line.enabled = true;
                if (puff && fx)
                {
                    var off = Random.insideUnitCircle * r * 0.8f;
                    fx.Burst(Zemin.Yere(b.pos + new Vector3(off.x, 0f, off.y), 0.2f), i % 2 == 0 ? Lava : FireHot, 2);
                }
            }
        }

        /// <summary>Magma Devi öldü: çatlakların ışıması 1 sn'de söner, kor saçılır.</summary>
        void MagmaDeath(Enemy e, Effects fx)
        {
            fading = e;
            fadeT = 0f;
            LavTemizle();
            if (fx)
            {
                var p = e.transform.position;
                fx.SparkCircle(p + Vector3.up * 0.6f, 3.5f, Fire, 50);
                fx.SparkCircle(p + Vector3.up * 1.6f, 2f, FireHot, 30);
            }
        }
    }
}
