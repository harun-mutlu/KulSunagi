using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>Ayarlar paneli: ↑↓ satır seç, ←→ değiştir, Esc kapat. Fare ile ‹ › düğmeleri de çalışır.</summary>
    public sealed class SettingsPanel
    {
        sealed class Row
        {
            public Func<string> value;
            public Action<int> change;
            public Image bg;
            public Text label, valueText;
        }

        static readonly Color Gold = new Color(1f, 0.78f, 0.3f);
        static readonly Color Muted = new Color(0.66f, 0.71f, 0.8f);

        readonly GameObject root;
        readonly RectTransform box;
        readonly List<Row> rows = new List<Row>();
        readonly InputAction up, down, left, right, back;
        int focus, closedFrame = -10;

        public bool IsOpen => root.activeSelf;
        /// <summary>Panel açıkken ya da bu karede kapandıysa Esc/P başka yerde işlenmesin.</summary>
        public bool BlocksInput => IsOpen || Time.frameCount - closedFrame <= 1;
        public event Action Closed;

        public SettingsPanel(Transform parent)
        {
            var bg = UiFactory.Image("AyarlarPaneli", parent, new Color(0.02f, 0.03f, 0.05f, 0.82f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            root = bg.gameObject;
            box = UiFactory.Box("Kutu", bg.transform, 0f, 0f, 820f, 760f);
            var boxImg = box.gameObject.AddComponent<Image>();
            boxImg.color = new Color(0.07f, 0.075f, 0.1f, 1f);
            boxImg.raycastTarget = true;
            UiFactory.Image("UstCizgi", box, Gold, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), Vector2.zero);
            UiFactory.Title("Baslik", box, "AYARLAR", 48, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -92), new Vector2(0, -22)).color = Gold;

            Add("Ana ses", () => Pct(GameSettings.MasterVolume), d => GameSettings.MasterVolume = GameSettings.StepVolume(GameSettings.MasterVolume, d));
            Add("Müzik", () => Pct(GameSettings.MusicVolume), d => GameSettings.MusicVolume = GameSettings.StepVolume(GameSettings.MusicVolume, d));
            Add("Efekt sesleri", () => Pct(GameSettings.SfxVolume), d => GameSettings.SfxVolume = GameSettings.StepVolume(GameSettings.SfxVolume, d));
            Add("Ekran sarsıntısı", () => GameSettings.ShakeNames[GameSettings.Shake], d => GameSettings.Shake = GameSettings.Cycle(GameSettings.Shake, 3, d));
            Add("Hasar sayıları", () => OnOff(GameSettings.DamageNumbers), d => GameSettings.DamageNumbers = !GameSettings.DamageNumbers);
            Add("Mini harita", () => OnOff(GameSettings.Minimap), d => GameSettings.Minimap = !GameSettings.Minimap);
            Add("Grafik kalitesi", () => GameSettings.GraphicsNames[Mathf.Clamp(GameSettings.Graphics, 0, 1)], d => GameSettings.Graphics = GameSettings.Cycle(GameSettings.Graphics, 2, d));
            Add("Ekran", () => GameSettings.Fullscreen ? "Tam ekran" : "Pencere", d => GameSettings.Fullscreen = !GameSettings.Fullscreen);
            Add("Dikey eşitleme", () => OnOff(GameSettings.VSync), d => GameSettings.VSync = !GameSettings.VSync);
            Add("FPS göstergesi", () => OnOff(GameSettings.ShowFps), d => GameSettings.ShowFps = !GameSettings.ShowFps);

            UiFactory.Text("Ipucu", box, "↑ ↓ seç  ·  ← → değiştir  ·  Esc kapat", 18, TextAnchor.MiddleCenter,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 96), new Vector2(0, 122), FontStyle.Normal).color = Muted;
            var close = UiFactory.Button("Kapat", box, "Kapat", 26, new Color(1f, 0.54f, 0.24f), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-130, 28), new Vector2(130, 82));
            close.onClick.AddListener(Close);

            up = Key("<Keyboard>/upArrow", "<Keyboard>/w");
            down = Key("<Keyboard>/downArrow", "<Keyboard>/s");
            left = Key("<Keyboard>/leftArrow", "<Keyboard>/a");
            right = Key("<Keyboard>/rightArrow", "<Keyboard>/d");
            back = Key("<Keyboard>/escape", "<Gamepad>/buttonEast");
            root.SetActive(false);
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

        void Add(string label, Func<string> value, Action<int> change)
        {
            int index = rows.Count;
            float top = -112f - index * 52f;
            var r = new Row { value = value, change = change };
            r.bg = UiFactory.Image("Satir_" + label, box, new Color(1f, 1f, 1f, 0f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, top - 46), new Vector2(-40, top));
            r.bg.raycastTarget = true;
            var t = r.bg.transform;
            r.label = UiFactory.Text("Ad", t, label, 24, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(0.55f, 1), new Vector2(22, 0), Vector2.zero, FontStyle.Normal);
            r.valueText = UiFactory.Text("Deger", t, "", 24, TextAnchor.MiddleCenter, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-250, 0), new Vector2(-58, 0));
            var minus = UiFactory.Button("Azalt", t, "<", 26, new Color(0.3f, 0.32f, 0.4f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-296, -19), new Vector2(-254, 19));
            var plus = UiFactory.Button("Arttir", t, ">", 26, new Color(0.3f, 0.32f, 0.4f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-54, -19), new Vector2(-12, 19));
            minus.GetComponentInChildren<Text>().color = Color.white;
            plus.GetComponentInChildren<Text>().color = Color.white;
            minus.onClick.AddListener(() => { focus = index; Change(-1); });
            plus.onClick.AddListener(() => { focus = index; Change(1); });
            var hover = r.bg.gameObject.AddComponent<CardHover>();
            hover.Changed = h => { if (h) focus = index; };
            rows.Add(r);
        }

        void Change(int dir)
        {
            rows[focus].change(dir);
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
            focus = 0;
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.SetActive(false);
            closedFrame = Time.frameCount;
            GameSettings.Save();
            Closed?.Invoke();
        }

        public void Update()
        {
            if (!IsOpen) return;
            if (back.WasPressedThisFrame()) { Close(); return; }
            if (up.WasPressedThisFrame()) { focus = (focus + rows.Count - 1) % rows.Count; GameAudio.Play("ui_hover", 0.4f, 0.03f); }
            if (down.WasPressedThisFrame()) { focus = (focus + 1) % rows.Count; GameAudio.Play("ui_hover", 0.4f, 0.03f); }
            if (left.WasPressedThisFrame()) Change(-1);
            if (right.WasPressedThisFrame()) Change(1);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
            for (int i = 0; i < rows.Count; i++)
            {
                bool on = i == focus;
                rows[i].bg.color = on ? new Color(Gold.r, Gold.g, Gold.b, 0.07f + 0.04f * pulse) : new Color(1f, 1f, 1f, i % 2 == 0 ? 0.025f : 0f);
                rows[i].label.color = on ? Gold : new Color(0.88f, 0.9f, 0.95f);
                rows[i].valueText.color = on ? Color.white : Muted;
            }
        }

        public void Dispose()
        {
            up.Dispose(); down.Dispose(); left.Dispose(); right.Dispose(); back.Dispose();
        }
    }
}
