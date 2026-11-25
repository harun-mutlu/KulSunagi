using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>Başarımlar listesi: iki sütun, açılanlar altın, kapalılar soluk. Esc kapatır.</summary>
    public sealed class AchievementsPanel
    {
        public static readonly Color Gold = new Color(1f, 0.78f, 0.3f);
        static readonly Color Muted = new Color(0.62f, 0.66f, 0.75f);
        static readonly Color Locked = new Color(0.5f, 0.52f, 0.58f);

        readonly AchievementBook book;
        readonly GameObject root;
        readonly RectTransform box;
        readonly Text header;
        readonly InputAction back;
        int closedFrame = -10;

        public bool IsOpen => root.activeSelf;
        public bool BlocksInput => IsOpen || Time.frameCount - closedFrame <= 1;
        public event Action Closed;

        public AchievementsPanel(Transform parent, AchievementBook book)
        {
            this.book = book;
            var bg = UiFactory.Image("BasarimPaneli", parent, new Color(0.02f, 0.03f, 0.05f, 0.85f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            root = bg.gameObject;
            box = UiFactory.Box("Kutu", bg.transform, 0f, 0f, 1040f, 940f);
            var boxImg = box.gameObject.AddComponent<Image>();
            boxImg.color = new Color(0.07f, 0.072f, 0.09f, 1f);
            boxImg.raycastTarget = true;
            UiFactory.Image("UstCizgi", box, Gold, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), Vector2.zero);
            header = UiFactory.Title("Baslik", box, "BAŞARIMLAR", 46, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -88), new Vector2(0, -20));
            header.color = Gold;
            UiFactory.Text("Alt", box, "Her başarım bir kez Kül verir.", 18, TextAnchor.MiddleCenter,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -118), new Vector2(0, -90), FontStyle.Normal).color = Muted;
            var close = UiFactory.Button("Kapat", box, "Kapat", 26, Gold, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-130, 26), new Vector2(130, 80));
            close.onClick.AddListener(Close);
            UiFactory.Text("Ipucu", box, "Esc kapat", 18, TextAnchor.MiddleCenter,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 88), new Vector2(0, 112), FontStyle.Normal).color = Muted;
            back = new InputAction(binding: "<Keyboard>/escape");
            back.AddBinding("<Gamepad>/buttonEast");
            back.Enable();
            root.SetActive(false);
        }

        RectTransform list;

        void Build()
        {
            if (list != null) UnityEngine.Object.Destroy(list.gameObject);
            list = UiFactory.Rect("Liste", box, Vector2.zero, Vector2.one, new Vector2(32, 130), new Vector2(-32, -134));
            var all = AchievementInfo.All;
            int perCol = (all.Length + 1) / 2;
            for (int i = 0; i < all.Length; i++)
            {
                var a = all[i];
                int col = i / perCol, row = i % perCol;
                bool on = book.IsUnlocked(a);
                float top = -row * 84f;
                var aMin = new Vector2(col * 0.5f, 1f);
                var aMax = new Vector2(col * 0.5f + 0.5f, 1f);
                var bg = UiFactory.Image("B_" + a, list, on ? new Color(Gold.r, Gold.g, Gold.b, 0.09f) : new Color(1f, 1f, 1f, 0.03f), aMin, aMax, new Vector2(6, top - 76), new Vector2(-6, top));
                var t = bg.transform;
                UiFactory.Image("Serit", t, on ? Gold : new Color(1f, 1f, 1f, 0.12f), Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(4, 0));
                var title = UiFactory.Text("Ad", t, AchievementInfo.Title(a), 23, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(1, 1), new Vector2(18, 0), new Vector2(-130, -4));
                title.color = on ? Gold : new Color(0.85f, 0.86f, 0.9f);
                var desc = UiFactory.Text("Aciklama", t, AchievementInfo.Description(a), 17, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(1, 0.5f), new Vector2(18, 4), new Vector2(-130, 0), FontStyle.Normal);
                desc.color = on ? new Color(0.86f, 0.84f, 0.78f) : Locked;
                string progress = book.Progress(a);
                string right = on ? "AÇILDI" : (progress.Length > 0 ? progress + "\n" : "") + $"+{AchievementInfo.Reward(a)} Kül";
                var reward = UiFactory.Text("Odul", t, right, 18, TextAnchor.MiddleRight, new Vector2(1, 0), Vector2.one, new Vector2(-130, 0), new Vector2(-16, 0), on ? FontStyle.Bold : FontStyle.Normal);
                reward.color = on ? new Color(0.55f, 0.9f, 0.5f) : KulShopPanel.Ember;
            }
            header.text = $"BAŞARIMLAR  ·  {book.UnlockedCount}/{all.Length}";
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
