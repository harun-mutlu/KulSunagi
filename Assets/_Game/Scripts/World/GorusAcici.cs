using System.Collections.Generic;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Kamera ile oyuncu arasına giren nesneleri seçme kuralları (saf, test edilebilir).</summary>
    public static class GorusKurallari
    {
        /// <summary>Araya giren nesnenin vardığı opaklık.</summary>
        public const float Saydamlik = 0.35f;
        /// <summary>Saydamlaşma ve geri gelme keskinliği.</summary>
        public const float Hiz = 9f;
        /// <summary>Bundan alçak nesneler (çalı, küçük kaya) görüşü kapatmaz, saydamlaşmaz.</summary>
        public const float MinBoy = 2.5f;
        /// <summary>Görüş çizgisinin kalınlığı (yarıçap gibi): sınıra çok yakın geçen dal da saydamlaşsın.</summary>
        public const float Pay = 0.5f;

        /// <summary>a→b doğru parçası, <paramref name="pay"/> kadar büyütülmüş kutuyu kesiyor mu (dilim yöntemi).</summary>
        public static bool KesiyorMu(Vector3 a, Vector3 b, Bounds kutu, float pay)
        {
            Vector3 min = kutu.min - Vector3.one * pay, max = kutu.max + Vector3.one * pay;
            Vector3 d = b - a;
            float t0 = 0f, t1 = 1f;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(d[i]) < 1e-6f)
                {
                    if (a[i] < min[i] || a[i] > max[i]) return false;
                    continue;
                }
                float inv = 1f / d[i];
                float u = (min[i] - a[i]) * inv, v = (max[i] - a[i]) * inv;
                if (u > v) { float s = u; u = v; v = s; }
                if (u > t0) t0 = u;
                if (v < t1) t1 = v;
                if (t0 > t1) return false;
            }
            return true;
        }

        /// <summary>Kare hızından bağımsız üstel yaklaşma; hedefe çok yaklaşınca tam oturur.</summary>
        public static float Yaklas(float a, float hedef, float dt)
        {
            float y = Mathf.Lerp(a, hedef, 1f - Mathf.Exp(-Hiz * dt));
            return Mathf.Abs(y - hedef) < 0.01f ? hedef : y;
        }
    }

    /// <summary>
    /// Dünya kökünde durur. Kamera ile oyuncu arasına giren ağaç, kulübe ve büyük kayaları yarı saydam yapar:
    /// nesnenin malzemeleri sahne kurulurken üretilen saydam kopyalarıyla değişir, opaklık yumuşakça iner ve geri çıkar.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class GorusAcici : MonoBehaviour
    {
        [SerializeField] Material[] asil = new Material[0];
        [SerializeField] Material[] saydam = new Material[0];

        sealed class Hedef
        {
            public Renderer[] r;
            public Material[][] asil, saydam;
            public Color[][] renk;
            public Bounds kutu;
            public float a = 1f;
            public bool saydamda;
        }

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        readonly List<Hedef> hedefler = new List<Hedef>();
        readonly List<Hedef> soluk = new List<Hedef>();
        MaterialPropertyBlock mpb;

        /// <summary>Editör: asıl → saydam malzeme eşleşmesini yazar.</summary>
        public void Ayarla(Material[] asilMalzemeler, Material[] saydamMalzemeler)
        {
            asil = asilMalzemeler;
            saydam = saydamMalzemeler;
        }

        public int EslesmeSayisi => asil.Length;
        public int HedefSayisi => hedefler.Count;
        public int SolukSayisi => soluk.Count;

        void Start()
        {
            mpb = new MaterialPropertyBlock();
            // Bölge yöneticisi dünya malzemelerini koşu başında kopyalar ("Ad (bölge)"): eşleşme ada göre
            var es = new Dictionary<string, Material>();
            for (int i = 0; i < asil.Length && i < saydam.Length; i++)
                if (asil[i] != null && saydam[i] != null) es[asil[i].name] = saydam[i];
            var adaylar = new List<(Renderer[] r, Bounds kutu)>();
            Topla(transform, adaylar);
            foreach (var (rs, kutu) in adaylar)
            {
                var h = new Hedef { r = rs, kutu = kutu, asil = new Material[rs.Length][], saydam = new Material[rs.Length][], renk = new Color[rs.Length][] };
                bool tamam = true;
                for (int i = 0; i < rs.Length && tamam; i++)
                {
                    var m = rs[i].sharedMaterials;
                    h.saydam[i] = new Material[m.Length];
                    h.renk[i] = new Color[m.Length];
                    for (int k = 0; k < m.Length; k++)
                    {
                        if (m[k] == null || !es.TryGetValue(AsilAd(m[k].name), out var sm)) { tamam = false; break; }
                        h.saydam[i][k] = sm;
                    }
                }
                if (tamam) hedefler.Add(h);
            }
        }

        public static string AsilAd(string ad)
        {
            int i = ad.IndexOf(" (", System.StringComparison.Ordinal);
            return i >= 0 ? ad.Substring(0, i) : ad;
        }

        /// <summary>Saydama geçerken o anki (bölge renkli) malzemeleri ve renklerini saklar.</summary>
        static void Saydamlas(Hedef h)
        {
            h.saydamda = true;
            for (int i = 0; i < h.r.Length; i++)
            {
                var m = h.r[i].sharedMaterials;
                h.asil[i] = m;
                for (int k = 0; k < m.Length; k++)
                    h.renk[i][k] = m[k] != null && m[k].HasProperty(BaseColor) ? m[k].GetColor(BaseColor) : Color.white;
                h.r[i].sharedMaterials = h.saydam[i];
            }
        }

        /// <summary>
        /// Görüşü kapatabilecek nesneler: grupların (Camlar, Kayalar...) içine iner; yatayda 25 m'den küçük, 2,5 m'den
        /// yüksek her nesne bir aday olur (tüm alt parçalarıyla birlikte).
        /// </summary>
        public static void Topla(Transform kok, List<(Renderer[] r, Bounds kutu)> sonuc)
        {
            foreach (Transform t in kok)
            {
                var rs = t.GetComponentsInChildren<MeshRenderer>();
                if (rs.Length == 0) continue;
                var kutu = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) kutu.Encapsulate(rs[i].bounds);
                if (kutu.size.x > 25f || kutu.size.z > 25f)
                {
                    if (t.GetComponent<MeshRenderer>() == null) Topla(t, sonuc);
                    continue;
                }
                if (kutu.size.y < GorusKurallari.MinBoy) continue;
                sonuc.Add((rs, kutu));
            }
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            var run = RunManager.Instance;
            bool aktif = cam != null && run != null && run.Player != null && run.Started;
            Vector3 a = aktif ? cam.transform.position : Vector3.zero;
            Vector3 b = aktif ? run.Player.transform.position + Vector3.up * 1.2f : Vector3.zero;
            Vector3 smin = Vector3.Min(a, b) - Vector3.one * GorusKurallari.Pay, smax = Vector3.Max(a, b) + Vector3.one * GorusKurallari.Pay;

            if (aktif)
                foreach (var h in hedefler)
                {
                    if (h.saydamda) continue;
                    var k = h.kutu;
                    if (k.max.x < smin.x || k.min.x > smax.x || k.max.z < smin.z || k.min.z > smax.z || k.max.y < smin.y || k.min.y > smax.y) continue;
                    if (!GorusKurallari.KesiyorMu(a, b, k, GorusKurallari.Pay)) continue;
                    Saydamlas(h);
                    soluk.Add(h);
                }

            float dt = Time.unscaledDeltaTime;
            for (int j = soluk.Count - 1; j >= 0; j--)
            {
                var h = soluk[j];
                bool kesiyor = aktif && GorusKurallari.KesiyorMu(a, b, h.kutu, GorusKurallari.Pay);
                h.a = GorusKurallari.Yaklas(h.a, kesiyor ? GorusKurallari.Saydamlik : 1f, dt);
                if (!kesiyor && h.a >= 1f)
                {
                    Geri(h);
                    soluk.RemoveAt(j);
                    continue;
                }
                for (int i = 0; i < h.r.Length; i++)
                    for (int k = 0; k < h.renk[i].Length; k++)
                    {
                        var c = h.renk[i][k];
                        c.a *= h.a;
                        mpb.Clear();
                        mpb.SetColor(BaseColor, c);
                        h.r[i].SetPropertyBlock(mpb, k);
                    }
            }
        }

        static void Geri(Hedef h)
        {
            h.saydamda = false;
            h.a = 1f;
            for (int i = 0; i < h.r.Length; i++)
            {
                if (h.r[i] == null || h.asil[i] == null) continue;
                for (int k = 0; k < h.asil[i].Length; k++) h.r[i].SetPropertyBlock(null, k);
                h.r[i].sharedMaterials = h.asil[i];
            }
        }

        void OnDisable()
        {
            foreach (var h in soluk) Geri(h);
            soluk.Clear();
        }
    }
}
