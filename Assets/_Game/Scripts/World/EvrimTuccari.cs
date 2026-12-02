using System;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// Gezen Evrim Tüccarı: 3:00'te ve sonra her 3 dakikada bir oyuncudan uzak, düz bir yerde belirir, 90 sn kalır.
    /// Yanına gidip Etkileşim tuşuna basınca evrim penceresi açılır.
    /// </summary>
    public sealed class EvrimTuccari : MonoBehaviour
    {
        public static EvrimTuccari Instance { get; private set; }
        public static event Action Geldi;
        public static event Action Gitti;

        /// <summary>Modelin dünyadaki boyu (pug ~0,7 m uzunluğunda gelir).</summary>
        const float Olcek = 3.3f;
        static readonly Color Isik = new Color(1f, 0.97f, 0.9f);

        GameObject govde;
        Transform model;
        Light lamba;
        Vector3 pos;
        int sonGelis = -1;
        float kalan, halkaSayac;
        RegionDirector bagliBolge;

        public bool Burada => govde != null && govde.activeSelf;
        public Vector3 Konum => pos;
        public float Kalan => Burada ? kalan : 0f;

        /// <summary>Oyuncu pencereyi açabilecek kadar yakın mı.</summary>
        public bool Yakinda
        {
            get
            {
                var run = RunManager.Instance;
                if (!Burada || run == null || run.Player == null) return false;
                var p = run.Player.transform.position;
                float dx = p.x - pos.x, dz = p.z - pos.z;
                return dx * dx + dz * dz <= TuccarKurallari.EtkilesimYaricapi * TuccarKurallari.EtkilesimYaricapi;
            }
        }

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (bagliBolge != null) bagliBolge.RegionChanged -= OnRegion;
            if (Instance == this) Instance = null;
        }

        void OnRegion(RegionId _) { if (Burada) Git(sessiz: true); }

        void Update()
        {
            var run = RunManager.Instance;
            if (bagliBolge == null && RegionDirector.Instance != null) { bagliBolge = RegionDirector.Instance; bagliBolge.RegionChanged += OnRegion; }
            if (run == null || !run.Started || run.IsOver) { if (Burada) Git(sessiz: true); return; }
            if (RegionDirector.Instance != null && RegionDirector.Instance.Transitioning) return;
            if (run.IsPaused || Time.timeScale <= 0f) return;

            float t = run.Elapsed;
            int n = TuccarKurallari.Gelis(t);
            if (!Burada)
            {
                if (n >= 0 && n != sonGelis && TuccarKurallari.Burada(t) && !run.IsChoosing)
                {
                    sonGelis = n;
                    Gel(run, UzakYer(run.Player.transform.position), TuccarKurallari.KalanSure(t));
                }
                return;
            }

            kalan -= Time.deltaTime;
            if (kalan <= 0f) { Git(sessiz: false); return; }
            Canlandir(run);
            if (OtoOyuncu.Instance != null) BotHarca(run);
        }

        /// <summary>Teşhis: tüccarı oyuncunun birkaç metre önüne çağırır.</summary>
        public void Cagir()
        {
            var run = RunManager.Instance;
            if (run == null || run.Player == null) return;
            var pt = run.Player.transform;
            var p = RunConfig.ClampToArena(pt.position + pt.forward * 6f, 4f);
            sonGelis = Mathf.Max(sonGelis, TuccarKurallari.Gelis(run.Elapsed));
            Gel(run, p, TuccarKurallari.Kalma);
        }

        /// <summary>Oyuncudan 40–85 m uzakta, tepe dışında ve düz bir yer.</summary>
        static Vector3 UzakYer(Vector3 player)
        {
            Vector3 son = player;
            for (int i = 0; i < 40; i++)
            {
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float d = UnityEngine.Random.Range(TuccarKurallari.UzaklikMin, TuccarKurallari.UzaklikMax);
                var p = new Vector3(player.x + Mathf.Cos(a) * d, 0f, player.z + Mathf.Sin(a) * d);
                var c = RunConfig.ClampToArena(p, 8f);
                son = c;
                if ((c - p).sqrMagnitude > 0.01f) continue;
                if (!Zemin.PlatoDisinda(new Vector2(p.x, p.z), 4f)) continue;
                float h = Zemin.Yukseklik(p.x, p.z);
                bool duz = true;
                for (int k = 0; k < 4 && duz; k++)
                {
                    float b = k * Mathf.PI * 0.5f;
                    duz = Mathf.Abs(Zemin.Yukseklik(p.x + Mathf.Cos(b) * 2.5f, p.z + Mathf.Sin(b) * 2.5f) - h) < 0.5f;
                }
                if (duz) return p;
            }
            return son;
        }

        void Gel(RunManager run, Vector3 p, float sure)
        {
            if (govde == null) Kur(run.Config);
            pos = Zemin.Yere(p);
            kalan = sure;
            govde.transform.position = pos;
            var bak = run.Player.transform.position - pos; bak.y = 0f;
            if (bak.sqrMagnitude > 0.01f) govde.transform.rotation = Quaternion.LookRotation(bak.normalized, Vector3.up);
            govde.SetActive(true);
            OynatBekle();
            var fx = Effects.Instance;
            if (fx)
            {
                fx.Ring(pos + Vector3.up * 0.1f, 4f, Isik, 0.7f, 0.5f);
                fx.SparkCircle(pos + Vector3.up * 0.6f, 1.6f, Isik, 30);
                fx.LightFlash(pos + Vector3.up * 2f, Isik, 6f, 10f, 0.6f);
            }
            GameAudio.Play("sparkle", 0.7f, 0f, 0.2f, 0.8f);
            Geldi?.Invoke();
        }

        void Git(bool sessiz)
        {
            if (govde == null) return;
            if (!sessiz)
            {
                var fx = Effects.Instance;
                if (fx) { fx.SparkCircle(pos + Vector3.up * 0.6f, 1.6f, Isik, 24); fx.Ring(pos + Vector3.up * 0.1f, 3f, Isik, 0.5f, 0.4f); }
                GameAudio.Play("sparkle", 0.5f, 0f, 0.2f, 0.6f);
            }
            govde.SetActive(false);
            if (!sessiz) Gitti?.Invoke();
        }

        void Canlandir(RunManager run)
        {
            // Yakındaki oyuncuya döner
            var bak = run.Player.transform.position - pos; bak.y = 0f;
            if (bak.sqrMagnitude < 18f * 18f && bak.sqrMagnitude > 0.01f)
            {
                var hedef = Quaternion.LookRotation(bak.normalized, Vector3.up);
                govde.transform.rotation = Quaternion.Slerp(govde.transform.rotation, hedef, 1f - Mathf.Exp(-4f * Time.deltaTime));
            }
            float son = Mathf.Clamp01(kalan / 5f);
            lamba.intensity = (3.2f + Mathf.Sin(Time.time * 3f) * 0.6f) * son;
            halkaSayac -= Time.deltaTime;
            if (halkaSayac <= 0f && Effects.Instance)
            {
                halkaSayac = 1.4f;
                Effects.Instance.Ring(pos + Vector3.up * 0.08f, TuccarKurallari.EtkilesimYaricapi, new Color(1f, 1f, 1f, 0.6f), 0.9f, 0.25f);
            }
        }

        /// <summary>Test botu tüccarı göremez; bot oynarken haklar burada kendiliğinden harcanır.</summary>
        static void BotHarca(RunManager run)
        {
            while (run.EvrimHakki > 0)
            {
                var s = EvrimKurallari.HazirSilahlar(run.Skills, run.Stats);
                if (s.Count > 0) { run.Evrimlestir(s[0]); continue; }
                var p = EvrimKurallari.HazirPasifler(run.Stats);
                if (p.Count > 0) { run.Evrimlestir(p[0]); continue; }
                break;
            }
        }

        void Kur(RunConfig cfg)
        {
            govde = new GameObject("EvrimTuccari");
            if (cfg != null && cfg.tuccarModel != null)
            {
                var m = Instantiate(cfg.tuccarModel, govde.transform);
                model = m.transform;
                model.localPosition = Vector3.zero;
                model.localRotation = Quaternion.identity;
                model.localScale = Vector3.one * Olcek;
                foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
                if (cfg.tuccarMaterial != null)
                    foreach (var r in m.GetComponentsInChildren<Renderer>())
                    {
                        var mats = r.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++) mats[i] = cfg.tuccarMaterial;
                        r.sharedMaterials = mats;
                    }
                foreach (var r in m.GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = true;
            }
            else
            {
                var yedek = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(yedek.GetComponent<Collider>());
                yedek.transform.SetParent(govde.transform, false);
                yedek.transform.localPosition = Vector3.up;
                model = yedek.transform;
            }
            var l = new GameObject("Isik");
            l.transform.SetParent(govde.transform, false);
            l.transform.localPosition = Vector3.up * 3.8f;
            lamba = l.AddComponent<Light>();
            lamba.type = LightType.Point;
            lamba.color = Isik;
            lamba.range = 9f;
            lamba.intensity = 3.2f;
            lamba.shadows = LightShadows.None;
            govde.SetActive(false);
        }

        void OynatBekle()
        {
            var anim = govde.GetComponentInChildren<Animation>();
            if (anim == null) return;
            string sec = null;
            foreach (AnimationState st in anim)
            {
                string n = st.name;
                if (n.EndsWith("Idle") || n == "Idle") { sec = n; break; }
                if (sec == null && n.Contains("Idle")) sec = n;
            }
            if (sec == null) return;
            anim[sec].wrapMode = WrapMode.Loop;
            anim.Play(sec);
        }
    }
}
