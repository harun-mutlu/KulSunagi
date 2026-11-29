using UnityEngine;
using UnityEngine.Rendering;

namespace KulSunagi
{
    /// <summary>
    /// Zemine yakın, yavaş sürüklenen yarı saydam sis katmanları. Kamera bakış noktasını izler; doku dünyaya
    /// sabitlenir (oyuncuyla birlikte kaymaz). Rengi ve yüksekliği bölge paletinden gelir.
    /// </summary>
    public sealed class YerSisi : MonoBehaviour
    {
        const float Size = 170f;     // katman kenarı (m) — kamera alanını kapsar
        const float Tile = 34f;      // doku tekrarı (m)
        const int TexSize = 256;
        static readonly float[] LayerHeights = { 0.35f, 1f };
        static readonly float[] LayerAlpha = { 0.15f, 0.08f };
        static readonly Vector2[] LayerDrift = { new Vector2(0.012f, 0.005f), new Vector2(-0.007f, 0.01f) };
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        readonly Transform[] layers = new Transform[2];
        readonly Material[] mats = new Material[2];
        Camera cam;
        float height = 1f;

        /// <summary>Dikişsiz döşenen, 0–1 aralığında yumuşak gürültü (satır sıralı, size×size).</summary>
        public static float[] Doku(int size)
        {
            var px = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float v = 0f, amp = 0.55f, norm = 0f;
                for (int o = 0; o < 3; o++)
                {
                    v += amp * Seamless(x, y, size, 3f * (1 << o), 13.7f * o);
                    norm += amp;
                    amp *= 0.5f;
                }
                px[y * size + x] = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.7f, v / norm));
            }
            return px;
        }

        /// <summary>Dört köşe karışımıyla dikişsiz Perlin: N(x,y), N(x−s,y), N(x,y−s), N(x−s,y−s) doğrusal harmanlanır.</summary>
        static float Seamless(int x, int y, int size, float freq, float seed)
        {
            float u = (float)x / size, w = (float)y / size;
            float N(float a, float b) => Mathf.PerlinNoise(seed + a * freq, seed * 0.5f + b * freq);
            return N(u, w) * (1 - u) * (1 - w) + N(u - 1, w) * u * (1 - w)
                 + N(u, w - 1) * (1 - u) * w + N(u - 1, w - 1) * u * w;
        }

        void Awake()
        {
            cam = Camera.main;
            var px = Doku(TexSize);
            var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "YerSisiDokusu" };
            var cols = new Color32[px.Length];
            for (int i = 0; i < px.Length; i++) cols[i] = new Color32(255, 255, 255, (byte)(px[i] * 255f));
            tex.SetPixels32(cols);
            tex.Apply(true, true);

            var shader = Resources.Load<Shader>("YerSisi");
            if (shader == null)
            {
                Debug.LogWarning("YerSisi gölgelendiricisi yok; yer sisi kapalı.");
                enabled = false;
                return;
            }
            var mesh = Quad();
            for (int i = 0; i < layers.Length; i++)
            {
                var m = new Material(shader) { name = "YerSisi" + i };
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent - 50 + i;
                m.SetTexture(BaseMapId, tex);
                m.SetTextureScale(BaseMapId, Vector2.one * (Size / Tile));
                mats[i] = m;

                var go = new GameObject("YerSisi" + i);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = m;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                layers[i] = go.transform;
            }
        }

        static Mesh Quad()
        {
            float h = Size * 0.5f;
            var mesh = new Mesh { name = "YerSisiKatmani" };
            mesh.vertices = new[] { new Vector3(-h, 0, -h), new Vector3(-h, 0, h), new Vector3(h, 0, h), new Vector3(h, 0, -h) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(Size, 1f, Size));
            return mesh;
        }

        /// <summary>Bölge rengi ve sis yüksekliği.</summary>
        public void Uygula(Color fog, float fogHeight)
        {
            height = fogHeight;
            if (mats == null) return;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                var c = fog;
                c.a = LayerAlpha[i];
                mats[i].SetColor(BaseColorId, c);
            }
        }

        void LateUpdate()
        {
            if (cam == null) { cam = Camera.main; if (cam == null) return; }
            // Kameranın baktığı zemin noktası (y = 0 düzlemi)
            var f = cam.transform.forward;
            var p = cam.transform.position;
            Vector3 center = f.y < -0.05f ? p + f * (-p.y / f.y) : new Vector3(p.x, 0f, p.z);
            for (int i = 0; i < layers.Length; i++)
            {
                // Katman 1 m adımlarla taşınır, doku kaydırması dünya konumunu izler → sis yerinde durur
                var snapped = new Vector3(Mathf.Round(center.x), height * LayerHeights[i], Mathf.Round(center.z));
                layers[i].position = snapped;
                var world = new Vector2(snapped.x, snapped.z) / Tile + LayerDrift[i] * Time.time;
                mats[i].SetTextureOffset(BaseMapId, world - Vector2.one * (Size / Tile) * 0.5f);
            }
        }
    }
}
