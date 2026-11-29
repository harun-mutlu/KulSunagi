using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>Vurulan düşmanın üstünde yükselip sönen hasar sayıları.</summary>
    public sealed class DamageNumbers : MonoBehaviour
    {
        const int Max = 90;
        const float Life = 0.75f;

        public static DamageNumbers Instance { get; private set; }

        sealed class Num
        {
            public Text text;
            public RectTransform rt;
            public Vector3 world;
            public float time, baseSize;
        }

        readonly List<Num> active = new List<Num>();
        readonly Stack<Num> pool = new Stack<Num>();
        Transform canvas;
        Camera cam;

        void Awake()
        {
            Instance = this;
            var go = new GameObject("HasarSayilari", typeof(Canvas), typeof(CanvasScaler));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 5;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 0.5f;
            canvas = go.transform;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Show(Vector3 world, float amount, bool crit = false)
        {
            if (!GameSettings.DamageNumbers) return;
            Num n;
            if (pool.Count > 0) n = pool.Pop();
            else if (active.Count >= Max) { n = active[0]; active.RemoveAt(0); }
            else n = Create();

            bool big = amount >= 30f;
            n.text.text = crit ? Mathf.RoundToInt(amount) + "!" : Mathf.RoundToInt(amount).ToString();
            n.text.color = crit ? new Color(1f, 0.35f, 0.25f) : big ? new Color(1f, 0.85f, 0.3f) : Color.white;
            n.baseSize = crit ? 1.6f : big ? 1.35f : 1f;
            n.world = world + new Vector3(Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.2f, 0.2f));
            n.time = 0f;
            n.text.gameObject.SetActive(true);
            n.text.canvasRenderer.SetAlpha(1f);
            active.Add(n);
        }

        Num Create()
        {
            var t = UiFactory.Text("Sayi", canvas, "", 30, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-80, -25), new Vector2(80, 25));
            var outline = t.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
            return new Num { text = t, rt = t.rectTransform };
        }

        void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            float dt = Time.deltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var n = active[i];
                n.time += dt;
                n.world.y += 1.8f * dt * (1f - n.time / Life);
                var sp = cam.WorldToScreenPoint(n.world);
                bool visible = sp.z > 0f;
                n.text.enabled = visible;
                n.rt.position = sp;
                float pop = n.time < 0.1f ? Mathf.Lerp(1.6f, 1f, n.time / 0.1f) : 1f;
                n.rt.localScale = Vector3.one * pop * n.baseSize;
                // Saydamlık CanvasRenderer'dan: metin geometrisi her kare yeniden kurulmaz
                n.text.canvasRenderer.SetAlpha(Mathf.Clamp01(1f - (n.time - Life * 0.55f) / (Life * 0.45f)));
                if (n.time >= Life)
                {
                    n.text.gameObject.SetActive(false);
                    active.RemoveAt(i);
                    pool.Push(n);
                }
            }
        }
    }
}
