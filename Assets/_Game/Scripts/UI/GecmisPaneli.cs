using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>Ana menüdeki "Geçmiş" sayfası: son 50 koşu, en yeni üstte. Kazanılanların süresi yeşil, ölünenlerin kırmızı; her modun en iyisinde ★.</summary>
    public sealed class GecmisPaneli
    {
        public static readonly Color Gold = new Color(1f, 0.78f, 0.3f);
        public static readonly Color Yesil = new Color(0.5f, 0.82f, 0.5f);
        public static readonly Color Kirmizi = new Color(0.88f, 0.44f, 0.44f);
        static readonly Color Soluk = new Color(0.66f, 0.71f, 0.8f);

        // Sütunlar: ad, sol kenar, genişlik
        static readonly (string ad, float x, float w)[] Sutun =
        {
            ("Tarih", 0f, 230f), ("Kahraman", 240f, 150f), ("Mod", 400f, 110f), ("Zorluk", 520f, 110f),
            ("Süre", 640f, 110f), ("Seviye", 760f, 90f), ("Düşman", 860f, 110f), ("Kül", 980f, 110f),
        };

        readonly GameObject root;
        readonly RectTransform box;
        readonly InputAction back;
        RectTransform list, inner;
        int closedFrame = -10;

        public bool IsOpen => root.activeSelf;
        public bool BlocksInput => IsOpen || Time.frameCount - closedFrame <= 1;
        public event Action Closed;

        public GecmisPaneli(Transform parent)
        {
            var bg = UiFactory.Image("Gecmis", parent, new Color(0.02f, 0.03f, 0.05f, 0.9f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            root = bg.gameObject;
            box = UiFactory.Box("Kutu", bg.transform, 0f, 0f, 1240f, 1000f);
            var img = box.gameObject.AddComponent<Image>();
            img.color = new Color(0.07f, 0.072f, 0.09f, 1f);
            img.raycastTarget = true;
            UiFactory.Image("UstCizgi", box, Gold, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), Vector2.zero);
            UiFactory.Title("Baslik", box, "GEÇMİŞ", 46, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -88), new Vector2(0, -20)).color = Gold;
            var head = UiFactory.Rect("Basliklar", box, new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -136), new Vector2(-40, -100));
            foreach (var s in Sutun)
                UiFactory.Text(s.ad, head, s.ad, 20, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(0, 1), new Vector2(s.x, 0), new Vector2(s.x + s.w, 0)).color = Gold;
            UiFactory.Image("Cizgi", box, new Color(1f, 0.78f, 0.3f, 0.25f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(50, -140), new Vector2(-40, -138));
            var close = UiFactory.Button("Kapat", box, "Kapat", 26, Gold, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-130, 26), new Vector2(130, 80));
            close.onClick.AddListener(Close);
            back = new InputAction(binding: "<Keyboard>/escape");
            back.AddBinding("<Gamepad>/buttonEast");
            back.Enable();
            root.SetActive(false);
        }

        void Build()
        {
            if (list == null)
            {
                list = UiFactory.Rect("Liste", box, Vector2.zero, Vector2.one, new Vector2(50, 104), new Vector2(-24, -146));
                inner = UiFactory.Kaydirilir(list);
            }
            UiFactory.Clear(inner);
            var kayitlar = KosuGecmisi.Yukle();
            if (kayitlar.Count == 0)
            {
                UiFactory.Text("Bos", inner, "Henüz oyun yok", 24, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -80), new Vector2(0, -20), FontStyle.Normal).color = Soluk;
                UiFactory.Boy(inner, -80f);
                return;
            }
            int enIyiBolum = KosuGecmisi.EnIyi(kayitlar, RunMode.Bolum), enIyiSonsuz = KosuGecmisi.EnIyi(kayitlar, RunMode.Sonsuz);
            var simdi = DateTime.Now;
            float y = 0f;
            for (int i = 0; i < kayitlar.Count; i++)
            {
                var k = kayitlar[i];
                var row = UiFactory.Rect("Satir", inner, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y - 38), new Vector2(0, y));
                if (i % 2 == 0) UiFactory.Image("Zemin", row, new Color(1f, 1f, 1f, 0.035f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                bool enIyi = i == enIyiBolum || i == enIyiSonsuz;
                string[] deger =
                {
                    KosuGecmisi.TarihSaat(simdi, k.Tarih), (enIyi ? "★ " : "") + CharacterInfo.Name(k.kahraman), KosuGecmisi.ModAdi(k.mod),
                    ZorlukKurallari.Ad(k.zorluk), KosuGecmisi.Sure(k.sure), k.seviye.ToString(), k.oldurme.ToString(), k.kul.ToString(),
                };
                for (int c = 0; c < Sutun.Length; c++)
                {
                    var t = UiFactory.Text(Sutun[c].ad, row, deger[c], 20, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(0, 1), new Vector2(10 + Sutun[c].x, 0), new Vector2(10 + Sutun[c].x + Sutun[c].w, 0), FontStyle.Normal);
                    t.color = c == 4 ? (k.kazandi ? Yesil : Kirmizi) : c == 1 && enIyi ? Gold : new Color(0.86f, 0.87f, 0.92f);
                }
                y -= 40f;
            }
            UiFactory.Boy(inner, y);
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
