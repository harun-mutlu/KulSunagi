using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>
    /// Ayarlar paneli, iki sayfa: Genel (ses, görüntü…) ve Kontroller (her eylemin tuşu değiştirilebilir).
    /// ↑↓ satır, ←→ değer, Enter seç, Esc geri/kapat. Fareyle satıra tıklamak ve ‹ › düğmeleri de çalışır.
    /// </summary>
    public sealed class SettingsPanel
    {
        sealed class Row
        {
            public Func<string> value;
            public Action<int> change;   // ←→ ile değişen satır
            public Action activate;      // Enter / tıklama
            public bool repeat;          // ←→ basılı tutulunca tekrarlar
            public Image bg;
            public Text label, valueText;
        }

        static readonly Color Gold = new Color(1f, 0.78f, 0.3f);
        static readonly Color Muted = new Color(0.66f, 0.71f, 0.8f);

        readonly GameObject root;
        readonly RectTransform box;
        readonly Text title, closeLabel, status;
        readonly GameObject genelPage, tusPage;
        readonly List<Row> genel = new List<Row>(), tuslar = new List<Row>();
        readonly Dictionary<Row, Eylem> rowEylem = new Dictionary<Row, Eylem>();
        readonly InputAction up, down, left, right, back, confirm;
        List<Row> rows;
        int focus, closedFrame = -10, listenFrame;
        Eylem? listening;
        float statusUntil, holdStart, nextRepeat;

        public bool IsOpen => root.activeSelf;
        /// <summary>Panel açıkken ya da bu karede kapandıysa Esc/P başka yerde işlenmesin.</summary>
        public bool BlocksInput => IsOpen || Time.frameCount - closedFrame <= 1;
        public event Action Closed;
        /// <summary>"Emeği geçenler" satırı (GameUI bağlar).</summary>
        public Action OpenCredits;

        public SettingsPanel(Transform parent)
        {
            var bg = UiFactory.Image("AyarlarPaneli", parent, new Color(0.02f, 0.03f, 0.05f, 0.82f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            root = bg.gameObject;
            box = UiFactory.Box("Kutu", bg.transform, 0f, 0f, 820f, 980f);
            var boxImg = box.gameObject.AddComponent<Image>();
            boxImg.color = new Color(0.07f, 0.075f, 0.1f, 1f);
            boxImg.raycastTarget = true;
            UiFactory.Image("UstCizgi", box, Gold, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), Vector2.zero);
            title = UiFactory.Title("Baslik", box, "AYARLAR", 48, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -92), new Vector2(0, -22));
            title.color = Gold;

            genelPage = UiFactory.Fill("Genel", box).gameObject;
            tusPage = UiFactory.Fill("Kontroller", box).gameObject;

            rows = genel;
            Add("Ana ses", () => Pct(GameSettings.MasterVolume), d => GameSettings.MasterVolume = GameSettings.StepVolume(GameSettings.MasterVolume, d));
            Add("Müzik", () => Pct(GameSettings.MusicVolume), d => GameSettings.MusicVolume = GameSettings.StepVolume(GameSettings.MusicVolume, d));
            Add("Efekt sesleri", () => Pct(GameSettings.SfxVolume), d => GameSettings.SfxVolume = GameSettings.StepVolume(GameSettings.SfxVolume, d));
            Add("Fare hassasiyeti", () => GameSettings.SensLabel(GameSettings.MouseSens), d => GameSettings.MouseSens = GameSettings.StepMouseSens(GameSettings.MouseSens, d, HeldFor));
            rows[rows.Count - 1].repeat = true;
            Add("Ekran sarsıntısı", () => GameSettings.ShakeNames[GameSettings.Shake], d => GameSettings.Shake = GameSettings.Cycle(GameSettings.Shake, 3, d));
            Add("Hasar sayıları", () => OnOff(GameSettings.DamageNumbers), d => GameSettings.DamageNumbers = !GameSettings.DamageNumbers);
            Add("Mini harita", () => OnOff(GameSettings.Minimap), d => GameSettings.Minimap = !GameSettings.Minimap);
            Add("Grafik kalitesi", () => GameSettings.GraphicsNames[(int)GameSettings.Quality], d => GameSettings.Graphics = GameSettings.Cycle(GameSettings.Graphics, GameSettings.GraphicsNames.Length, d));
            Add("Ekran", () => GameSettings.Fullscreen ? "Tam ekran" : "Pencere", d => GameSettings.Fullscreen = !GameSettings.Fullscreen);
            Add("Çözünürlük", () => GameSettings.ResolutionName, d => GameSettings.CycleResolution(d));
            Add("Dikey eşitleme", () => OnOff(GameSettings.VSync), d => GameSettings.VSync = !GameSettings.VSync);
            Add("FPS göstergesi", () => OnOff(GameSettings.ShowFps), d => GameSettings.ShowFps = !GameSettings.ShowFps);
            AddLink("Kontroller", () => ">", () => ShowPage(tuslar));
            AddLink("Emeği geçenler", () => ">", () => OpenCredits?.Invoke());
            AddLink("Oyunu sıfırla", () => ">", OnayAc);

            rows = tuslar;
            foreach (var e in Kontroller.Hepsi)
            {
                var eylem = e;
                var r = AddLink(Kontroller.Ad(e), () => listening == eylem ? "Bir tuşa bas…" : Kontroller.TusAdi(Kontroller.Yol(eylem)), () => Listen(eylem));
                rowEylem[r] = e;
            }
            AddLink("Varsayılana dön", () => "", () => { Kontroller.Sifirla(); Say("Tuşlar varsayılana döndü"); });

            status = UiFactory.Text("Durum", tusPage.transform, "", 20, TextAnchor.MiddleCenter,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(30, 92), new Vector2(-30, 122), FontStyle.Normal);
            status.color = Gold;

            var close = UiFactory.Button("Kapat", box, "Kapat", 26, new Color(1f, 0.54f, 0.24f), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-130, 28), new Vector2(130, 82));
            closeLabel = close.GetComponentInChildren<Text>();
            close.onClick.AddListener(Back);

            up = Key("<Keyboard>/upArrow", "<Gamepad>/dpad/up");
            down = Key("<Keyboard>/downArrow", "<Gamepad>/dpad/down");
            left = Key("<Keyboard>/leftArrow", "<Gamepad>/dpad/left");
            right = Key("<Keyboard>/rightArrow", "<Gamepad>/dpad/right");
            back = Key("<Keyboard>/escape", "<Gamepad>/buttonEast");
            confirm = Key("<Keyboard>/enter", "<Gamepad>/buttonSouth");
            confirm.AddBinding("<Keyboard>/numpadEnter");
            OnayKur(bg.transform);
            root.SetActive(false);
        }

        // ---------- Oyunu sıfırla onayı ----------
        GameObject onay;
        Button onayEvet;
        Text onayEvetYazi;
        float onayAcildi;
        public bool OnayAcik => onay != null && onay.activeSelf;

        void OnayKur(Transform parent)
        {
            var perde = UiFactory.Image("SifirlaOnayi", parent, new Color(0f, 0f, 0f, 0.75f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            perde.raycastTarget = true;
            onay = perde.gameObject;
            var k = UiFactory.Box("Kutu", perde.transform, 0f, 0f, 700f, 330f);
            var img = k.gameObject.AddComponent<Image>();
            img.color = new Color(0.08f, 0.06f, 0.07f, 1f);
            UiFactory.Image("UstCizgi", k, new Color(1f, 0.3f, 0.25f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), Vector2.zero);
            UiFactory.Title("Baslik", k, "OYUNU SIFIRLA", 40, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -84), new Vector2(0, -20)).color = new Color(1f, 0.4f, 0.32f);
            UiFactory.Text("Aciklama", k, "Bütün Kül, Kül geliştirmeleri, başarımlar, rekorlar ve oyun geçmişi silinecek.\nBu geri alınamaz. Ayarların kalır.", 22, TextAnchor.MiddleCenter,
                new Vector2(0, 0), new Vector2(1, 1), new Vector2(30, 110), new Vector2(-30, -90), FontStyle.Normal).color = new Color(0.9f, 0.9f, 0.94f);
            var hayir = UiFactory.Button("Vazgec", k, "Vazgeç", 26, new Color(0.3f, 0.32f, 0.4f), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-290, 30), new Vector2(-30, 86));
            hayir.GetComponentInChildren<Text>().color = Color.white;
            hayir.onClick.AddListener(OnayKapat);
            onayEvet = UiFactory.Button("Sifirla", k, "Sıfırla", 26, new Color(0.75f, 0.18f, 0.15f), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(30, 30), new Vector2(290, 86));
            onayEvetYazi = onayEvet.GetComponentInChildren<Text>();
            onayEvetYazi.color = Color.white;
            onayEvet.onClick.AddListener(() =>
            {
                if (Time.unscaledTime - onayAcildi < IlerlemeSifirlama.OnayBekleme) return;
                IlerlemeSifirlama.OyundaSifirla();
                OnayKapat();
                Say("Oyun sıfırlandı");
                Sifirlandi?.Invoke();
            });
            onay.SetActive(false);
        }

        /// <summary>İlerleme sıfırlandı: Kül/başarım gösteren ekranlar kendini yenilesin.</summary>
        public event Action Sifirlandi;

        void OnayAc()
        {
            onay.SetActive(true);
            onay.transform.SetAsLastSibling();
            onayAcildi = Time.unscaledTime;
            OnayGuncelle();
        }

        void OnayKapat() { if (onay != null) onay.SetActive(false); }

        void OnayGuncelle()
        {
            float gecen = Time.unscaledTime - onayAcildi;
            onayEvetYazi.text = IlerlemeSifirlama.OnayYazisi(gecen);
            onayEvet.interactable = gecen >= IlerlemeSifirlama.OnayBekleme;
        }

        static string Pct(float v) => $"%{Mathf.RoundToInt(v * 100f)}";
        static string OnOff(bool v) => v ? "Açık" : "Kapalı";

        static InputAction Key(string a, string b)
        {
            var act = new InputAction(binding: a);
            act.AddBinding(b);
            act.Enable();
            return act;
        }

        /// <summary>←→ ne kadar süredir basılı (basılı değilse 0).</summary>
        float HeldFor => left.IsPressed() || right.IsPressed() ? Time.unscaledTime - holdStart : 0f;

        Transform Page => rows == genel ? genelPage.transform : tusPage.transform;

        Row NewRow(string label, Func<string> value, float step, float height)
        {
            var list = rows;
            int index = list.Count;
            float top = -112f - index * step;
            var r = new Row { value = value };
            r.bg = UiFactory.Image("Satir_" + label, Page, new Color(1f, 1f, 1f, 0f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, top - height), new Vector2(-40, top));
            r.bg.raycastTarget = true;
            var t = r.bg.transform;
            r.label = UiFactory.Text("Ad", t, label, 24, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(0.55f, 1), new Vector2(22, 0), Vector2.zero, FontStyle.Normal);
            var hover = r.bg.gameObject.AddComponent<CardHover>();
            hover.Changed = h => { if (h && listening == null) focus = index; };
            var click = r.bg.gameObject.AddComponent<Button>();
            click.transition = Selectable.Transition.None;
            click.onClick.AddListener(() => { if (listening != null) return; focus = index; if (r.activate != null) Activate(); else Change(1); });
            list.Add(r);
            return r;
        }

        void Add(string label, Func<string> value, Action<int> change)
        {
            var r = NewRow(label, value, 52f, 46f);
            r.change = change;
            int index = rows.Count - 1;
            var t = r.bg.transform;
            r.valueText = UiFactory.Text("Deger", t, "", 24, TextAnchor.MiddleCenter, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-250, 0), new Vector2(-58, 0));
            var minus = UiFactory.Button("Azalt", t, "<", 26, new Color(0.3f, 0.32f, 0.4f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-296, -19), new Vector2(-254, 19));
            var plus = UiFactory.Button("Arttir", t, ">", 26, new Color(0.3f, 0.32f, 0.4f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-54, -19), new Vector2(-12, 19));
            minus.GetComponentInChildren<Text>().color = Color.white;
            plus.GetComponentInChildren<Text>().color = Color.white;
            minus.onClick.AddListener(() => { focus = index; Change(-1); });
            plus.onClick.AddListener(() => { focus = index; Change(1); });
        }

        /// <summary>Enter/tıklama ile çalışan satır; sağda değer (tuş adı ya da ›).</summary>
        Row AddLink(string label, Func<string> value, Action activate)
        {
            bool tus = rows == tuslar;
            var r = NewRow(label, value, tus ? 46f : 52f, tus ? 40f : 46f);
            r.activate = activate;
            var t = r.bg.transform;
            if (tus && rowEylem != null && label != "Varsayılana dön")
            {
                // Tuş kapağı: değerin arkasında hafif çerçeve
                UiFactory.Image("Kapak", t, new Color(1f, 1f, 1f, 0.06f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-262, -16), new Vector2(-12, 16)).raycastTarget = false;
            }
            r.valueText = UiFactory.Text("Deger", t, "", tus ? 22 : 28, TextAnchor.MiddleCenter, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-262, 0), new Vector2(-12, 0));
            return r;
        }

        void ShowPage(List<Row> page)
        {
            listening = null;
            rows = page;
            focus = 0;
            bool tus = page == tuslar;
            genelPage.SetActive(!tus);
            tusPage.SetActive(tus);
            title.text = tus ? "KONTROLLER" : "AYARLAR";
            closeLabel.text = tus ? "Geri" : "Kapat";
            status.text = "";
            GameAudio.Play("ui_hover", 0.5f, 0.03f);
            Refresh();
        }

        void Listen(Eylem e)
        {
            listening = e;
            listenFrame = Time.frameCount; // Enter'ın kendisi tuş sayılmasın
            status.text = "";
            Refresh();
        }

        void Say(string s)
        {
            status.text = s;
            statusUntil = Time.unscaledTime + 4f;
            Refresh();
        }

        void Activate()
        {
            rows[focus].activate?.Invoke();
            GameAudio.Play("ui_hover", 0.5f, 0.03f);
            Refresh();
        }

        void Change(int dir)
        {
            var r = rows[focus];
            if (r.change == null) { if (dir > 0 && rows == genel) Activate(); return; }
            r.change(dir);
            GameAudio.Play("ui_hover", 0.5f, 0.03f);
            GameSettings.Apply();
            Refresh();
        }

        void Refresh()
        {
            foreach (var r in rows) r.valueText.text = r.value();
        }

        public void Open()
        {
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            ShowPage(genel);
        }

        /// <summary>Kontroller sayfasındaysa Genel'e döner, değilse kapatır.</summary>
        void Back()
        {
            if (rows == tuslar) ShowPage(genel);
            else Close();
        }

        public void Close()
        {
            if (!IsOpen) return;
            listening = null;
            OnayKapat();
            root.SetActive(false);
            closedFrame = Time.frameCount;
            GameSettings.Save();
            Closed?.Invoke();
        }

        public void Update()
        {
            if (!IsOpen) return;
            if (OnayAcik)
            {
                // Onay penceresi açıkken yalnız Esc (vazgeç) çalışır; Enter bilerek sıfırlamaz
                OnayGuncelle();
                if (back.WasPressedThisFrame()) OnayKapat();
                return;
            }
            if (listening != null)
            {
                if (back.WasPressedThisFrame()) { listening = null; Refresh(); }
                else if (Time.frameCount != listenFrame)
                {
                    var path = Kontroller.BasilanTus();
                    if (path != null)
                    {
                        var e = listening.Value;
                        listening = null;
                        var swapped = Kontroller.Degistir(e, path);
                        if (swapped != null)
                            Say($"{Kontroller.TusAdi(path)} artık {Kontroller.Ad(e)}. {Kontroller.Ad(swapped.Value)} için {Kontroller.TusAdi(Kontroller.Yol(swapped.Value))} oldu");
                        else Refresh();
                        GameAudio.Play("ui_hover", 0.6f, 0.03f);
                    }
                }
            }
            else
            {
                if (back.WasPressedThisFrame()) { Back(); return; }
                if (up.WasPressedThisFrame()) { focus = (focus + rows.Count - 1) % rows.Count; GameAudio.Play("ui_hover", 0.4f, 0.03f); }
                if (down.WasPressedThisFrame()) { focus = (focus + 1) % rows.Count; GameAudio.Play("ui_hover", 0.4f, 0.03f); }
                if (left.WasPressedThisFrame() || right.WasPressedThisFrame()) { holdStart = Time.unscaledTime; nextRepeat = holdStart + 0.4f; }
                if (left.WasPressedThisFrame()) Change(-1);
                if (right.WasPressedThisFrame()) Change(1);
                if (rows[focus].repeat && (left.IsPressed() || right.IsPressed()) && Time.unscaledTime >= nextRepeat)
                {
                    nextRepeat = Time.unscaledTime + 0.06f;
                    Change(right.IsPressed() ? 1 : -1);
                }
                if (confirm.WasPressedThisFrame() && rows[focus].activate != null) Activate();
            }
            if (status.text.Length > 0 && Time.unscaledTime > statusUntil) status.text = "";

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
            for (int i = 0; i < rows.Count; i++)
            {
                bool on = i == focus;
                bool waiting = listening != null && rowEylem.TryGetValue(rows[i], out var re) && re == listening.Value;
                rows[i].bg.color = on ? new Color(Gold.r, Gold.g, Gold.b, 0.07f + 0.04f * pulse) : new Color(1f, 1f, 1f, i % 2 == 0 ? 0.025f : 0f);
                rows[i].label.color = on ? Gold : new Color(0.88f, 0.9f, 0.95f);
                rows[i].valueText.color = waiting ? new Color(Gold.r, Gold.g, Gold.b, 0.55f + 0.45f * pulse) : on ? Color.white : Muted;
            }
        }

        public void Dispose()
        {
            up.Dispose(); down.Dispose(); left.Dispose(); right.Dispose(); back.Dispose(); confirm.Dispose();
        }
    }
}
