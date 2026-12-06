using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Kor Zinciri: en yakın düşmana çarpıp oradan sıradaki düşmanlara seken, her sekmede biraz zayıflayan ateş zinciri.</summary>
    public sealed class ChainSkill : MonoBehaviour
    {
        const float Show = 0.32f;
        static readonly Color Hot = new Color(1f, 0.85f, 0.45f);
        static readonly Color Ember = new Color(1f, 0.4f, 0.12f);

        sealed class Bolt
        {
            public LineRenderer line;
            public float life;
        }

        readonly List<Bolt> live = new List<Bolt>();
        readonly Stack<Bolt> pool = new Stack<Bolt>();
        readonly List<Enemy> cand = new List<Enemy>(16);
        readonly List<Enemy> near = new List<Enemy>(32);
        readonly HashSet<Enemy> struck = new HashSet<Enemy>();
        readonly List<Vector3> path = new List<Vector3>(16);
        float cooldown = 1f;
        int yenileme;
        Transform root;

        void Awake() => root = new GameObject("KorZincirleri").transform;

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            var enemies = EnemyManager.Instance;
            if (run == null || enemies == null) return;

            for (int i = live.Count - 1; i >= 0; i--)
            {
                var b = live[i];
                b.life -= Time.unscaledDeltaTime;
                if (b.life <= 0f) { b.line.enabled = false; live.RemoveAt(i); pool.Push(b); continue; }
                float k = b.life / Show;
                b.line.widthMultiplier = 0.42f * k + 0.08f;
            }

            if (dt <= 0f || run.IsOver) return;
            int level = run.LevelOf(SkillId.Zincir);
            if (level == 0) return;
            cooldown -= dt;
            if (ZamanBukucu.Yeni(ref yenileme)) cooldown = Mathf.Min(cooldown, 0f);
            if (cooldown > 0f) return;

            var s = run.Stats;
            var origin = run.Player.CastOrigin;
            int zincir = ChainStats.Zincirler(level);
            enemies.FindNearest(origin, zincir, ChainStats.Range, cand);
            if (cand.Count == 0) return;
            cooldown = ChainStats.Cooldown(level, s.CooldownMul);

            int hops = ChainStats.Hops(level) + s.EvoCount(SkillId.Zincir);
            float damage = ChainStats.Damage(level) * s.SkillDamageMul(SkillId.Zincir);
            float hopRange = ChainStats.HopRange * Mathf.Sqrt(s.AreaMul);
            struck.Clear();
            var fx = Effects.Instance;
            // Her zincir ayrı bir yakın düşmandan başlar; aynı atışta bir düşmana iki zincir çarpmaz
            for (int z = 0; z < cand.Count; z++)
            {
                var current = cand[z];
                if (current == null || current.index < 0 || struck.Contains(current)) continue;
                path.Clear();
                path.Add(origin);
                for (int h = 0; h < hops && current != null; h++)
                {
                    struck.Add(current);
                    var cp = current.transform.position + Vector3.up * 1f;
                    path.Add(cp);
                    enemies.Damage(current, damage * ChainStats.Falloff(h), Vector3.zero, SkillId.Zincir);
                    if (fx) { fx.Sparks(cp, Hot, 7); fx.Burst(cp, Ember, 5); fx.Glow(cp, Hot, 1.6f, 0.16f); fx.Embers(cp, Ember, 3, 0.3f); }
                    current = NextTarget(enemies, cp, hopRange);
                }
                Draw();
                if (z == 0 && fx && path.Count > 1) fx.LightFlash(path[1], Ember, 4f, 6f, 0.15f);
            }
            GameAudio.Play("zap", 0.35f, 0.15f, 0.06f, 1.3f);
        }

        /// <summary>Henüz çarpılmamış en yakın düşman.</summary>
        Enemy NextTarget(EnemyManager enemies, Vector3 from, float range)
        {
            enemies.Within(from, range, near);
            Enemy best = null;
            float bd = float.MaxValue;
            foreach (var e in near)
            {
                if (e.index < 0 || struck.Contains(e)) continue;
                float d = (e.transform.position - from).sqrMagnitude;
                if (d < bd) { bd = d; best = e; }
            }
            return best;
        }

        void Draw()
        {
            if (path.Count < 2) return;
            var b = pool.Count > 0 ? pool.Pop() : new Bolt { line = Line() };
            // Düz çizgi yerine her parçaya iki kırık nokta: alev gibi titrek
            int n = (path.Count - 1) * 3 + 1;
            b.line.positionCount = n;
            int idx = 0;
            for (int i = 0; i < path.Count - 1; i++)
            {
                var a = path[i];
                var c = path[i + 1];
                var side = Vector3.Cross(c - a, Vector3.up).normalized;
                b.line.SetPosition(idx++, a);
                b.line.SetPosition(idx++, Vector3.Lerp(a, c, 0.33f) + side * Random.Range(-0.35f, 0.35f) + Vector3.up * Random.Range(-0.2f, 0.3f));
                b.line.SetPosition(idx++, Vector3.Lerp(a, c, 0.66f) + side * Random.Range(-0.35f, 0.35f) + Vector3.up * Random.Range(-0.2f, 0.3f));
            }
            b.line.SetPosition(idx, path[path.Count - 1]);
            b.life = Show;
            b.line.enabled = true;
            live.Add(b);
        }

        LineRenderer Line()
        {
            var go = new GameObject("KorZinciri");
            go.transform.SetParent(root);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = EfektKiti.Iz(Hot, 2.2f, 0.8f, 6f, 4f, 0f);
            line.textureMode = LineTextureMode.Stretch;
            line.useWorldSpace = true;
            line.numCapVertices = 2;
            line.numCornerVertices = 2;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Hot, 0f), new GradientColorKey(Ember, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 1f) });
            line.colorGradient = g;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }
    }
}
