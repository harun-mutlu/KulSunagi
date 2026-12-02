using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>Evrim Kitabı: her silahın ve pasifin evrim adı ve etkisi. Ana menüden ve duraklatmadan açılır, Esc kapatır.</summary>
    public sealed class EvrimKitabi
    {
        static readonly Color Gold = new Color(1f, 0.78f, 0.3f);
        static readonly Color Evo = new Color(1f, 0.55f, 0.95f);
        static readonly Color Muted = new Color(0.66f, 0.71f, 0.8f);

        readonly GameObject root;
        readonly RectTransform box;
        readonly InputAction back;
        RectTransform list;
        int closedFrame = -10;

        public bool IsOpen => root.activeSelf;
        public bool BlocksInput => IsOpen || Time.frameCount - closedFrame <= 1;
        public event Action Closed;

        public EvrimKitabi(Transform parent)
        {
            var bg = UiFactory.Image("EvrimKitabi", parent, new Color(0.02f, 0.03f, 0.05f, 0.85f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            root = bg.gameObject;
            box = UiFactory.Box("Kutu", bg.transform, 0f, 0f, 1320f, 1000f);
            var boxImg = box.gameObject.AddComponent<Image>();
            boxImg.color = new Color(0.07f, 0.072f, 0.09f, 1f);
            boxImg.raycastTarget = true;
            UiFactory.Image("UstCizgi", box, Evo, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), Vector2.zero);
            UiFactory.Title("Baslik", box, "EVRİM KİTABI", 46, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -88), new Vector2(0, -20)).color = Evo;
            UiFactory.Text("Alt", box, "En üst seviyedeki silah ya da pasif, Evrim Tüccarı'nda evrim hakkıyla evrimleşir.", 18, TextAnchor.MiddleCenter,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -118), new Vector2(0, -90), FontStyle.Normal).color = Muted;
            var close = UiFactory.Button("Kapat", box, "Kapat", 26, Gold, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-130, 26), new Vector2(130, 80));
            close.onClick.AddListener(Close);
            back = new InputAction(binding: "<Keyboard>/escape");
            back.AddBinding("<Gamepad>/buttonEast");
            back.Enable();
            root.SetActive(false);
        }

        void Build()
        {
            if (list != null) UnityEngine.Object.Destroy(list.gameObject);
            var cfg = RunManager.Instance != null ? RunManager.Instance.Config : null;
            list = UiFactory.Rect("Liste", box, Vector2.zero, Vector2.one, new Vector2(32, 104), new Vector2(-24, -134));
            var inner = UiFactory.Kaydirilir(list);
            float y = 0f;

            y = Baslik(inner, "SİLAHLAR", y);
            var silahlar = (SkillId[])Enum.GetValues(typeof(SkillId));
            for (int i = 0; i < silahlar.Length; i++)
            {
                var id = silahlar[i];
                Kart(inner, i, y, cfg != null ? cfg.SkillIcon(id) : null, SkillInfo.Title(id), EvolutionInfo.Title(id), EvolutionInfo.Description(id));
            }
            y -= (silahlar.Length + 1) / 2 * Step + 18f;

            y = Baslik(inner, "PASİFLER", y);
            int n = 0;
            foreach (PassiveId id in Enum.GetValues(typeof(PassiveId)))
            {
                if (!PlayerStats.Havuzda(id)) continue;
                Kart(inner, n++, y, cfg != null ? cfg.PassiveIcon(id) : null, UpgradeOption.PassiveTitle(id), PasifEvrimInfo.Title(id), PasifEvrimInfo.Description(id));
            }
            y -= (n + 1) / 2 * Step + 10f;
            UiFactory.Boy(inner, y);
        }

        const float Step = 108f;

        static float Baslik(RectTransform inner, string text, float y)
        {
            UiFactory.Title("Grup", inner, text, 26, TextAnchor.LowerLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(8, y - 40), new Vector2(0, y)).color = Gold;
            UiFactory.Image("Cizgi", inner, new Color(Gold.r, Gold.g, Gold.b, 0.35f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(6, y - 46), new Vector2(-6, y - 44));
            return y - 56f;
        }

        static void Kart(RectTransform inner, int i, float y, Sprite icon, string ad, string evrim, string etki)
        {
            int col = i % 2, row = i / 2;
            float top = y - row * Step;
            var bg = UiFactory.Image("Kart", inner, new Color(1f, 1f, 1f, 0.035f), new Vector2(col * 0.5f, 1f), new Vector2(col * 0.5f + 0.5f, 1f), new Vector2(6, top - (Step - 10f)), new Vector2(-6, top));
            var t = bg.transform;
            UiFactory.Image("Serit", t, new Color(Evo.r, Evo.g, Evo.b, 0.7f), Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(4, 0));
            if (icon != null) UiFactory.Sprite("Ikon", t, icon, Color.white, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, -34), new Vector2(82, 34));
            UiFactory.Text("Ad", t, $"{ad}  <color=#8A90A0>→</color>  <color=#FF8CF2>{evrim}</color>", 22, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(1, 1), new Vector2(96, -40), new Vector2(-12, -10)).supportRichText = true;
            UiFactory.Text("Etki", t, etki, 17, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(96, 6), new Vector2(-12, -44), FontStyle.Normal).color = new Color(0.84f, 0.86f, 0.92f);
        }

        public void Open()
        {
            Build();
            root.SetActive(true);
            root.transform.SetAsLastSibling();
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.SetActive(false);
            closedFrame = Time.frameCount;
            Closed?.Invoke();
        }

        public void Update()
        {
            if (IsOpen && back.WasPressedThisFrame()) Close();
        }

        public void Dispose() => back.Dispose();
    }
}
