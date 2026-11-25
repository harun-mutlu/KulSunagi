using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Haritadaki sunak: oyuncu halkanın içinde durdukça dolar, dolunca ödül verir ve söner.
    /// Güç sunağı üç kutsama arasından seçtirir; hazine sunağı bir eşya verir.
    /// </summary>
    public sealed class Altar : MonoBehaviour
    {
        public enum AltarType { Guc, Hazine }

        public const float Radius = 3.4f;
        public const float ChargeTime = 3f;
        const int RingPoints = 72;

        public static readonly List<Altar> All = new List<Altar>();

        public AltarType type;
        public Transform crystal;
        public Light glow;

        float charge, pulse, crystalBaseY, fade = 1f;
        bool used;
        LineRenderer ringBase, ringFill;
        Renderer[] crystalRenderers;
        MaterialPropertyBlock block;

        public bool Used => used;
        public float Charge => charge;
        public Color Tint => type == AltarType.Hazine ? new Color(1f, 0.75f, 0.3f) : new Color(0.75f, 0.4f, 1f);
        public string Title => type == AltarType.Hazine ? "Hazine Sunağı" : "Güç Sunağı";

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            var run = RunManager.Instance;
            var mat = run != null ? run.Config.trailMaterial : null;
            ringBase = Ring("HalkaZemin", mat, 0.09f);
            ringFill = Ring("HalkaDolum", mat, 0.22f);
            ringBase.positionCount = RingPoints + 1;
            for (int i = 0; i <= RingPoints; i++) ringBase.SetPosition(i, RingPos(i / (float)RingPoints));
            if (crystal) crystalBaseY = crystal.localPosition.y;
            crystalRenderers = crystal ? crystal.GetComponentsInChildren<Renderer>() : new Renderer[0];
            block = new MaterialPropertyBlock();
            ApplyTint(1f);
        }

        /// <summary>Yeni bölgeye geçince sunak yeniden kullanılabilir olur.</summary>
        public void ResetForRegion()
        {
            used = false;
            charge = 0f;
            fade = 1f;
            if (crystal) crystal.localPosition = new Vector3(0f, crystalBaseY, 0f);
            if (block != null) ApplyTint(1f);
        }

        LineRenderer Ring(string name, Material mat, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.useWorldSpace = true;
            lr.widthMultiplier = width;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        Vector3 RingPos(float t)
        {
            float a = t * Mathf.PI * 2f + Mathf.PI / 2f;
            return transform.position + new Vector3(Mathf.Cos(a) * Radius, 0.08f, Mathf.Sin(a) * Radius);
        }

        void ApplyTint(float strength)
        {
            var c = Tint;
            foreach (var r in crystalRenderers)
            {
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", Color.Lerp(new Color(0.25f, 0.25f, 0.28f), c, strength));
                block.SetColor("_EmissionColor", c * (2.4f * strength));
                r.SetPropertyBlock(block);
            }
            if (glow) { glow.color = c; glow.intensity = 3.5f * strength; }
            var rc = c; rc.a = 0.35f * strength;
            ringBase.startColor = ringBase.endColor = rc;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var run = RunManager.Instance;
            if (dt <= 0f || run == null || !run.Started) return;
            float time = Time.time;

            if (used)
            {
                // Sönmüş sunak: kristal yavaşça kararır ve yere iner
                fade = Mathf.MoveTowards(fade, 0f, dt * 0.8f);
                ApplyTint(fade * 0.25f);
                if (crystal) crystal.localPosition = new Vector3(0f, Mathf.Lerp(crystalBaseY - 0.6f, crystalBaseY, fade), 0f);
                ringFill.positionCount = 0;
                return;
            }

            var p = run.Player.transform.position;
            float dx = p.x - transform.position.x, dz = p.z - transform.position.z;
            bool inside = dx * dx + dz * dz < Radius * Radius && !run.IsChoosing && !run.IsOver;
            charge = inside ? Mathf.Min(1f, charge + dt / ChargeTime) : Mathf.Max(0f, charge - dt / ChargeTime * 0.6f);

            if (crystal)
            {
                crystal.localPosition = new Vector3(0f, crystalBaseY + Mathf.Sin(time * 1.6f) * 0.15f + charge * 0.4f, 0f);
                crystal.localRotation = Quaternion.Euler(0f, time * (30f + 300f * charge), 0f);
            }
            if (glow) glow.intensity = 3.5f + charge * 6f + Mathf.Sin(time * 3f) * 0.4f;

            // Dolum yayı: halkanın üstünde ilerleyen parlak çizgi
            int n = Mathf.CeilToInt(charge * RingPoints);
            ringFill.positionCount = n > 0 ? n + 1 : 0;
            for (int i = 0; i <= n && n > 0; i++) ringFill.SetPosition(i, RingPos(i / (float)RingPoints) + Vector3.up * 0.02f);
            var fc = Color.Lerp(Tint, Color.white, charge * 0.4f);
            ringFill.startColor = ringFill.endColor = fc;

            pulse -= dt;
            var fx = Effects.Instance;
            if (inside && pulse <= 0f && fx)
            {
                pulse = 0.3f;
                fx.Sparks(transform.position + Vector3.up * (2.6f + charge * 0.4f), Tint, 3);
            }
            if (charge >= 1f) Activate(run);
        }

        void Activate(RunManager run)
        {
            used = true;
            var fx = Effects.Instance;
            var top = crystal ? crystal.position : transform.position + Vector3.up * 2.6f;
            if (fx)
            {
                fx.Ring(transform.position + Vector3.up * 0.12f, Radius * 2.2f, Tint, 0.7f, Radius);
                fx.SparkCircle(top, 1.2f, Tint, 40);
                fx.LightFlash(top, Tint, 10f, 14f, 0.6f);
                fx.Burst(top, Tint, 24);
            }
            FollowCamera.Shake(0.3f);
            GameAudio.Play("altar", 0.9f, 0.02f, 0.1f, 0.8f);
            GameAudio.Play("sparkle", 0.6f, 0.03f);
            if (type == AltarType.Hazine) run.QueueReward(ChoiceSource.Treasure, run.RollItem());
            else run.QueueReward(ChoiceSource.Altar, run.RollBoons());
        }
    }
}
