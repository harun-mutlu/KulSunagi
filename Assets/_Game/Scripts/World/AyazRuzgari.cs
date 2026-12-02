using System;
using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Ayaz Rüzgârı kuralları (Donmuş Mezarlık): aralıklarla tek yönden esen, herkesi iten, düşmanları üşüten fırtına.</summary>
    public static class AyazRules
    {
        public const float FirstDelay = 18f;
        public const float IntervalMin = 24f, IntervalMax = 32f;
        public const float Warn = 2.5f;
        public const float Duration = 5f;
        /// <summary>Oyuncuyu iten hız (m/sn): rüzgâra karşı yürümek yavaşlar, rüzgârla koşmak hızlanır.</summary>
        public const float PlayerPush = 3f;
        /// <summary>Düşmanlara uygulanan sürüklenme (m/sn) ve üşüme (yavaşlama).</summary>
        public const float EnemyDrift = 2f;
        public const float EnemySlow = 0.25f;

        /// <summary>Rüzgâr çizgisinin dünya yüksekliği: altındaki zeminin ve oyuncunun üstünde (hangisi yüksekse), lift kadar yukarıda.</summary>
        public static float StreakHeight(float ground, float playerY, float lift) => Mathf.Max(ground, playerY - 0.5f) + lift;

        /// <summary>Esintinin gücü 0..1: uyarıda 0, başta ve sonda yumuşak geçiş.</summary>
        public static float Strength(float t)
        {
            if (t < Warn || t > Warn + Duration) return 0f;
            float k = t - Warn;
            return Mathf.Clamp01(k / 0.6f) * Mathf.Clamp01((Duration - k) / 0.8f);
        }
    }

    /// <summary>Donmuş Mezarlık'ın Ayaz Rüzgârı. RegionDirector o bölgedeyken her kare çağırır.</summary>
    public sealed class AyazRuzgari
    {
        const int Streaks = 36;
        const float Box = 18f;

        /// <summary>Uyarı başladı: rüzgârın geldiği yön (ekrana göre).</summary>
        public static event Action<string> Warning;
        public static Vector3 Direction { get; private set; }
        public static float CurrentStrength { get; private set; }

        float timer = AyazRules.FirstDelay;
        float t = -1f;
        readonly List<LineRenderer> lines = new List<LineRenderer>();
        readonly Vector3[] offs = new Vector3[Streaks];
        readonly List<Enemy> hits = new List<Enemy>(256);
        Transform root;

        /// <summary>Teşhis: sıradaki rüzgârı hemen başlat.</summary>
        public void ForceSoon() => timer = 0f;
        public string Debug => $"t={t:0.0} bekleme={timer:0.0} güç={CurrentStrength:0.00}";

        public void Reset()
        {
            timer = AyazRules.FirstDelay;
            t = -1f;
            CurrentStrength = 0f;
            foreach (var l in lines) if (l) l.enabled = false;
        }

        public void Tick(RunManager run, float dt)
        {
            if (t < 0f)
            {
                timer -= dt;
                if (timer > 0f || run.IsChoosing) return;
                Begin();
            }
            t += dt;
            float s = AyazRules.Strength(t);
            CurrentStrength = s;
            var pc = run.Player;
            pc.ExternalPush = Direction * (AyazRules.PlayerPush * s);

            if (s > 0f)
            {
                var enemies = EnemyManager.Instance;
                if (enemies != null)
                {
                    enemies.Within(pc.transform.position, 30f, hits);
                    foreach (var e in hits)
                    {
                        if (e.index < 0 || EnemyRules.IsBoss(e.kind) || e.champion) continue;
                        e.knockback += Direction * (AyazRules.EnemyDrift * 8f * s * dt);
                        e.slow = Mathf.Max(e.slow, AyazRules.EnemySlow);
                    }
                }
            }
            DrawStreaks(run, dt, s);

            if (t > AyazRules.Warn + AyazRules.Duration)
            {
                t = -1f;
                CurrentStrength = 0f;
                pc.ExternalPush = Vector3.zero;
                timer = UnityEngine.Random.Range(AyazRules.IntervalMin, AyazRules.IntervalMax);
                foreach (var l in lines) l.enabled = false;
            }
        }

        void Begin()
        {
            t = 0f;
            float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            Direction = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            for (int i = 0; i < Streaks; i++)
                offs[i] = new Vector3(UnityEngine.Random.Range(-Box, Box), UnityEngine.Random.Range(0.4f, 2.6f), UnityEngine.Random.Range(-Box, Box));
            string where = "her yönden";
            var cam = Camera.main;
            if (cam != null)
            {
                var right = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
                var fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                var from = -Direction;
                where = SwarmSchedule.DirectionName(Vector3.Dot(from, right), Vector3.Dot(from, fwd));
            }
            Warning?.Invoke(where);
            GameAudio.Play("dash", 0.6f, 0.05f, 0.5f, 0.35f);
        }

        void DrawStreaks(RunManager run, float dt, float s)
        {
            if (root == null) root = new GameObject("AyazRuzgari").transform;
            while (lines.Count < Streaks) lines.Add(Line());
            var c = run.Player.transform.position;
            bool warn = t < AyazRules.Warn;
            // Uyarıda az ve soluk çizgi, esintide hepsi
            int shown = warn ? Streaks / 4 : Streaks;
            float speed = warn ? 6f : 8f + 10f * s;
            float alpha = warn ? 0.35f : 0.25f + 0.6f * s;
            float len = warn ? 1.2f : 1.5f + 2f * s;
            for (int i = 0; i < Streaks; i++)
            {
                var line = lines[i];
                if (i >= shown) { line.enabled = false; continue; }
                var o = offs[i] + Direction * speed * dt;
                // Oyuncunun çevresindeki kutuda sar
                if (o.x > Box) o.x -= 2f * Box; else if (o.x < -Box) o.x += 2f * Box;
                if (o.z > Box) o.z -= 2f * Box; else if (o.z < -Box) o.z += 2f * Box;
                offs[i] = o;
                // Yükseklik zemine göre: eskiden dünyada sabit 0.4-2.6 m'deydi, oyuncu tepedeyken çizgiler toprağın altında kalıyordu
                float gx = c.x + o.x, gz = c.z + o.z;
                var p = new Vector3(gx, AyazRules.StreakHeight(Zemin.Yukseklik(gx, gz), c.y, o.y), gz);
                line.SetPosition(0, p - Direction * len);
                line.SetPosition(1, p);
                var col = new Color(0.8f, 0.92f, 1f) * alpha;
                col.a = 1f;
                line.startColor = new Color(0f, 0f, 0f, 1f);
                line.endColor = col;
                line.enabled = true;
            }
        }

        LineRenderer Line()
        {
            var go = new GameObject("Ayaz");
            go.transform.SetParent(root);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = RunManager.Instance.Config.trailMaterial;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.widthMultiplier = 0.08f;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }
    }
}
