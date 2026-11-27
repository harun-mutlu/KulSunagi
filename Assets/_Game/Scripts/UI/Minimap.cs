using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>
    /// Sağ üstte yuvarlak harita: tüm arena, oyuncu (bakış yönüyle), sunaklar, sandıklar, elitler, boss ve yakındaki düşmanlar.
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
        static readonly Color ChestCol = new Color(1f, 0.82f, 0.35f);

        readonly RectTransform root, content, player;
        readonly Image playerDot;
        readonly List<Image> enemyDots = new List<Image>();
        readonly List<Image> markers = new List<Image>();
        readonly List<Vector3> chests = new List<Vector3>();
        readonly Sprite dot;
        readonly Text north;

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
            var inner = UiFactory.Sprite("ArenaIc", content, pip, new Color(0.12f, 0.09f, 0.12f, 0.9f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-Radius + 3, -Radius + 3), new Vector2(Radius - 3, Radius - 3));
            inner.raycastTarget = false;
            var border = UiFactory.Sprite("Kenar", root, cfg != null ? cfg.cardBorder : null, new Color(0.85f, 0.65f, 0.35f, 0.0f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, sliced: true);
            border.raycastTarget = false;
            north = UiFactory.Text("K", root, "K", 16, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-12, -12), new Vector2(12, 12));
            north.color = new Color(1f, 0.85f, 0.5f);

            player = UiFactory.Rect("Oyuncu", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-9, -9), new Vector2(9, 9));
            playerDot = UiFactory.Sprite("Nokta", player, pip, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            // Bakış yönü: küçük üçgen yerine öne uzanan ince çubuk
            UiFactory.Image("Yon", player, new Color(1f, 1f, 1f, 0.9f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-1.5f, 6f), new Vector2(1.5f, 20f));
            foreach (var g in root.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }

        Image Dot(List<Image> list, int i, Transform parent)
        {
            while (list.Count <= i)
            {
                var img = UiFactory.Sprite("o", parent, dot, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-4, -4), new Vector2(4, 4));
                img.raycastTarget = false;
                list.Add(img);
            }
            var d = list[i];
            d.gameObject.SetActive(true);
            return d;
        }

        static Vector2 MapPos(Vector3 world) => new Vector2(world.x, world.z) * (Radius / RunConfig.ArenaRadius);

        void Place(Image img, Vector3 world, Color c, float size)
        {
            var rt = img.rectTransform;
            rt.anchoredPosition = MapPos(world);
            rt.sizeDelta = new Vector2(size, size);
            img.color = c;
            // Harita dönse de işaretler dik dursun
            rt.localRotation = Quaternion.Inverse(content.localRotation);
        }

        public void Update(RunManager run)
        {
            var cam = Camera.main;
            float yaw = cam != null ? cam.transform.eulerAngles.y : 0f;
            // Kameranın baktığı yön yukarı: harita -yaw kadar döner
            content.localRotation = Quaternion.Euler(0f, 0f, yaw);
            var pp = run.Player.transform.position;
            // Oyuncu merkezde değil, arenadaki gerçek yerinde
            Vector2 local = Rotate(MapPos(pp), yaw);
            player.anchoredPosition = local;
            float face = run.Player.transform.eulerAngles.y;
            player.localRotation = Quaternion.Euler(0f, 0f, yaw - face);
            float pulse = 0.8f + Mathf.Sin(Time.unscaledTime * 6f) * 0.2f;
            playerDot.color = new Color(1f, 1f, 1f, pulse);
            north.rectTransform.anchoredPosition = Rotate(new Vector2(0f, Radius - 10f), yaw);

            int m = 0;
            foreach (var a in Altar.All)
            {
                var c = a.Tint;
                if (a.Used || !a.IsAwake) c = new Color(c.r * 0.4f, c.g * 0.4f, c.b * 0.4f, 0.6f);
                Place(Dot(markers, m++, content), a.transform.position, c, a.Used || !a.IsAwake ? 9f : 14f);
            }
            if (ChestManager.Instance)
            {
                ChestManager.Instance.WaitingPositions(chests);
                foreach (var p in chests) Place(Dot(markers, m++, content), p, ChestCol * pulse + new Color(0, 0, 0, 1f), 15f);
            }
            var rd = RegionDirector.Instance;
            if (rd != null && rd.PortalOpen) Place(Dot(markers, m++, content), rd.PortalPosition, RegionInfo.Palette(rd.NextRegion).accent * pulse + new Color(0, 0, 0, 1f), 20f);
            if (rd != null && rd.Spirit.Active) Place(Dot(markers, m++, content), rd.Spirit.Position, new Color(0.6f, 0.95f, 1f) * pulse + new Color(0, 0, 0, 1f), 14f);
            int e = 0;
            var enemies = EnemyManager.Instance;
            if (enemies != null)
            {
                foreach (var en in enemies.Active)
                {
                    if (EnemyRules.IsBoss(en.kind)) { Place(Dot(markers, m++, content), en.transform.position, BossCol, 22f * pulse); continue; }
                    if (EnemyRules.IsElite(en.kind)) { Place(Dot(markers, m++, content), en.transform.position, EliteCol, 13f); continue; }
                    if (e >= MaxEnemyDots) continue;
                    var ep = en.transform.position;
                    if ((ep - pp).sqrMagnitude > 40f * 40f) continue;
                    Place(Dot(enemyDots, e++, content), ep, EnemyCol, 5f);
                }
            }
            for (int i = m; i < markers.Count; i++) markers[i].gameObject.SetActive(false);
            for (int i = e; i < enemyDots.Count; i++) enemyDots[i].gameObject.SetActive(false);
            // İşaretler düşman noktalarının üstünde kalsın
            for (int i = 0; i < m; i++) markers[i].transform.SetAsLastSibling();
        }

        static Vector2 Rotate(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
    }
}
