using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>
    /// Sağ üstte yuvarlak harita: arazi altlığı (HaritaDokusu), oyuncu (bakış yönüyle), sunaklar (taslak renkleri), sandıklar, elitler, boss ve yakındaki düşmanlar.
    /// Harita kameranın baktığı yön yukarı gelecek şekilde döner; böylece ekrandaki yönlerle aynıdır.
    /// </summary>
    public sealed class Minimap
    {
        const float Size = 230f;
        const float Radius = Size * 0.5f - 8f;
        const int MaxEnemyDots = 90;

        static readonly Color Bg = new Color(0.05f, 0.04f, 0.07f, 0.78f);
        static readonly Color EnemyCol = new Color(0.95f, 0.3f, 0.25f, 0.85f);
        static readonly Color EliteCol = new Color(1f, 0.55f, 0.15f);
        static readonly Color BossCol = new Color(1f, 0.15f, 0.25f);
        static readonly Color ChestCol = new Color(1f, 0.88f, 0.25f);

        readonly RectTransform root, content, player;
        readonly Image playerDot;
        readonly NoktaKatmani dots;
        readonly List<Vector3> chests = new List<Vector3>();
        readonly Sprite dot;
        readonly Text north;
        readonly GameObject kanKok;
        readonly Image kanHalka, kanGunes;
        readonly RawImage altlik;
        HaritaVerisi altlikHaritasi;

        /// <summary>Kan Ayı halkası: harita kapalıyken de görünür.</summary>
        public void KanAyiGuncelle(RunManager run)
        {
            bool on = KanAyi.Active && run != null && run.Started && !run.IsOver;
            if (kanKok.activeSelf != on) kanKok.SetActive(on);
            if (!on) return;
            kanHalka.fillAmount = KanAyi.LeftFraction;
            float k = KanAyi.Intensity;
            float nabiz = 0.85f + Mathf.Sin(Time.unscaledTime * 3f) * 0.15f;
            kanGunes.color = new Color(1f, 0.3f, 0.2f, k * nabiz);
            kanGunes.rectTransform.localScale = Vector3.one * (0.9f + 0.1f * nabiz);
            kanHalka.color = new Color(1f, 0.22f, 0.18f, Mathf.Max(0.35f, k));
        }

        public void SetVisible(bool v)
        {
            if (root.gameObject.activeSelf != v) root.gameObject.SetActive(v);
        }

        public Minimap(Transform parent, RunConfig cfg)
        {
            dot = cfg != null ? cfg.circleSoft : null;
            var pip = cfg != null ? cfg.pip : null;
            root = UiFactory.Rect("Minimap", parent, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Size - 24f, -Size - 160f), new Vector2(-24f, -160f));
            // Çerçeve + dairesel zemin
            UiFactory.Sprite("Hale", root, dot, new Color(0f, 0f, 0f, 0.55f), Vector2.zero, Vector2.one, new Vector2(-18, -18), new Vector2(18, 18));
            var bg = UiFactory.Sprite("Zemin", root, pip, Bg, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.type = Image.Type.Simple;
            var mask = bg.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            content = UiFactory.Rect("Icerik", bg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            // Arena sınırı halkası (koyu kenar)
            var edge = UiFactory.Sprite("Arena", content, pip, new Color(0.35f, 0.22f, 0.25f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-Radius, -Radius), new Vector2(Radius, Radius));
            edge.raycastTarget = false;
            // Harita altlığı: plato, rampa, dere, köprü, ağaç ve simgeler (taslaktaki gibi), harita verisinden üretilir
            var alt = UiFactory.Rect("ArenaIc", content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-Radius, -Radius), new Vector2(Radius, Radius));
            altlik = alt.gameObject.AddComponent<RawImage>();
            altlik.raycastTarget = false;
            AltligiYenile();
            var border = UiFactory.Sprite("Kenar", root, cfg != null ? cfg.cardBorder : null, new Color(0.85f, 0.65f, 0.35f, 0.0f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
            border.raycastTarget = false;
            // Kan Ayı: haritanın altında kırmızı güneş halkası, süre azaldıkça saat yönünde azalır (yazı yok)
            var kan = UiFactory.Rect("KanAyi", parent, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24f - Size * 0.5f - 34f, -Size - 160f - 86f), new Vector2(-24f - Size * 0.5f + 34f, -Size - 160f - 18f));
            kanKok = kan.gameObject;
            UiFactory.Sprite("Golge", kan, UiIcons.Disk, new Color(0.03f, 0.01f, 0.02f, 0.7f), Vector2.zero, Vector2.one, new Vector2(-6, -6), new Vector2(6, 6)).raycastTarget = false;
            var zeminHalka = UiFactory.Sprite("Zemin", kan, UiIcons.Halka, new Color(0.25f, 0.04f, 0.04f, 0.6f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            zeminHalka.raycastTarget = false;
            kanHalka = UiFactory.Sprite("Halka", kan, UiIcons.Halka, new Color(1f, 0.22f, 0.18f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            kanHalka.type = Image.Type.Filled;
            kanHalka.fillMethod = Image.FillMethod.Radial360;
            kanHalka.fillOrigin = (int)Image.Origin360.Top;
            kanHalka.fillClockwise = false;
            kanHalka.raycastTarget = false;
            kanGunes = UiFactory.Sprite("Gunes", kan, UiIcons.Disk, new Color(1f, 0.3f, 0.2f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-14, -14), new Vector2(14, 14));
            kanGunes.raycastTarget = false;
            kanKok.SetActive(false);

            north = UiFactory.Text("K", root, "K", 16, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-12, -12), new Vector2(12, 12));
            north.color = new Color(1f, 0.85f, 0.5f);

            player = UiFactory.Rect("Oyuncu", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-9, -9), new Vector2(9, 9));
            playerDot = UiFactory.Sprite("Nokta", player, pip, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            // Bakış yönü: küçük üçgen yerine öne uzanan ince çubuk
            UiFactory.Image("Yon", player, new Color(1f, 1f, 1f, 0.9f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-1.5f, 6f), new Vector2(1.5f, 20f));
            // Tüm noktalar tek bir çizimde (eskiden her biri ayrı Image'dı ve tuval her kare baştan dizilirdi)
            var dg = new GameObject("Noktalar", typeof(RectTransform), typeof(CanvasRenderer));
            dg.transform.SetParent(content, false);
            dots = dg.AddComponent<NoktaKatmani>();
            dots.sprite = dot;
            dots.atlas = MinimapIkonlari.Atlas;
            dots.rectTransform.sizeDelta = Vector2.zero;
            foreach (var g in root.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            // Ayrı tuval: harita her kare değişir, HUD'un geri kalanı yeniden dizilmesin
            root.gameObject.AddComponent<Canvas>();
        }

        static Vector2 MapPos(Vector3 world) => new Vector2(world.x, world.z) * (Radius / RunConfig.ArenaRadius);

        readonly List<NoktaKatmani.Nokta> isaretler = new List<NoktaKatmani.Nokta>();

        void Place(Vector3 world, Color c, float size, NoktaKatmani.Sekil sekil = NoktaKatmani.Sekil.Daire)
        {
            // Koyu kenar: işaretler düşman kalabalığından ve birbirinden ayrılsın
            var p = MapPos(world);
            isaretler.Add(new NoktaKatmani.Nokta { p = p, boy = size + 5f, renk = new Color(0.02f, 0.02f, 0.03f, Mathf.Min(0.9f, c.a)), sekil = sekil });
            isaretler.Add(new NoktaKatmani.Nokta { p = p, boy = size, renk = c, sekil = sekil });
        }

        /// <summary>Rozet: koyu kenarlı renkli daire, içinde koyu ikon (harita dönse de dik durur).</summary>
        void Rozet(Vector3 world, Color c, float size, int ikon)
        {
            var p = MapPos(world);
            isaretler.Add(new NoktaKatmani.Nokta { p = p, boy = size + 4f, renk = new Color(0.02f, 0.02f, 0.03f, Mathf.Min(0.9f, c.a)), sekil = NoktaKatmani.Sekil.Ikon, ikon = MinimapIkonlari.Rozet });
            isaretler.Add(new NoktaKatmani.Nokta { p = p, boy = size, renk = c, sekil = NoktaKatmani.Sekil.Ikon, ikon = MinimapIkonlari.Rozet });
            isaretler.Add(new NoktaKatmani.Nokta { p = p, boy = size * 0.74f, renk = new Color(0.07f, 0.05f, 0.05f, Mathf.Max(0.75f, c.a)), sekil = NoktaKatmani.Sekil.Ikon, ikon = (byte)ikon });
        }

        public static int AltarIkonu(Altar.AltarType t) => t switch
        {
            Altar.AltarType.Hazine => MinimapIkonlari.Mucevher,
            Altar.AltarType.Sinav => MinimapIkonlari.Kafatasi,
            Altar.AltarType.Miknatis => MinimapIkonlari.Miknatis,
            Altar.AltarType.Silah => MinimapIkonlari.Kilic,
            _ => MinimapIkonlari.Simsek,
        };

        /// <summary>Haritada her sunak türünün kendi rengi (sandık altınıyla karışmasın).</summary>
        public static Color AltarColor(Altar.AltarType t) => t switch
        {
            Altar.AltarType.Hazine => new Color(1f, 0.81f, 0.29f),
            Altar.AltarType.Sinav => new Color(1f, 0.3f, 0.3f),
            Altar.AltarType.Miknatis => new Color(0.29f, 0.72f, 1f),
            Altar.AltarType.Silah => new Color(1f, 0.54f, 0.16f),
            _ => new Color(0.69f, 0.49f, 1f),
        };

        /// <summary>Kapalı/kullanılmış sunak: rengi çoğu griye çekilmiş, koyu ve yarı saydam; açık olanla karışmaz.</summary>
        public static Color SonukRenk(Color c)
        {
            float g = (c.r + c.g + c.b) / 3f;
            var k = Color.Lerp(new Color(g, g, g), c, 0.35f) * 0.42f;
            return new Color(k.r, k.g, k.b, 0.7f);
        }

        /// <summary>Etkin haritanın altlığını üretir (portal geçişinde harita değişince yeniden).</summary>
        void AltligiYenile()
        {
            var agaclar = new List<Vector3>(); var kulubeler = new List<Vector3>();
            HaritaDokusu.SahnedenTopla(agaclar, kulubeler);
            var eski = altlik.texture;
            altlik.texture = HaritaDokusu.Uret(256, RunConfig.ArenaRadius, agaclar, kulubeler);
            altlikHaritasi = Zemin.Harita;
            if (eski != null) Object.Destroy(eski);
        }

        public void Update(RunManager run)
        {
            if (altlikHaritasi != Zemin.Harita) AltligiYenile();
            var cam = Camera.main;
            float yaw = cam != null ? cam.transform.eulerAngles.y : 0f;
            // Kameranın baktığı yön yukarı: harita -yaw kadar döner
            content.localRotation = Quaternion.Euler(0f, 0f, yaw);
            dots.donus = yaw;
            var pp = run.Player.transform.position;
            // Oyuncu merkezde değil, arenadaki gerçek yerinde
            Vector2 local = Rotate(MapPos(pp), yaw);
            player.anchoredPosition = local;
            float face = run.Player.transform.eulerAngles.y;
            player.localRotation = Quaternion.Euler(0f, 0f, yaw - face);
            float pulse = 0.8f + Mathf.Sin(Time.unscaledTime * 6f) * 0.2f;
            playerDot.color = new Color(1f, 1f, 1f, pulse);
            north.rectTransform.anchoredPosition = Rotate(new Vector2(0f, Radius - 10f), yaw);

            dots.Basla();
            isaretler.Clear();
            foreach (var a in Altar.All)
            {
                var c = AltarColor(a.type);
                bool sonuk = a.Used || !a.IsAwake;
                if (sonuk) c = SonukRenk(c);
                Rozet(a.transform.position, c, sonuk ? 19f : 25f, AltarIkonu(a.type));
            }
            if (ChestManager.Instance)
            {
                ChestManager.Instance.WaitingPositions(chests);
                foreach (var p in chests) Rozet(p, ChestCol * pulse + new Color(0, 0, 0, 1f), 23f, MinimapIkonlari.Sandik);
            }
            var rd = RegionDirector.Instance;
            if (rd != null && rd.PortalOpen) Rozet(rd.PortalPosition, RegionInfo.Palette(rd.NextRegion).accent * (0.8f + 0.2f * pulse) + new Color(0, 0, 0, 1f), 27f, MinimapIkonlari.Girdap);
            if (rd != null && rd.Spirit.Active) Place(rd.Spirit.Position, KayipRuh.Glow * pulse + new Color(0, 0, 0, 1f), 14f);
            var tc = EvrimTuccari.Instance;
            if (tc != null && tc.Burada) Rozet(tc.Konum, new Color(0.95f, 0.93f, 0.88f) * (0.85f + 0.15f * pulse) + new Color(0, 0, 0, 1f), 26f, MinimapIkonlari.Terazi);
            int e = 0;
            var enemies = EnemyManager.Instance;
            if (enemies != null)
            {
                foreach (var en in enemies.Active)
                {
                    if (EnemyRules.IsBoss(en.kind) || en.champion)
                    {
                        // Boss ve ara boss: kırmızı kurukafa rozeti, nabız gibi atan beyaz hale (ara boss biraz küçük)
                        float b = EnemyRules.IsBoss(en.kind) ? 30f : 24f;
                        isaretler.Add(new NoktaKatmani.Nokta { p = MapPos(en.pos), boy = (b + 10f) * pulse, renk = new Color(1f, 1f, 1f, 0.75f) });
                        Rozet(en.pos, BossCol, b, MinimapIkonlari.Kafatasi);
                        continue;
                    }
                    if (EnemyRules.IsElite(en.kind)) { Place(en.pos, EliteCol, 13f); continue; }
                    if (e >= MaxEnemyDots) continue;
                    var ep = en.pos;
                    if ((ep - pp).sqrMagnitude > 40f * 40f) continue;
                    e++;
                    dots.Ekle(MapPos(ep), 5f, EnemyCol);
                }
            }
            // İşaretler düşman noktalarının üstünde kalsın
            foreach (var n in isaretler) dots.Ekle(n);
            dots.Bitir();
        }

        static Vector2 Rotate(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
    }
}
