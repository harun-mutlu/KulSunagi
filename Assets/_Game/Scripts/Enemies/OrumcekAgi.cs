using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Örümcek Anası'nın Ağ Atışı kuralları: oyuncunun çevresine yapışkan ağlar fırlatır, ağın içinde oyuncu yavaşlar.</summary>
    public static class WebRules
    {
        public const float FirstDelay = 4f, Interval = 7f, Range = 22f;
        public const int Count = 3;
        public const float Radius = 2.2f, Land = 0.7f, Duration = 6f, Spread = 4.2f;
        /// <summary>Ağdaki oyuncunun hız çarpanı.</summary>
        public const float SlowMul = 0.55f;

        /// <summary>k'inci ağın oyuncuya göre yeri: ilki önüne (gittiği yöne), diğerleri iki yanına.</summary>
        public static Vector3 Offset(int k, Vector3 heading)
        {
            heading.y = 0f;
            if (heading.sqrMagnitude < 0.01f) heading = Vector3.forward;
            heading.Normalize();
            var side = new Vector3(-heading.z, 0f, heading.x);
            return k switch
            {
                0 => heading * 1.5f,
                1 => side * Spread,
                _ => -side * Spread,
            };
        }

        public static bool Inside(Vector3 web, Vector3 p) => new Vector2(p.x - web.x, p.z - web.z).sqrMagnitude < Radius * Radius;
    }

    /// <summary>Yerdeki ağlar: BossDirector Örümcek Anası sahadayken atar ve her kare günceller.</summary>
    public static class OrumcekAglari
    {
        struct Web { public Vector3 pos; public float age; }

        static readonly List<Web> webs = new List<Web>();
        static readonly Color Silk = new Color(0.85f, 0.92f, 1f);
        static float pulse;

        /// <summary>Oyuncu bu kare bir ağın içinde mi (yere değiyorken).</summary>
        public static bool PlayerSlowed { get; private set; }
        public static int Count => webs.Count;

        public static void Clear()
        {
            webs.Clear();
            PlayerSlowed = false;
        }

        public static void Throw(Vector3 from, Vector3 player, Vector3 heading)
        {
            var fx = Effects.Instance;
            for (int k = 0; k < WebRules.Count; k++)
            {
                var p = RunConfig.ClampToArena(new Vector3(player.x, 0f, player.z) + WebRules.Offset(k, heading), 1f);
                webs.Add(new Web { pos = p, age = 0f });
                if (fx) fx.Ring(p + Vector3.up * 0.1f, WebRules.Radius, Silk, WebRules.Land, 0.3f);
            }
            if (fx) fx.Burst(from + Vector3.up * 1.2f, Silk, 14);
            GameAudio.Play("enemy_shot", 0.5f, 0.1f, 0.2f, 0.5f);
        }

        public static void Tick(RunManager run, float dt)
        {
            PlayerSlowed = false;
            if (webs.Count == 0) return;
            var p = run.Player.transform.position;
            bool grounded = run.Player.HeightAboveGround < 0.6f;
            var fx = Effects.Instance;
            pulse -= dt;
            bool draw = pulse <= 0f;
            if (draw) pulse = 0.5f;
            for (int i = webs.Count - 1; i >= 0; i--)
            {
                var w = webs[i];
                w.age += dt;
                if (w.age > WebRules.Land + WebRules.Duration) { webs.RemoveAt(i); continue; }
                webs[i] = w;
                if (w.age < WebRules.Land) continue;
                if (grounded && WebRules.Inside(w.pos, p)) PlayerSlowed = true;
                // Duran ağ: ince, sönen halkalar (yarım saniyede bir tazelenir)
                if (draw && fx)
                {
                    float fade = Mathf.Clamp01((WebRules.Land + WebRules.Duration - w.age) / 1.5f);
                    var c = Silk * (0.35f + 0.5f * fade); c.a = 1f;
                    fx.Ring(w.pos + Vector3.up * 0.08f, WebRules.Radius, c, 0.55f, WebRules.Radius * 0.98f);
                    fx.Ring(w.pos + Vector3.up * 0.08f, WebRules.Radius * 0.55f, c, 0.55f, WebRules.Radius * 0.53f);
                }
            }
        }
    }
}
