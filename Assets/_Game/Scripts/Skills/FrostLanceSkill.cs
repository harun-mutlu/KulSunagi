using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Buz Mızrağı: en yakın düşmanlara doğru, yolundaki herkesi delen buz ışını; vurduklarını yavaşlatır.</summary>
    public sealed class FrostLanceSkill : MonoBehaviour
    {
        static readonly Color Ice = new Color(0.55f, 0.85f, 1f);
        const float BeamLife = 0.28f;
        const float SpreadDeg = 14f;

        sealed class Beam
        {
            public LineRenderer line;
            public float time, width;
        }

        readonly List<Beam> live = new List<Beam>();
        readonly Stack<Beam> pool = new Stack<Beam>();
        readonly List<Enemy> targets = new List<Enemy>(8);
        readonly List<Enemy> cand = new List<Enemy>(64);
        float cooldown = 0.6f;
        int yenileme;
        Transform root;

        void Awake() => root = new GameObject("BuzMizraklari").transform;

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            var enemies = EnemyManager.Instance;
            if (run == null || enemies == null) return;

            for (int i = live.Count - 1; i >= 0; i--)
            {
                var b = live[i];
                b.time += dt;
                if (b.time >= BeamLife)
                {
                    b.line.enabled = false;
                    live.RemoveAt(i);
                    pool.Push(b);
                    continue;
                }
                b.line.widthMultiplier = Mathf.Lerp(b.width, 0.02f, b.time / BeamLife);
            }

            if (dt <= 0f || run.IsOver) return;
            int level = run.LevelOf(SkillId.Buz);
            if (level == 0) return;
            cooldown -= dt;
            if (ZamanBukucu.Yeni(ref yenileme)) cooldown = Mathf.Min(cooldown, 0f);
            if (cooldown > 0f) return;

            var s = run.Stats;
            var origin = run.Player.transform.position;
            int count = FrostStats.Count(level) + s.ExtraProjectiles + s.EvoCount(SkillId.Buz);
            enemies.FindNearest(origin, count, FrostStats.Range, targets);
            if (targets.Count == 0) return;
            cooldown = FrostStats.Cooldown(level, s.CooldownMul);

            float length = FrostStats.Length(level);
            float half = FrostStats.HalfWidth(s.AreaMul);
            float damage = FrostStats.Damage(level) * s.SkillDamageMul(SkillId.Buz);
            float slow = FrostStats.SlowTime(level) * s.DurationMul;
            bool evo = s.IsEvolved(SkillId.Buz);
            for (int i = 0; i < count; i++)
            {
                var t = targets[evo ? 0 : i % targets.Count].transform.position;
                var dir = new Vector3(t.x - origin.x, 0f, t.z - origin.z);
                dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : run.Player.transform.forward;
                if (evo) dir = FrostStats.YildizYonu(dir, i, count);
                else if (i >= targets.Count)
                {
                    // Hedeften çok mızrak: fazlası yelpaze gibi açılır
                    int extra = i - targets.Count + 1;
                    float ang = SpreadDeg * ((extra + 1) / 2) * (extra % 2 == 0 ? -1f : 1f);
                    dir = Quaternion.Euler(0f, ang, 0f) * dir;
                }
                Fire(enemies, origin, dir, length, half, damage, slow, evo, i == 0);
            }
            GameAudio.Play("zap", 0.45f, 0.1f, 0.06f, 1.35f);
            run.Player.PlayCast();
        }

        void Fire(EnemyManager enemies, Vector3 origin, Vector3 dir, float length, float half, float damage, float slow, bool evo, bool ilk)
        {
            enemies.Within(origin + dir * (length * 0.5f), length * 0.5f + half + 1f, cand);
            foreach (var e in cand)
            {
                var p = e.transform.position;
                if (!FrostStats.InLance(origin.x, origin.z, dir.x, dir.z, length, half + e.radius, p.x, p.z)) continue;
                e.slow = Mathf.Max(e.slow, slow);
                float don = FrostStats.DonmaSuresi(e.kind, e.champion, evo);
                if (don > 0f) e.stun = Mathf.Max(e.stun, don);
                enemies.Damage(e, damage, dir * 2f, SkillId.Buz);
            }

            var b = pool.Count > 0 ? pool.Pop() : Create();
            var a = origin + Vector3.up * 1.1f;
            b.line.SetPosition(0, a);
            b.line.SetPosition(1, a + dir * length);
            b.width = half * 1.1f;
            b.line.widthMultiplier = b.width;
            b.time = 0f;
            b.line.enabled = true;
            live.Add(b);

            var fx = Effects.Instance;
            if (fx)
            {
                // Çok silahta göz yormasın: uçta küçük kıvılcım, ışık ve iz yalnız ilk mızrakta
                fx.Sparks(a + dir * length, Ice, evo ? 4 : 8);
                if (!ilk) return;
                fx.LightFlash(a + dir * 2f, Ice, 3f, 6f, 0.15f);
                fx.Scorch(a + dir * length, 1.1f, new Color(0.75f, 0.9f, 1f, 0.45f), Ice * 1.2f, 2f, true);
            }
        }

        Beam Create()
        {
            var go = new GameObject("BuzMizragi");
            go.transform.SetParent(root);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = EfektKiti.Iz(new Color(0.55f, 0.85f, 1f), 1.3f, 0.75f, 2.5f, 4f, 0f);
            line.textureMode = LineTextureMode.Stretch;
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.numCapVertices = 3;
            line.startColor = Ice * 0.85f;
            line.endColor = new Color(0.15f, 0.4f, 1f) * 0.7f;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.alignment = LineAlignment.View;
            return new Beam { line = line };
        }
    }
}
