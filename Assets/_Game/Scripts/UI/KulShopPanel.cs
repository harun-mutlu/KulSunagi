using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>Kül Sunağı: kalıcı geliştirmeler. ↑↓ seç, Enter al, Esc kapat. Satıra tıklamak da alır.</summary>
    public sealed class KulShopPanel
    {
        sealed class Row
        {
            public KulUpgrade id;
            public Image bg;
            public Text name, effect, pips, cost;
            public float flash;
        }

        public static readonly Color Ember = new Color(1f, 0.55f, 0.22f);
        static readonly Color Muted = new Color(0.66f, 0.71f, 0.8f);
        static readonly Color Done = new Color(0.55f, 0.9f, 0.5f);
        static readonly Color Poor = new Color(0.85f, 0.38f, 0.35f);

        readonly KulBank bank;
        readonly GameObject root;
        readonly RectTransform box;
        readonly Text balance;
        readonly List<Row> rows = new List<Row>();
        readonly InputAction up, down, buy, back;
        int focus, closedFrame = -10;
        float balancePunch;

        public bool IsOpen => root.activeSelf;
        public bool BlocksInput => IsOpen || Time.frameCount - closedFrame <= 1;
        public event Action Closed;

        public KulShopPanel(Transform parent, KulBank bank)
        {
            this.bank = bank;
            var bg = UiFactory.Image("KulSunagiPaneli", parent, new Color(0.02f, 0.03f, 0.05f, 0.85f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.raycastTarget = true;
            root = bg.gameObject;
            box = UiFactory.Box("Kutu", bg.transform, 0f, 0f, 980f, 850f);
            var boxImg = box.gameObject.AddComponent<Image>();
            boxImg.color = new Color(0.075f, 0.065f, 0.07f, 1f);
            boxImg.raycastTarget = true;
            UiFactory.Image("UstCizgi", box, Ember, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), Vector2.zero);
            UiFactory.Title("Baslik", box, "KÜL SUNAĞI", 48, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -88), new Vector2(0, -20)).color = Ember;
            UiFactory.Text("Alt", box, "Koşulardan topladığın kül kalıcı güç olur. Her koşunun başında uygulanır.", 18, TextAnchor.MiddleCenter,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -116), new Vector2(0, -90), FontStyle.Normal).color = Muted;
            balance = UiFactory.Text("Bakiye", box, "", 30, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -160), new Vector2(0, -120));

            foreach (var u in KulInfo.All) AddRow(u);

            UiFactory.Text("Ipucu", box, "↑ ↓ seç  ·  Enter al  ·  Esc kapat", 18, TextAnchor.MiddleCenter,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 92), new Vector2(0, 118), FontStyle.Normal).color = Muted;
            var close = UiFactory.Button("Kapat", box, "Kapat", 26, Ember, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-130, 26), new Vector2(130, 80));
            close.onClick.AddListener(Close);

            up = Key("<Keyboard>/upArrow", "<Keyboard>/w");
            down = Key("<Keyboard>/downArrow", "<Keyboard>/s");
            buy = Key("<Keyboard>/enter", "<Keyboard>/space");
            buy.AddBinding("<Gamepad>/buttonSouth");
            back = Key("<Keyboard>/escape", "<Gamepad>/buttonEast");
            root.SetActive(false);
        }

        static InputAction Key(string a, string b)
        {
            var act = new InputAction(binding: a);
            act.AddBinding(b);
            act.Enable();
            return act;
        }

        void AddRow(KulUpgrade u)
        {
            int index = rows.Count;
            float top = -176f - index * 58f;
            var r = new Row { id = u };
            r.bg = UiFactory.Image("Satir_" + u, box, new Color(1f, 1f, 1f, 0f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(36, top - 52), new Vector2(-36, top));
            r.bg.raycastTarget = true;
            var t = r.bg.transform;
            r.name = UiFactory.Text("Ad", t, KulInfo.Title(u), 24, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(0, 1), new Vector2(20, 0), new Vector2(250, 0));
            r.effect = UiFactory.Text("Etki", t, "", 19, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(1, 1), new Vector2(256, 0), new Vector2(-300, 0), FontStyle.Normal);
            r.pips = UiFactory.Text("Seviye", t, "", 20, TextAnchor.MiddleCenter, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-300, 0), new Vector2(-160, 0), FontStyle.Normal);
            r.cost = UiFactory.Text("Bedel", t, "", 22, TextAnchor.MiddleRight, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-160, 0), new Vector2(-18, 0));
            var btn = r.bg.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { focus = index; Buy(); });
            var hover = r.bg.gameObject.AddComponent<CardHover>();
            hover.Changed = h => { if (h) focus = index; };
            rows.Add(r);
        }

        static string Pips(int rank, int max)
        {
            return $"{rank}/{max}";
        }

        void Buy()
        {
            var r = rows[focus];
            if (bank.TryBuy(r.id))
            {
                r.flash = 1f;
                balancePunch = 1f;
                GameAudio.Play("altar", 0.6f, 0.04f, 0.05f, 1.2f);
            }
            else GameAudio.Play("ui_hover", 0.5f, 0f, 0.05f, 0.6f);
            Refresh();
        }

        void Refresh()
        {
            balance.text = $"Kül: {bank.Balance}";
            foreach (var r in rows)
            {
                int rank = bank.Rank(r.id), max = KulInfo.MaxRank(r.id);
                bool maxed = rank >= max;
                r.effect.text = maxed
                    ? KulInfo.Effect(r.id, rank)
                    : rank == 0 ? "→ " + KulInfo.Effect(r.id, 1) : KulInfo.Effect(r.id, rank) + "  →  " + KulInfo.Effect(r.id, rank + 1);
                r.pips.text = Pips(rank, max);
                r.cost.text = maxed ? "TAMAM" : $"{bank.NextCost(r.id)} Kül";
                r.cost.color = maxed ? Done : bank.CanBuy(r.id) ? Ember : Poor;
            }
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
            Closed?.Invoke();
        }

        public void Update()
        {
            if (!IsOpen) return;
            float udt = Time.unscaledDeltaTime;
            if (back.WasPressedThisFrame()) { Close(); return; }
            if (up.WasPressedThisFrame()) { focus = (focus + rows.Count - 1) % rows.Count; GameAudio.Play("ui_hover", 0.4f, 0.03f); }
            if (down.WasPressedThisFrame()) { focus = (focus + 1) % rows.Count; GameAudio.Play("ui_hover", 0.4f, 0.03f); }
            if (buy.WasPressedThisFrame()) Buy();

            balancePunch = Mathf.MoveTowards(balancePunch, 0f, udt * 3f);
            balance.transform.localScale = Vector3.one * (1f + 0.12f * balancePunch);
            balance.color = Color.Lerp(new Color(1f, 0.85f, 0.6f), Color.white, balancePunch);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                bool on = i == focus;
                bool maxed = bank.IsMaxed(r.id);
                r.flash = Mathf.MoveTowards(r.flash, 0f, udt * 2.5f);
                var baseCol = on ? new Color(Ember.r, Ember.g, Ember.b, 0.08f + 0.05f * pulse) : new Color(1f, 1f, 1f, i % 2 == 0 ? 0.025f : 0f);
                r.bg.color = Color.Lerp(baseCol, new Color(1f, 0.7f, 0.35f, 0.35f), r.flash);
                r.name.color = on ? Ember : maxed ? Done : new Color(0.9f, 0.9f, 0.93f);
                r.effect.color = on ? Color.white : Muted;
                r.pips.color = maxed ? Done : new Color(1f, 0.72f, 0.4f);
            }
        }

        public void Dispose()
        {
            up.Dispose(); down.Dispose(); buy.Dispose(); back.Dispose();
        }
    }
}
