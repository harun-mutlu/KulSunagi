using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace KulSunagi
{
    /// <summary>
    /// Pişirilmiş animasyonlu düşmanları tür ve LOD başına toplu (instanced) çizer: Animator, iskelet ve
    /// tek tek çizim çağrısı yok. Her kare görünür düşmanları toplar, 1023'lük gruplar halinde gönderir.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class SuruCizici : MonoBehaviour
    {
        const int Grup = 1023;
        static SuruCizici inst;

        static readonly int AnimId = Shader.PropertyToID("_VatAnim");
        static readonly int TintId = Shader.PropertyToID("_VatTint");
        static readonly int FlashId = Shader.PropertyToID("_VatFlash");

        sealed class Tur
        {
            public VatVeri veri;
            public readonly List<Enemy> uyeler = new List<Enemy>();
        }

        sealed class Kova
        {
            public readonly Matrix4x4[] m = new Matrix4x4[Grup];
            public readonly Vector4[] anim = new Vector4[Grup];
            public readonly Vector4[] tint = new Vector4[Grup];
            public readonly Vector4[] flash = new Vector4[Grup];
            public int n;
        }

        readonly Dictionary<VatVeri, Tur> turler = new Dictionary<VatVeri, Tur>();
        readonly List<Tur> liste = new List<Tur>();
        readonly List<Kova> kovalar = new List<Kova>();
        readonly List<MaterialPropertyBlock> bloklar = new List<MaterialPropertyBlock>();
        readonly Plane[] planes = new Plane[6];

        public static void Ekle(Enemy e)
        {
            if (inst == null)
            {
                var go = new GameObject("SuruCizici");
                inst = go.AddComponent<SuruCizici>();
            }
            if (!inst.turler.TryGetValue(e.vat, out var t))
            {
                t = new Tur { veri = e.vat };
                inst.turler[e.vat] = t;
                inst.liste.Add(t);
            }
            t.uyeler.Add(e);
        }

        public static void Cikar(Enemy e)
        {
            if (inst == null || e.vat == null || !inst.turler.TryGetValue(e.vat, out var t)) return;
            int i = t.uyeler.IndexOf(e);
            if (i < 0) return;
            int last = t.uyeler.Count - 1;
            t.uyeler[i] = t.uyeler[last];
            t.uyeler.RemoveAt(last);
        }

        void OnDestroy() { if (inst == this) inst = null; }

        /// <summary>Teşhis: tür başına üye sayısı.</summary>
        public static string Durum()
        {
            if (inst == null) return "çizici yok";
            var sb = new System.Text.StringBuilder();
            sb.Append("LOD dağılımı: " + string.Join(",", inst.lodSay) + " | eşik " + QualitySettings.meshLodThreshold).Append('\n');
            foreach (var t in inst.liste)
            {
                if (t.uyeler.Count == 0) continue;
                var e = t.uyeler[0];
                var a = e.VatAnim(Time.time);
                sb.Append($"{t.veri.name}: {t.uyeler.Count} | ilk {e.VatKok.position} ölçek {e.VatOlcek:0.##} kare {a.x:0}-{a.y:0} | ");
                foreach (var m in t.veri.malzemeler) sb.Append($"{m.name} q{m.renderQueue} [{string.Join(",", m.shaderKeywords)}] ");
                sb.Append('\n');
            }
            return sb.ToString();
        }

        Kova KovaAl(int i)
        {
            while (kovalar.Count <= i) kovalar.Add(new Kova());
            var k = kovalar[i];
            k.n = 0;
            return k;
        }

        MaterialPropertyBlock BlokAl(int i)
        {
            while (bloklar.Count <= i) bloklar.Add(new MaterialPropertyBlock());
            return bloklar[i];
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            var camPos = cam.transform.position;
            float tanHalf = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float esik = QualitySettings.meshLodThreshold;
            float now = Time.time;
            var golge = GorselAyarlar.EnemyShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            int blok = 0;
            System.Array.Clear(lodSay, 0, lodSay.Length);

            foreach (var t in liste)
            {
                if (t.uyeler.Count == 0) continue;
                var v = t.veri;
                int lodSayisi = Mathf.Clamp(v.mesh.lodCount, 1, 8);
                int kovaBas = 0, kovaSay = 0;
                // Her LOD kendi kovasını doldurur; dolunca yenisi açılır.
                for (int l = 0; l < zincirSon.Length; l++) zincirSon[l] = -1;

                foreach (var e in t.uyeler)
                {
                    var tr = e.VatKok;
                    var m = tr.localToWorldMatrix;
                    Vector3 c = m.MultiplyPoint3x4(v.merkez);
                    float r = v.yaricap * new Vector3(m.m00, m.m10, m.m20).magnitude;
                    if (!Gorunur(c, r + 2f)) continue;
                    float d = Mathf.Max(0.1f, Vector3.Distance(camPos, c));
                    int lod = VatKurallari.Lod(r / (d * tanHalf), esik, lodSayisi);
                    lodSay[lod]++;
                    int ki = zincirSon[lod];
                    if (ki < 0 || kovalar[ki].n >= Grup)
                    {
                        ki = kovaBas + kovaSay++;
                        KovaAl(ki);
                        kovaLod[ki] = lod;
                        zincirSon[lod] = ki;
                    }
                    var k = kovalar[ki];
                    k.m[k.n] = m;
                    k.anim[k.n] = e.VatAnim(now);
                    k.tint[k.n] = e.VatTint;
                    k.flash[k.n] = e.VatFlash;
                    k.n++;
                }

                for (int ki = kovaBas; ki < kovaBas + kovaSay; ki++)
                {
                    var k = kovalar[ki];
                    if (k.n == 0) continue;
                    var mpb = BlokAl(blok++);
                    mpb.SetVectorArray(AnimId, k.anim);
                    mpb.SetVectorArray(TintId, k.tint);
                    mpb.SetVectorArray(FlashId, k.flash);
                    for (int s = 0; s < v.malzemeler.Length; s++)
                    {
                        var rp = new RenderParams(v.malzemeler[s])
                        {
                            matProps = mpb,
                            shadowCastingMode = golge,
                            receiveShadows = true,
                            layer = t.uyeler[0].gameObject.layer,
                            lightProbeUsage = LightProbeUsage.Off,
                            worldBounds = new Bounds(camPos, new Vector3(10000f, 10000f, 10000f)),
                            forceMeshLod = (short)kovaLod[ki],
                        };
                        Graphics.RenderMeshInstanced(rp, v.mesh, s, k.m, k.n);
                    }
                }
            }
        }

        readonly int[] zincirSon = new int[8];
        readonly int[] lodSay = new int[8];
        readonly int[] kovaLod = new int[4096];

        bool Gorunur(Vector3 c, float r)
        {
            for (int i = 0; i < 6; i++)
                if (planes[i].GetDistanceToPoint(c) < -r) return false;
            return true;
        }
    }
}
