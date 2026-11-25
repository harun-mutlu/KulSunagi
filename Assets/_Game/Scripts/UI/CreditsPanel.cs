using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>Jenerik: yukarı kayan emeği geçenler listesi. Esc / tık kapatır; liste bitince kendiliğinden kapanır.</summary>
    public sealed class CreditsPanel
    {
        const float Speed = 70f;
        static readonly Color Gold = new Color(1f, 0.8f, 0.4f);
        static readonly Color Head = new Color(1f, 0.6f, 0.3f);
        static readonly Color Body = new Color(0.86f, 0.86f, 0.9f);
        static readonly Color Muted = new Color(0.6f, 0.62f, 0.7f);

        /// <summary>(başlık, satırlar). Assets/_Game/Emegi_Gecenler.txt ile aynı tutulur.</summary>
        static readonly (string head, string[] lines)[] Sections =
        {
            ("Yapımcı ve Oyun Yönetmeni", new[] { "Harun" }),
            ("Tasarım, Kod ve Denge", new[] { "Harun ve Claude (Anthropic)" }),
            ("Karakterler ve İskelet Ordusu", new[] { "KayKit — Adventurers ve Skeletons", "Kay Lousberg · kaylousberg.com · CC0" }),
            ("Canavarlar", new[]
            {
                "\"Tarisland - Dragon (High Poly)\" — Doctor A. · CC-BY 4.0",
                "\"Armoured Spirit Bear\" — borisvdb · CC-BY 4.0",
                "\"Shadow Wolf Warlord Knight\" — Pigcraft · CC-BY 4.0",
                "\"Scorpion\" — anthonyvanoo · CC-BY 4.0",
                "\"Arahnid, multiped\" ve \"Arachnid, bug\" — stasbelyk13 · CC-BY 4.0",
                "<size=18>Sadeleştirildi, animasyonları düzenlendi, oyun için ölçeklendi.</size>",
            }),
            ("Müzik", new[]
            {
                "\"Epic Boss Battle\" — Juhani Junkala (SubspaceAudio) · CC0",
                "\"Battle Theme A\" — cynicmusic · CC0",
                "\"Dark Shrine Loop\" — qubodup (yd'nin \"Shrine\" parçasından) · CC0",
            }),
            ("Ses Efektleri", new[]
            {
                "RPG Sounds, Interface Sounds, Music Jingles — Kenney · kenney.nl · CC0",
                "20 Sword Sound Effects — StarNinjas · CC0",
                "75 CC0 breaking/falling/hit sfx — OpenGameArt.org",
                "Şimşek, şok ve uyarı sesleri — oyun için sentezlendi",
            }),
            ("Yazı Tipleri", new[] { "Cinzel — Natanael Gama · OFL", "Nunito — Vernon Adams · OFL" }),
            ("Araçlar", new[] { "Unity 6 · Universal Render Pipeline", "Blender" }),
            ("Teşekkürler", new[] { "Sunakları yeniden yakan her oyuncuya." }),
        };

        readonly GameObject root;
        readonly RectTransform content;
        readonly InputAction back;
        float height, y;
        int closedFrame = -10;

        public bool IsOpen => root.activeSelf;
        public bool BlocksInput => IsOpen || Time.frameCount - closedFrame <= 1;
        public event Action Closed;

        public CreditsPanel(Transform parent)
        {
            var bg = UiFactory.Image("Jenerik", parent, new Color(0.01f, 0.012f, 0.02f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            root = bg.gameObject;
            var btn = root.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(Close);
            var mask = UiFactory.Rect("Maske", bg.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            mask.gameObject.AddComponent<RectMask2D>();
            content = UiFactory.Rect("Liste", mask, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-700, 0), new Vector2(700, 0));
            content.pivot = new Vector2(0.5f, 1f);

            float top = 0f;
            void Line(string text, int size, Color color, float gap, bool title = false)
            {
                var t = title
                    ? UiFactory.Title("S", content, text, size, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, top - size * 1.5f), new Vector2(0, top))
                    : UiFactory.Text("S", content, text, size, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, top - size * 1.5f), new Vector2(0, top), FontStyle.Normal);
                t.color = color;
                t.supportRichText = true;
                top -= size * 1.5f + gap;
            }
            Line("KÜL SUNAĞI", 96, Gold, 10f, title: true);
            Line("küllerin içinden yüksel", 26, Head, 120f);
            foreach (var (head, lines) in Sections)
            {
                Line(head.ToUpperInvariant(), 26, Head, 10f, title: true);
                foreach (var l in lines) Line(l, 24, Body, 6f);
                top -= 70f;
            }
            Line("Bu oyun kişisel bir projedir; satılmaz, yayımlanmaz.", 20, Muted, 200f);
            Line("Sunaklar yanıyor.", 40, Gold, 0f, title: true);
            height = -top;
            content.sizeDelta = new Vector2(1400f, height);

            UiFactory.Text("Ipucu", bg.transform, "Esc / tık: kapat", 18, TextAnchor.LowerRight, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-400, 20), new Vector2(-30, 50), FontStyle.Normal).color = Muted;
            back = new InputAction(binding: "<Keyboard>/escape");
            back.AddBinding("<Gamepad>/buttonEast");
            back.Enable();
            root.SetActive(false);
        }

        public void Open()
        {
            y = 0f;
            content.anchoredPosition = Vector2.zero;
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

        public void Update(float udt)
        {
            if (!IsOpen) return;
            if (back.WasPressedThisFrame()) { Close(); return; }
            float screen = ((RectTransform)root.transform).rect.height;
            y += Speed * udt;
            content.anchoredPosition = new Vector2(0f, y);
            if (y > screen + height) Close();
        }

        public void Dispose() => back.Dispose();
    }
}
