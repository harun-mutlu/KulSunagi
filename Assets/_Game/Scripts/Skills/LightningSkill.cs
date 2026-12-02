using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Yıldırım: menzildeki rastgele düşmanlara gökten zikzaklı şimşek düşürür.</summary>
    public sealed class LightningSkill : MonoBehaviour
    {
        static readonly Color Pale = new Color(0.7f, 0.85f, 1f);
        const int Points = 12;
        const float BoltLife = 0.2f;

        sealed class Bolt
        {
            public LineRenderer line;
            public Vector3 ground;
            public float time;
        }

        readonly List<Bolt> live = new List<Bolt>();
        readonly Stack<Bolt> pool = new Stack<Bolt>();
        readonly List<Enemy> candidates = new List<Enemy>(128);
        readonly List<Enemy> hit = new List<Enemy>(16);
        float cooldown = 0.3f;
        int yenileme;
        Transform root;

        void Awake() => root = new GameObject("Yildirimlar").transform;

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
                if (b.time >= BoltLife)
                {
                    b.line.enabled = false;
                    live.RemoveAt(i);
                    pool.Push(b);
                    continue;
                }
                Jag(b);
                b.line.widthMultiplier = Mathf.Lerp(0.28f, 0.03f, b.time / BoltLife);
            }

            if (dt <= 0f || run.IsOver) return;
            int level = run.LevelOf(SkillId.Yildirim);
            if (level == 0) return;
            cooldown -= dt;
            if (ZamanBukucu.Yeni(ref yenileme)) cooldown = Mathf.Min(cooldown, 0f);
            if (cooldown > 0f) return;

            enemies.WithinAyniKat(run.Player.transform.position, LightningStats.Range, candidates);
            if (candidates.Count == 0) return;
            cooldown = LightningStats.Cooldown(level, run.Stats.CooldownMul);

            float radius = LightningStats.Radius(run.Stats.AreaMul);
            float damage = LightningStats.Damage(level) * RunManager.Instance.Stats.SkillDamageMul(SkillId.Yildirim);
            int strikes = Mathf.Min(LightningStats.Strikes(level) + run.Stats.EvoCount(SkillId.Yildirim), candidates.Count);
            for (int s = 0; s < strikes; s++)
            {
                int pick = Random.Range(0, candidates.Count);
                var pos = candidates[pick].transform.position;
                candidates.RemoveAt(pick);
                Strike(enemies, pos, radius, damage);
            }
            FollowCamera.Shake(0.07f + 0.02f * strikes);
        }

        void Strike(EnemyManager enemies, Vector3 pos, float radius, float damage)
        {
            GameAudio.Play("lightning", 0.55f, 0.12f, 0.08f);
            enemies.Within(pos, radius, hit);
            foreach (var e in hit) enemies.Damage(e, damage, Vector3.zero, SkillId.Yildirim);

            var b = pool.Count > 0 ? pool.Pop() : Create();
            b.ground = pos;
            b.time = 0f;
            b.line.enabled = true;
            Jag(b);
            live.Add(b);

            var fx = Effects.Instance;
            if (fx)
            {
                fx.LightFlash(pos + Vector3.up * 2f, Pale, 9f, 10f, 0.22f);
                fx.Sparks(pos + Vector3.up * 0.3f, Pale, 18);
                fx.Ring(pos + Vector3.up * 0.1f, radius * 1.3f, Pale, 0.3f, 0.2f);
                fx.Glow(pos + Vector3.up * 0.6f, Pale, 3.5f, 0.18f);
                fx.Scorch(pos, Mathf.Max(0.8f, radius * 0.8f), new Color(0.05f, 0.05f, 0.07f, 0.7f), Pale * 2.5f, 2.5f);
            }
        }

        void Jag(Bolt b)
        {
            for (int i = 0; i < Points; i++)
            {
                float k = i / (float)(Points - 1);
                var p = b.ground + Vector3.up * Mathf.Lerp(18f, 0f, k);
                if (i > 0 && i < Points - 1) p += new Vector3(Random.Range(-0.6f, 0.6f), 0f, Random.Range(-0.6f, 0.6f));
                b.line.SetPosition(i, p);
            }
        }

        Bolt Create()
        {
            var go = new GameObject("Simsek");
            go.transform.SetParent(root);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = EfektKiti.Iz(Color.white, 3f, 0.5f, 8f, 3f, 0f);
            line.textureMode = LineTextureMode.Stretch;
            line.positionCount = Points;
            line.useWorldSpace = true;
            line.numCapVertices = 2;
            line.startColor = Color.white;
            line.endColor = Pale;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.alignment = LineAlignment.View;
            return new Bolt { line = line };
        }
    }
}
