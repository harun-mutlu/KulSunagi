﻿using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Alev Çemberi (Harun 2026-12-06): oyuncunun çevresinde dönen küçük bir alev halkası. Her saniye menzildeki en yakın,
    /// henüz yanmayan birkaç düşmanı tutuşturur; yanan düşman yarım saniyede bir hasar alır ve üstünde küçük bir alev
    /// yanar. Evrimde (Cehennem Çemberi) daha çok düşman tutuşur ve halkanın yaktığı her düşmandan ateş bir kez
    /// yanındaki düşmana sıçrar. Yerde iz yok: 4+ silahta ekran sade kalsın.
    /// </summary>
    public sealed class FlameTrailSkill : MonoBehaviour
    {
        static readonly Color Core = new Color(1f, 0.62f, 0.15f);
        /// <summary>Halkadaki alev dili sayısı ve dönüş hızı (derece/sn).</summary>
        const int HalkaDili = 7;
        const float DonusHizi = 150f;
        /// <summary>Halka dillerinin saniyedeki çıkışı (dil başına).</summary>
        const float DilOrani = 7f;

        sealed class Yanma
        {
            public float kalan, tik, hasar;
            public bool sekti;
        }

        readonly Dictionary<Enemy, Yanma> yananlar = new Dictionary<Enemy, Yanma>();
        readonly Stack<Yanma> havuz = new Stack<Yanma>();
        readonly List<Enemy> silinecek = new List<Enemy>(32);
        readonly List<KeyValuePair<Enemy, float>> vurulacak = new List<KeyValuePair<Enemy, float>>(64);
        readonly List<Enemy> adaylar = new List<Enemy>(64);
        readonly List<KeyValuePair<Enemy, Yanma>> sekenler = new List<KeyValuePair<Enemy, Yanma>>(16);
        ParticleSystem flames;
        float aci, dilAcc, tutusma;
        Transform root;
        /// <summary>Teşhis: toplam tutuşma ve sekme sayısı.</summary>
        public static int ToplamTutusma, ToplamSekme;

        void Awake()
        {
            root = new GameObject("AlevHalkasi").transform;
            var tongue = new Material(Resources.Load<Shader>("AlevDili"));
            flames = Particles("AlevDilleri", tongue, 900,
                AnimationCurve.EaseInOut(0f, 0.6f, 1f, 0.3f), new Gradient
                {
                    colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    alphaKeys = new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) },
                });
        }

        ParticleSystem Particles(string name, Material mat, int max, AnimationCurve size, Gradient fade)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startSpeed = 0f;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.enabled = false;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, size);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = fade;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.pivot = new Vector3(0f, 0.5f, 0f); // parçacığın tabanı konumunda: alev zeminden yükselir
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color,
                ParticleSystemVertexStream.UV, ParticleSystemVertexStream.StableRandomX, ParticleSystemVertexStream.AgePercent,
            });
            ps.Play();
            return ps;
        }

        void Dil(Vector3 zemin, float boy, float omur, Vector3 hiz)
        {
            flames.Emit(new ParticleSystem.EmitParams
            {
                position = zemin,
                velocity = hiz,
                startSize = boy,
                startLifetime = omur,
                startColor = Color.white,
            }, 1);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            var enemies = EnemyManager.Instance;
            if (run == null || enemies == null || dt <= 0f) return;

            Yak(enemies, dt);
            int level = run.LevelOf(SkillId.Alev);
            if (level == 0 || run.IsOver) return;

            var s = run.Stats;
            bool evo = s.IsEvolved(SkillId.Alev);
            var merkez = run.Player.transform.position;
            HalkayiCiz(merkez, FlameStats.HalkaYaricapi(s.AreaMul), dt);

            tutusma -= dt;
            if (tutusma > 0f) return;
            tutusma = FlameStats.TutusmaAraligi;
            float menzil = FlameStats.Menzil(level, s.AreaMul) * s.EvoArea(SkillId.Alev);
            float hasar = FlameStats.Damage(level) * s.SkillDamageMul(SkillId.Alev);
            float sure = FlameStats.Duration(level) * s.DurationMul;
            int sayi = FlameStats.TutusmaSayisi(level, evo);

            // En yakın, henüz yanmayanlar
            enemies.FindNearest(merkez, sayi + yananlar.Count, menzil, adaylar);
            int yakilan = 0;
            foreach (var e in adaylar)
            {
                if (yakilan >= sayi) break;
                if (e == null || e.index < 0 || yananlar.ContainsKey(e)) continue;
                Tutustur(e, hasar, sure, FlameStats.Sekebilir(evo, false));
                yakilan++;
            }
        }

        /// <summary>Oyuncunun çevresinde dönen küçük alev dilleri.</summary>
        void HalkayiCiz(Vector3 merkez, float yaricap, float dt)
        {
            aci = Mathf.Repeat(aci + DonusHizi * dt, 360f);
            dilAcc += dt * DilOrani * HalkaDili;
            int guard = 0;
            while (dilAcc >= 1f && guard++ < 40)
            {
                dilAcc -= 1f;
                float a = (aci + 360f / HalkaDili * Random.Range(0, HalkaDili) + Random.Range(-8f, 8f)) * Mathf.Deg2Rad;
                var p = merkez + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * yaricap;
                p.y = Zemin.Yukseklik(p.x, p.z) + 0.05f;
                Dil(p, Random.Range(0.6f, 0.85f), Random.Range(0.35f, 0.45f), new Vector3(0f, 0.5f, 0f));
            }
            dilAcc = Mathf.Min(dilAcc, 3f);
        }

        void Tutustur(Enemy e, float hasar, float sure, bool sekebilir)
        {
            var y = havuz.Count > 0 ? havuz.Pop() : new Yanma();
            y.kalan = sure;
            y.tik = 0f;
            y.hasar = hasar;
            y.sekti = !sekebilir;
            yananlar[e] = y;
            ToplamTutusma++;
        }

        /// <summary>Yananlara yarım saniyede bir hasar; evrimde ilk tikte ateş bir kez yanındakine sıçrar.</summary>
        void Yak(EnemyManager enemies, float dt)
        {
            if (yananlar.Count == 0) return;
            silinecek.Clear();
            sekenler.Clear();
            vurulacak.Clear();
            foreach (var kv in yananlar)
            {
                var e = kv.Key; var y = kv.Value;
                if (e == null || e.index < 0 || e.hp <= 0f) { silinecek.Add(e); continue; }
                y.kalan -= dt;
                y.tik -= dt;
                if (y.tik <= 0f)
                {
                    y.tik = FlameStats.TickInterval;
                    Dil(e.transform.position + Vector3.up * 0.1f, 0.45f + e.radius * 0.5f, 0.45f, new Vector3(0f, 0.6f, 0f));
                    if (!y.sekti) { y.sekti = true; sekenler.Add(kv); }
                    vurulacak.Add(new KeyValuePair<Enemy, float>(e, y.hasar));
                }
                if (y.kalan <= 0f) silinecek.Add(e);
            }
            foreach (var kv in sekenler) Sek(enemies, kv.Key, kv.Value);
            // Hasar sözlük taranırken değil, sonra: ölüm olayları sözlüğe dokunsa da sorun çıkmaz
            foreach (var kv in vurulacak) if (kv.Key != null && kv.Key.index >= 0) enemies.Damage(kv.Key, kv.Value, Vector3.zero, SkillId.Alev);
            foreach (var e in silinecek) if (yananlar.TryGetValue(e, out var y)) { yananlar.Remove(e); havuz.Push(y); }
        }

        /// <summary>Kaynaktan en yakın, yanmayan tek düşmana atlar; o düşman bir daha sekmez.</summary>
        void Sek(EnemyManager enemies, Enemy kaynak, Yanma y)
        {
            var p = kaynak.transform.position;
            enemies.FindNearest(p, 12, FlameStats.SekmeMenzili, adaylar);
            foreach (var e in adaylar)
            {
                if (e == null || e == kaynak || e.index < 0 || yananlar.ContainsKey(e)) continue;
                Tutustur(e, y.hasar, y.kalan, false);
                ToplamSekme++;
                var fx = Effects.Instance;
                if (fx) fx.Sparks(Vector3.Lerp(p, e.transform.position, 0.5f) + Vector3.up * 0.8f, Core, 3);
                return;
            }
        }
    }
}
