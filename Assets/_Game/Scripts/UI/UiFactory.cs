using UnityEngine;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>Koddan uGUI öğesi kurmak için küçük yardımcılar.</summary>
    public static class UiFactory
    {
        static Font font, titleFont;
        /// <summary>Gövde metni yazı tipi (Nunito); atanmamışsa yerleşik font.</summary>
        public static Font Font
        {
            get => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            set => font = value;
        }
        /// <summary>Başlık yazı tipi (Cinzel).</summary>
        public static Font TitleFont
        {
            get => titleFont != null ? titleFont : Font;
            set => titleFont = value;
        }

        public static Text Title(string name, Transform parent, string value, int size, TextAnchor anchor, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var t = Text(name, parent, value, size, anchor, anchorMin, anchorMax, offsetMin, offsetMax);
            t.font = TitleFont;
            return t;
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        public static RectTransform Fill(string name, Transform parent) => Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        public static Image Image(string name, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var img = Rect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text Text(string name, Transform parent, string value, int size, TextAnchor anchor, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, FontStyle style = FontStyle.Bold)
        {
            var t = Rect(name, parent, anchorMin, anchorMax, offsetMin, offsetMax).gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = value;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = anchor;
            t.color = Color.white;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.7f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        public static Button Button(string name, Transform parent, string label, int size, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var img = Image(name, parent, color, anchorMin, anchorMax, offsetMin, offsetMax);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => GameAudio.Play("ui_click", 0.6f, 0.03f));
            var colors = b.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            b.colors = colors;
            var t = Text("Yazi", img.transform, label, size, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(10, 6), new Vector2(-10, -6));
            t.color = new Color(0.1f, 0.06f, 0.02f);
            Object.Destroy(t.GetComponent<Shadow>());
            Bicimle(img);
            return b;
        }

        /// <summary>Düğme görünümü: üstten aşağı koyulaşan renk, koyu kenar, alt gölge, üstüne gelince hafif büyüme.</summary>
        public static void Bicimle(Image img)
        {
            // Geçiş rengi düğme rengiyle çarpılır: düğmenin rengini sonradan değiştiren kod bozulmaz
            var g = img.gameObject.AddComponent<UiGradient>();
            g.Set(Color.white, new Color(0.68f, 0.68f, 0.68f, 1f));
            var kenar = img.gameObject.AddComponent<Outline>();
            kenar.effectColor = new Color(0.05f, 0.03f, 0.02f, 0.85f);
            kenar.effectDistance = new Vector2(2f, -2f);
            var golge = img.gameObject.AddComponent<Shadow>();
            golge.effectColor = new Color(0f, 0f, 0f, 0.45f);
            golge.effectDistance = new Vector2(0f, -5f);
            img.gameObject.AddComponent<DugmeEfekti>();
        }

        /// <summary>Sprite'lı görüntü; dokuz dilimli sprite'lar (kart çerçeveleri) için sliced=true.</summary>
        public static Image Sprite(string name, Transform parent, Sprite sprite, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, bool sliced = false)
        {
            var img = Image(name, parent, color, anchorMin, anchorMax, offsetMin, offsetMax);
            img.sprite = sprite;
            if (sliced && sprite != null) img.type = UnityEngine.UI.Image.Type.Sliced;
            else img.preserveAspect = true;
            return img;
        }

        /// <summary>Merkeze göre konumlu kutu: (x, y) merkez, (w, h) boyut; ebeveynin ortasına çapalı.</summary>
        public static RectTransform Box(string name, Transform parent, float x, float y, float w, float h)
        {
            var c = new Vector2(0.5f, 0.5f);
            return Rect(name, parent, c, c, new Vector2(x - w / 2f, y - h / 2f), new Vector2(x + w / 2f, y + h / 2f));
        }

        /// <summary>Alanı kaydırılabilir yapar: içerik alandan uzunsa sağda kaydırma çubuğu belirir, tekerlek çalışır. İçerik kabını döndürür.</summary>
        public static RectTransform Kaydirilir(RectTransform col)
        {
            var view = Rect("Gorunum", col, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-16f, 0f));
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            var inner = Rect("Liste", view, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            inner.pivot = new Vector2(0.5f, 1f);

            var bar = Image("KaydirmaCubugu", col, new Color(1f, 1f, 1f, 0.06f), new Vector2(1, 0), new Vector2(1, 1), new Vector2(-8f, 0f), Vector2.zero);
            var area = Rect("Alan", bar.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handle = Image("Tutamak", area, new Color(1f, 0.78f, 0.3f, 0.65f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            handle.raycastTarget = true;
            var sb = bar.gameObject.AddComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            sb.handleRect = handle.rectTransform;
            sb.targetGraphic = handle;
            bar.raycastTarget = true;

            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = inner;
            sr.viewport = view;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 40f;
            sr.verticalScrollbar = sb;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return inner;
        }

        /// <summary>Kaydırılan içeriğin boyu: en alttaki öğenin y'si (negatif) kadar.</summary>
        public static void Boy(RectTransform inner, float lowestY)
        {
            inner.sizeDelta = new Vector2(0f, Mathf.Max(0f, -lowestY + 10f));
            inner.anchoredPosition = Vector2.zero;
        }

        /// <summary>Bir dönüşümün bütün çocuklarını yok eder (dinamik listeleri yeniden kurmak için).</summary>
        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Object.Destroy(t.GetChild(i).gameObject);
        }

        /// <summary>Soldan sağa dolan çubuk: dolgu görüntüsünün sağ çapası oranla değişir.</summary>
        public static void SetBar(Image fill, float fraction)
        {
            var rt = fill.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
        }
    }
}
