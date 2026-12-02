using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>
    /// Haritadaki tüm noktaları tek bir mesh olarak çizer. <see cref="atlas"/> verilirse MinimapIkonlari atlası kullanılır:
    /// Ikon şekli atlas hücresini çizer ve harita dönse de dik kalır (<see cref="donus"/>).
    /// </summary>
    public sealed class NoktaKatmani : MaskableGraphic
    {
        public enum Sekil : byte { Daire, Kare, Elmas, Ikon }
        public struct Nokta { public Vector2 p; public float boy; public Color32 renk; public Sekil sekil; public byte ikon; }

        public Sprite sprite;
        public Texture2D atlas;
        /// <summary>İçeriğin Z dönüşü (derece): ikonlar bunun tersine döner, ekranda dik kalır.</summary>
        public float donus;
        float oncekiDonus;
        readonly List<Nokta> noktalar = new List<Nokta>();
        readonly List<Nokta> onceki = new List<Nokta>();

        public override Texture mainTexture => atlas != null ? atlas : sprite != null ? sprite.texture : s_WhiteTexture;

        public void Basla() { onceki.Clear(); onceki.AddRange(noktalar); noktalar.Clear(); }
        public void Ekle(Vector2 p, float boy, Color c, Sekil sekil = Sekil.Daire) => noktalar.Add(new Nokta { p = p, boy = boy, renk = c, sekil = sekil });
        public void Ekle(Nokta n) => noktalar.Add(n);
        public void Ikon(Vector2 p, float boy, Color c, int ikon) => noktalar.Add(new Nokta { p = p, boy = boy, renk = c, sekil = Sekil.Ikon, ikon = (byte)ikon });

        /// <summary>Liste değiştiyse mesh'i yeniler.</summary>
        public void Bitir()
        {
            bool ayni = onceki.Count == noktalar.Count && oncekiDonus == donus;
            oncekiDonus = donus;
            for (int i = 0; ayni && i < noktalar.Count; i++)
            {
                var a = onceki[i]; var b = noktalar[i];
                ayni = a.p == b.p && a.boy == b.boy && a.sekil == b.sekil && a.ikon == b.ikon && a.renk.r == b.renk.r && a.renk.g == b.renk.g && a.renk.b == b.renk.b && a.renk.a == b.renk.a;
            }
            if (!ayni) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var uv = atlas != null ? MinimapIkonlari.Uv(0) : sprite != null ? UnityEngine.Sprites.DataUtility.GetOuterUV(sprite) : new Vector4(0, 0, 1, 1);
            var dolu = atlas != null ? (Vector4)MinimapIkonlari.DoluUv : new Vector4((uv.x + uv.z) * 0.5f, (uv.y + uv.w) * 0.5f);
            float dr = -donus * Mathf.Deg2Rad, dc = Mathf.Cos(dr), ds = Mathf.Sin(dr);
            var v = UIVertex.simpleVert;
            for (int i = 0; i < noktalar.Count; i++)
            {
                var n = noktalar[i];
                float h = n.boy * 0.5f;
                int b = vh.currentVertCount;
                v.color = n.renk;
                if (n.sekil == Sekil.Ikon)
                {
                    var iu = MinimapIkonlari.Uv(n.ikon);
                    // Köşeler içeriğin dönüşünün tersine döner: ikon ekranda dik
                    Vector3 K(float x, float y) => new Vector3(n.p.x + x * dc - y * ds, n.p.y + x * ds + y * dc);
                    v.position = K(-h, -h); v.uv0 = new Vector4(iu.x, iu.y); vh.AddVert(v);
                    v.position = K(-h, h); v.uv0 = new Vector4(iu.x, iu.w); vh.AddVert(v);
                    v.position = K(h, h); v.uv0 = new Vector4(iu.z, iu.w); vh.AddVert(v);
                    v.position = K(h, -h); v.uv0 = new Vector4(iu.z, iu.y); vh.AddVert(v);
                }
                else if (n.sekil == Sekil.Daire)
                {
                    v.position = new Vector3(n.p.x - h, n.p.y - h); v.uv0 = new Vector4(uv.x, uv.y); vh.AddVert(v);
                    v.position = new Vector3(n.p.x - h, n.p.y + h); v.uv0 = new Vector4(uv.x, uv.w); vh.AddVert(v);
                    v.position = new Vector3(n.p.x + h, n.p.y + h); v.uv0 = new Vector4(uv.z, uv.w); vh.AddVert(v);
                    v.position = new Vector3(n.p.x + h, n.p.y - h); v.uv0 = new Vector4(uv.z, uv.y); vh.AddVert(v);
                }
                else
                {
                    // Dolu şekil: dokunun ortasındaki dolu piksel; kare düz, elmas 45° döner
                    v.uv0 = dolu;
                    float k = n.sekil == Sekil.Elmas ? h * 1.25f : h * 0.85f;
                    if (n.sekil == Sekil.Elmas)
                    {
                        v.position = new Vector3(n.p.x, n.p.y - k); vh.AddVert(v);
                        v.position = new Vector3(n.p.x - k, n.p.y); vh.AddVert(v);
                        v.position = new Vector3(n.p.x, n.p.y + k); vh.AddVert(v);
                        v.position = new Vector3(n.p.x + k, n.p.y); vh.AddVert(v);
                    }
                    else
                    {
                        v.position = new Vector3(n.p.x - k, n.p.y - k); vh.AddVert(v);
                        v.position = new Vector3(n.p.x - k, n.p.y + k); vh.AddVert(v);
                        v.position = new Vector3(n.p.x + k, n.p.y + k); vh.AddVert(v);
                        v.position = new Vector3(n.p.x + k, n.p.y - k); vh.AddVert(v);
                    }
                }
                vh.AddTriangle(b, b + 1, b + 2);
                vh.AddTriangle(b + 2, b + 3, b);
            }
        }
    }
}
