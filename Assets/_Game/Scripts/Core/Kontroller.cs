using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KulSunagi
{
    /// <summary>Oyuncunun değiştirebildiği eylemler (Ayarlar → Kontroller).</summary>
    public enum Eylem { Ileri, Geri, Sol, Sag, Zipla, Atil, KulOfkesi, KameraSola, KameraSaga, Karakter, Duraklat, Etkilesim }

    /// <summary>
    /// Bütün oyun tuşları tek yerde. Her eylemin bir klavye/fare tuşu vardır (değiştirilebilir, PlayerPrefs'te saklanır);
    /// ok tuşları, Esc ve gamepad sabit ek bağlardır. Eylemi kullanan kod <see cref="Al"/> ya da <see cref="Hareket"/> ile
    /// paylaşılan InputAction'ı alır; tuş değişince bağ yerinde güncellenir, kimse yeniden kurmaz.
    /// </summary>
    public static class Kontroller
    {
        public static readonly Eylem[] Hepsi = (Eylem[])Enum.GetValues(typeof(Eylem));

        static readonly string[] varsayilan =
        {
            "<Keyboard>/w", "<Keyboard>/s", "<Keyboard>/a", "<Keyboard>/d",
            "<Keyboard>/space", "<Keyboard>/leftShift", "<Keyboard>/f",
            "<Keyboard>/q", "<Keyboard>/e", "<Keyboard>/tab", "<Keyboard>/p", "<Keyboard>/r",
        };

        static readonly string[] ad =
        {
            "İleri", "Geri", "Sol", "Sağ", "Zıpla", "Atıl", "Kül Öfkesi",
            "Kamerayı sola çevir", "Kamerayı sağa çevir", "Karakter paneli", "Duraklat", "Etkileşim",
        };

        static readonly Dictionary<string, string> ozelAd = new Dictionary<string, string>
        {
            { "space", "Boşluk" }, { "leftShift", "Sol Shift" }, { "rightShift", "Sağ Shift" },
            { "leftCtrl", "Sol Ctrl" }, { "rightCtrl", "Sağ Ctrl" }, { "leftAlt", "Sol Alt" }, { "rightAlt", "Sağ Alt" },
            { "tab", "Tab" }, { "enter", "Enter" }, { "backspace", "Geri sil" }, { "capsLock", "Caps Lock" },
            { "upArrow", "↑" }, { "downArrow", "↓" }, { "leftArrow", "←" }, { "rightArrow", "→" },
            { "backquote", "\"" }, { "minus", "-" }, { "equals", "=" }, { "comma", "," }, { "period", "." },
            { "slash", "/" }, { "backslash", "\\" }, { "semicolon", ";" }, { "quote", "'" },
            { "leftBracket", "[" }, { "rightBracket", "]" }, { "insert", "Insert" }, { "delete", "Delete" },
            { "home", "Home" }, { "end", "End" }, { "pageUp", "Page Up" }, { "pageDown", "Page Down" },
            { "middleButton", "Orta tık" }, { "rightButton", "Sağ tık" }, { "forwardButton", "Fare ileri" }, { "backButton", "Fare geri" },
        };

        public static string Varsayilan(Eylem e) => varsayilan[(int)e];
        public static string Ad(Eylem e) => ad[(int)e];
        public static string[] VarsayilanHarita() => (string[])varsayilan.Clone();

        /// <summary>Bağ yolunun ekranda görünen adı ("&lt;Keyboard&gt;/leftShift" → "Sol Shift").</summary>
        public static string TusAdi(string path)
        {
            if (string.IsNullOrEmpty(path)) return "Yok";
            int slash = path.LastIndexOf('/');
            string key = slash >= 0 ? path.Substring(slash + 1) : path;
            if (ozelAd.TryGetValue(key, out var s)) return s;
            if (key.StartsWith("digit")) return key.Substring(5);
            if (key.StartsWith("numpad")) return "Num " + key.Substring(6);
            if (key.Length == 1) return key.ToUpperInvariant();
            if (key.Length <= 3 && key[0] == 'f') return key.ToUpperInvariant(); // f1..f12
            return char.ToUpperInvariant(key[0]) + key.Substring(1);
        }

        /// <summary>Esc menüye, sol/sağ tık arayüz ve kamera sürüklemeye ayrılmış; yalnız klavye ve fare tuşları.</summary>
        public static bool Atanabilir(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            if (path == "<Keyboard>/escape" || path == "<Mouse>/leftButton" || path == "<Mouse>/rightButton") return false;
            return path.StartsWith("<Keyboard>/") || path.StartsWith("<Mouse>/");
        }

        public static string KayittanOku(string saved, Eylem e) => Atanabilir(saved) ? saved : Varsayilan(e);

        /// <summary>Tuşu eyleme atar; tuş başka eylemdeyse o eylem bu eylemin eski tuşunu alır. Yer değiştiren eylemi döner.</summary>
        public static Eylem? Ata(string[] map, Eylem e, string path)
        {
            Eylem? swapped = null;
            for (int i = 0; i < map.Length; i++)
                if (i != (int)e && map[i] == path) { map[i] = map[(int)e]; swapped = (Eylem)i; }
            map[(int)e] = path;
            return swapped;
        }

        // ---- Çalışma anı ----

        static string[] map;
        static InputAction hareket, kamera;
        static readonly Dictionary<Eylem, InputAction> eylemler = new Dictionary<Eylem, InputAction>();

        /// <summary>Herhangi bir tuş değişince (Ayarlar).</summary>
        public static event Action Degisti;

        static string Key(Eylem e) => "Ayar.Tus." + e;

        static void Hazirla()
        {
            if (map != null) return;
            map = new string[varsayilan.Length];
            foreach (var e in Hepsi) map[(int)e] = KayittanOku(PlayerPrefs.GetString(Key(e), ""), e);

            // Hareket: [0] 2DVector, [1-4] değiştirilebilir WASD; ardından sabit ok tuşları ve sol çubuk
            hareket = new InputAction("Hareket");
            hareket.AddCompositeBinding("2DVector")
                .With("Up", map[(int)Eylem.Ileri]).With("Down", map[(int)Eylem.Geri])
                .With("Left", map[(int)Eylem.Sol]).With("Right", map[(int)Eylem.Sag]);
            hareket.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            hareket.AddBinding("<Gamepad>/leftStick");
            hareket.Enable();

            // Kamera çevirme: [0] 1DAxis, [1] sola, [2] sağa; sabit sağ çubuk
            kamera = new InputAction("KameraCevir");
            kamera.AddCompositeBinding("1DAxis").With("Negative", map[(int)Eylem.KameraSola]).With("Positive", map[(int)Eylem.KameraSaga]);
            kamera.AddBinding("<Gamepad>/rightStick/x");
            kamera.Enable();

            Tek(Eylem.Zipla, "<Gamepad>/buttonSouth");
            Tek(Eylem.Atil, "<Gamepad>/buttonEast");
            Tek(Eylem.KulOfkesi, "<Gamepad>/buttonNorth");
            Tek(Eylem.Karakter, "<Gamepad>/select");
            Tek(Eylem.Duraklat, "<Keyboard>/escape", "<Gamepad>/start");
            Tek(Eylem.Etkilesim, "<Gamepad>/buttonWest");
        }

        static void Tek(Eylem e, params string[] extra)
        {
            var a = new InputAction(e.ToString(), binding: map[(int)e]);
            foreach (var x in extra) a.AddBinding(x);
            a.Enable();
            eylemler[e] = a;
        }

        /// <summary>WASD (+ oklar, sol çubuk) birleşik hareket.</summary>
        public static InputAction Hareket { get { Hazirla(); return hareket; } }
        /// <summary>Kamerayı Q/E (+ sağ çubuk) ile çevirme ekseni.</summary>
        public static InputAction KameraCevir { get { Hazirla(); return kamera; } }

        /// <summary>Tek tuşlu eylem (Zıpla, Atıl, Kül Öfkesi, Karakter paneli, Duraklat).</summary>
        public static InputAction Al(Eylem e)
        {
            Hazirla();
            return eylemler.TryGetValue(e, out var a) ? a : throw new ArgumentException(e + " tek tuşlu değil; Hareket/KameraCevir kullan");
        }

        public static string Yol(Eylem e) { Hazirla(); return map[(int)e]; }

        /// <summary>Tuşu atar (çakışırsa yer değiştirir), kaydeder ve bağları günceller.</summary>
        public static Eylem? Degistir(Eylem e, string path)
        {
            Hazirla();
            if (!Atanabilir(path)) return null;
            var swapped = Ata(map, e, path);
            Uygula();
            return swapped;
        }

        public static void Sifirla()
        {
            Hazirla();
            map = VarsayilanHarita();
            Uygula();
        }

        static void Uygula()
        {
            foreach (var e in Hepsi) PlayerPrefs.SetString(Key(e), map[(int)e]);
            PlayerPrefs.Save();
            hareket.ApplyBindingOverride(1, map[(int)Eylem.Ileri]);
            hareket.ApplyBindingOverride(2, map[(int)Eylem.Geri]);
            hareket.ApplyBindingOverride(3, map[(int)Eylem.Sol]);
            hareket.ApplyBindingOverride(4, map[(int)Eylem.Sag]);
            kamera.ApplyBindingOverride(1, map[(int)Eylem.KameraSola]);
            kamera.ApplyBindingOverride(2, map[(int)Eylem.KameraSaga]);
            foreach (var kv in eylemler) kv.Value.ApplyBindingOverride(0, map[(int)kv.Key]);
            Degisti?.Invoke();
        }

        /// <summary>Bu karede basılan ilk atanabilir klavye/fare tuşu (tuş bekleme ekranı için); yoksa null.</summary>
        public static string BasilanTus()
        {
            var kb = Keyboard.current;
            if (kb != null)
                foreach (var k in kb.allKeys)
                    if (k != null && k.wasPressedThisFrame)
                    {
                        var p = "<Keyboard>/" + k.name;
                        if (Atanabilir(p)) return p;
                    }
            var m = Mouse.current;
            if (m != null)
            {
                if (m.middleButton.wasPressedThisFrame) return "<Mouse>/middleButton";
                if (m.forwardButton.wasPressedThisFrame) return "<Mouse>/forwardButton";
                if (m.backButton.wasPressedThisFrame) return "<Mouse>/backButton";
            }
            return null;
        }
    }
}
