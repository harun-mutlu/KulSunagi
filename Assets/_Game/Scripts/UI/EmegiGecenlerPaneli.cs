using System;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>Emeği geçenler (CC-BY lisansları oyun içinde görünsün diye). Metin Resources/Emegi_Gecenler.txt'ten okunur.</summary>
    public sealed class EmegiGecenlerPaneli
    {
        static readonly Color Gold = new Color(1f, 0.78f, 0.3f);

        readonly GameObject root;
        readonly RectTransform box;
        readonly InputAction back;
        RectTransform list;
        int closedFrame = -10;

        public bool IsOpen => root.activeSelf;
        public bool BlocksInput => IsOpen || Time.frameCount - closedFrame <= 1;
        public event Action Closed;

        public EmegiGecenlerPaneli(Transform parent)
        {
            var bg = UiFactory.Image("EmegiGecenler", parent, new Color(0.02f, 0.03f, 0.05f, 0.9f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            root = bg.gameObject;
            box = UiFactory.Box("Kutu", bg.transform, 0f, 0f, 1240f, 1000f);
            var img = box.gameObject.AddComponent<Image>();
            img.color = new Color(0.07f, 0.072f, 0.09f, 1f);
            img.raycastTarget = true;
            UiFactory.Image("UstCizgi", box, Gold, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), Vector2.zero);
            UiFactory.Title("Baslik", box, "EMEĞİ GEÇENLER", 46, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -88), new Vector2(0, -20)).color = Gold;
            var close = UiFactory.Button("Kapat", box, "Kapat", 26, Gold, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-130, 26), new Vector2(130, 80));
            close.onClick.AddListener(Close);
            back = new InputAction(binding: "<Keyboard>/escape");
            back.AddBinding("<Gamepad>/buttonEast");
            back.Enable();
            root.SetActive(false);
        }

        /// <summary>Başlık satırları (girintisiz) altın renkli ve kalın; ilk satır (dosya başlığı) atlanır.</summary>
        public static string Bicimle(string raw)
        {
            var sb = new StringBuilder();
            var lines = raw.Replace("\r", "").Split('\n');
            for (int i = 1; i < lines.Length; i++)
            {
                var l = lines[i];
                if (l.Trim().Length == 0) { sb.Append('\n'); continue; }
                if (!l.StartsWith(" ")) sb.Append("<color=#FFC74D><b>").Append(l).Append("</b></color>\n");
                else sb.Append(l.Trim()).Append('\n');
            }
            return sb.ToString().Trim('\n');
        }

        void Build()
        {
            if (list != null) return;
            list = UiFactory.Rect("Liste", box, Vector2.zero, Vector2.one, new Vector2(36, 104), new Vector2(-24, -110));
            var inner = UiFactory.Kaydirilir(list);
            var asset = Resources.Load<TextAsset>("Emegi_Gecenler");
            var t = UiFactory.Text("Metin", inner, asset != null ? Bicimle(asset.text) : "", 18, TextAnchor.UpperLeft,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(4, -10), new Vector2(-8, 0), FontStyle.Normal);
            t.supportRichText = true;
            t.color = new Color(0.86f, 0.87f, 0.92f);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            float h = t.preferredHeight + 20f;
            var rt = t.rectTransform;
            rt.offsetMin = new Vector2(4, -10 - h);
            UiFactory.Boy(inner, -h - 20f);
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
