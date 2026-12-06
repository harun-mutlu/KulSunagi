using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>
    /// Güncelleme paneli (Harun 2026-12-06): ana menüdeki GÜNCELLE açar. İndirme sürerken dolan çubuk ve inen/toplam MB,
    /// bitince YENİDEN BAŞLAT; basınca oyun kapanır, güncelleme uygulanır ve oyun yeniden açılır. Esc paneli kapatır,
    /// indirme arkada sürer (menüdeki satır yüzdeyi gösterir, tıklanınca panel yeniden açılır).
    /// </summary>
    public sealed class GuncellemePaneli
    {
        static readonly Color Gold = new Color(1f, 0.78f, 0.3f);

        readonly GameObject root;
        readonly Text baslik, boyut;
        readonly Image dolgu;
        readonly Button yeniden, tekrar;
        readonly InputAction back;
        int closedFrame = -10;

        public bool IsOpen => root.activeSelf;
        public bool BlocksInput => IsOpen || Time.frameCount - closedFrame <= 1;
        public event Action Closed;

        public GuncellemePaneli(Transform parent)
        {
            var bg = UiFactory.Image("Guncelleme", parent, new Color(0.02f, 0.03f, 0.05f, 0.94f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            root = bg.gameObject;
            var box = UiFactory.Box("Kutu", bg.transform, 0f, 0f, 760f, 330f);
            var img = box.gameObject.AddComponent<Image>();
            img.color = new Color(0.07f, 0.072f, 0.09f, 1f);
            img.raycastTarget = true;
            UiFactory.Image("UstCizgi", box, Gold, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), Vector2.zero);
            baslik = UiFactory.Title("Baslik", box, "GÜNCELLEME", 42, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -90), new Vector2(0, -24));
            baslik.color = Gold;

            // İlerleme çubuğu: koyu yuva, içinde soldan dolan kor rengi
            var yuva = UiFactory.Image("Yuva", box, new Color(0f, 0f, 0f, 0.55f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300, -6), new Vector2(300, 22));
            dolgu = UiFactory.Image("Dolgu", yuva.transform, new Color(1f, 0.55f, 0.15f), Vector2.zero, new Vector2(0f, 1f), new Vector2(2, 2), new Vector2(-2, -2));
            dolgu.gameObject.AddComponent<UiGradient>().Set(new Color(1f, 0.82f, 0.4f), new Color(0.95f, 0.38f, 0.08f));
            boyut = UiFactory.Text("Boyut", box, "", 24, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300, -52), new Vector2(300, -14), FontStyle.Normal);
            boyut.color = new Color(0.86f, 0.87f, 0.92f);

            yeniden = UiFactory.Button("YenidenBaslat", box, "YENİDEN BAŞLAT", 28, Gold, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-170, 30), new Vector2(170, 92));
            yeniden.onClick.AddListener(Guncelleyici.YenidenBaslat);
            tekrar = UiFactory.Button("TekrarDene", box, "TEKRAR DENE", 28, Gold, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-170, 30), new Vector2(170, 92));
            tekrar.onClick.AddListener(Guncelleyici.Guncelle);

            back = new InputAction(binding: "<Keyboard>/escape");
            back.AddBinding("<Gamepad>/buttonEast");
            back.Enable();
            root.SetActive(false);
        }

        public void Open()
        {
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            Yenile();
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.SetActive(false);
            closedFrame = Time.frameCount;
            Closed?.Invoke();
        }

        static string Mb(long b) => (b / (1024f * 1024f)).ToString("0");

        void Yenile()
        {
            var d = Guncelleyici.Durum;
            baslik.text = string.IsNullOrEmpty(Guncelleyici.YeniSurum) ? "GÜNCELLEME" : "GÜNCELLEME " + Guncelleyici.YeniSurum;
            float oran = d == Guncelleyici.Hal.Indi ? 1f : Guncelleyici.Ilerleme;
            UiFactory.SetBar(dolgu, oran);
            long toplam = Guncelleyici.ToplamBayt;
            boyut.text = d switch
            {
                Guncelleyici.Hal.Hata => "İndirme yarıda kaldı",
                Guncelleyici.Hal.Iniyor when toplam <= 0 => "Hazırlanıyor",
                _ when toplam > 0 => $"{Mb(Math.Min(Guncelleyici.InenBayt, toplam))} / {Mb(toplam)} MB",
                _ => "",
            };
            yeniden.gameObject.SetActive(d == Guncelleyici.Hal.Indi);
            tekrar.gameObject.SetActive(d == Guncelleyici.Hal.Hata);
        }

        public void Update()
        {
            if (!IsOpen) return;
            if (back.WasPressedThisFrame()) { Close(); return; }
            Yenile();
        }

        public void Dispose() => back.Dispose();
    }
}
