using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>Kart arayüzü görselleri: koddan üretilen çerçeve sprite'ları ve 3D modellerden fotoğraflanan ikonlar.</summary>
    public static class KartGorselleri
    {
        const string UiDir = "Assets/_Game/Data/UI";
        const string IconDir = "Assets/_Game/Data/UI/Ikonlar";
        const string Env = "Assets/_Game/Art/Environment";
        const string Icons = "Assets/_Game/Art/Icons";
        const string Mats = "Assets/_Game/Data/Materials";

        public static readonly string[] IconMaterials =
            { "IkonKirmizi", "IkonAltin", "IkonGumus", "IkonCam", "IkonKum", "IkonMavi", "IkonYesil", "IkonMor", "IkonAhsap", "IkonBeyaz", "IkonDeri" };

        public static void Kur(RunConfig config)
        {
            Directory.CreateDirectory(UiDir);
            Directory.CreateDirectory(IconDir);
            // Arayüz sprite'ları Kat kadar büyük üretilir, piksel/birim de aynı oranda artar:
            // 1080p'de boyut aynı kalır, 1440p/4K'da büyütülünce kenarlar bulanıklaşmaz.
            const int K = UiKat;
            config.cardFill = Sprite("kart_dolgu", 128 * K, 32 * K, RoundedRect(128 * K, 30 * K, 0f));
            config.cardBorder = Sprite("kart_kenar", 128 * K, 32 * K, RoundedRect(128 * K, 30 * K, 5f * K));
            config.cardGlow = Sprite("kart_parilti", 192 * K, 72 * K, Glow(192 * K, 48 * K, 30 * K));
            config.circleSoft = Sprite("daire_yumusak", 256 * K, 0, Radial(256 * K));
            config.shineBand = Sprite("isik_bandi", 128 * K, 0, Band(128 * K));
            config.pip = Sprite("nokta", 32 * K, 0, RoundedRect(32 * K, 16 * K, 0f));

            IkonMalzemeleri();
            config.skillIcons = new[]
            {
                Ikon("kivilcim", $"{Env}/KivilcimOku.fbx", new Vector3(10f, 90f, 35f)),
                Ikon("bicak", $"{Env}/Ruh_Kilici.fbx", new Vector3(0f, 25f, -35f)),
                Ikon("halka", $"{Icons}/Ikon_Sok.fbx", new Vector3(0f, 0f, 0f)),
                Ikon("yildirim", $"{Icons}/Ikon_Simsek.fbx", new Vector3(0f, 20f, 0f)),
                Esya("balta", "axe_1handed", "barbarian", new Vector3(0f, 0f, -35f)),
                Esya("hancer", "dagger", "rogue", new Vector3(0f, 0f, -40f)),
                Ikon("alev", $"{Env}/Mesale.fbx", new Vector3(0f, 25f, -20f)),
                Ikon("buz", $"{Env}/Kristal.fbx", new Vector3(0f, 40f, 15f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonMavi.mat")),
                Ikon("goktasi", $"{Env}/Kul_Kristali.fbx", new Vector3(35f, 20f, 40f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonAltin.mat")),
                Ikon("kasirga", $"{Icons}/Ikon_Halkalar.fbx", new Vector3(70f, 0f, 20f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonGumus.mat")),
                Ikon("zincir", $"{Icons}/Ikon_Simsek.fbx", new Vector3(0f, -25f, 30f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonKirmizi.mat")),
            };
            config.passiveIcons = new[]
            {
                Ikon("guc", $"{Icons}/Ikon_Kilic.fbx", new Vector3(0f, 25f, -30f)),
                Ikon("ceviklik", $"{Icons}/Ikon_Cizme.fbx", new Vector3(0f, 200f, 0f)),
                Ikon("genislik", $"{Icons}/Ikon_Halkalar.fbx", new Vector3(0f, 0f, 0f)),
                Ikon("seriel", $"{Icons}/Ikon_KumSaati.fbx", new Vector3(0f, 20f, 0f)),
                Ikon("dayaniklilik", $"{Icons}/Ikon_Kalp.fbx", new Vector3(0f, 15f, 0f)),
                Ikon("miknatis", $"{Icons}/Ikon_Miknatis.fbx", new Vector3(0f, 25f, -15f)),
                Esya("keskinlik", "dagger", "rogue", new Vector3(0f, 0f, 40f)),
                Esya("zirh", "shield_round_color", "knight", new Vector3(0f, 180f, 0f)),
                Ikon("yenilenme", $"{Icons}/Ikon_Iksir.fbx", new Vector3(0f, 20f, 0f)),
                Ikon("bilgelik", $"{Env}/Kristal.fbx", new Vector3(0f, 25f, 0f)),
                Ikon("talih", $"{Env}/Sunak_Kristal.fbx", new Vector3(0f, 30f, 0f)),
                Esya("atilganlik", "smokebomb", "rogue", new Vector3(0f, 30f, 0f)),
                Ikon("kanemici", $"{Icons}/Ikon_Kalp.fbx", new Vector3(0f, -25f, 15f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonKirmizi.mat")),
                Esya("devavcisi", "axe_2handed", "barbarian", new Vector3(0f, 180f, 35f)),
                Ikon("yaylanma", $"{Icons}/Ikon_Cizme.fbx", new Vector3(-25f, 200f, 0f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonMavi.mat")),
                Ikon("uzunatlayis", $"{Icons}/Ikon_Cizme.fbx", new Vector3(0f, 250f, -25f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonYesil.mat")),
                Ikon("ofkeatesi", $"{Icons}/Ikon_Alev.obj", new Vector3(0f, 0f, 0f), prep: go =>
                {
                    // Alt meshler: 0 dış alev (kırmızı), 1 çekirdek (altın)
                    var dis = AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonKirmizi.mat");
                    var ic = AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonAltin.mat");
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                        r.sharedMaterials = r.sharedMaterials.Length > 1 ? new[] { dis, ic } : new[] { r.name.Contains("Altin") ? ic : dis };
                }),
            };
            config.healIcon = Ikon("iksir", $"{Icons}/Ikon_Iksir.fbx", new Vector3(0f, 20f, 0f));
            var p = config.passiveIcons;
            config.itemIcons = new[]
            {
                Esya("e_kilic", "sword_2handed_color", "knight", new Vector3(0f, 0f, -40f)),
                Ikon("e_kalp", $"{Icons}/Ikon_Kalp.fbx", new Vector3(0f, -15f, 0f)),
                Esya("e_kitap", "spellbook_open", "mage", new Vector3(-35f, 0f, 0f)),
                Ikon("e_miknatis", $"{Icons}/Ikon_Miknatis.fbx", new Vector3(0f, -20f, 20f)),
                Ikon("e_cizme", $"{Icons}/Ikon_Cizme.fbx", new Vector3(0f, 160f, 0f)),
                Esya("e_ejder", "shield_spikes_color", "knight", new Vector3(0f, 180f, 0f)),
                Ikon("e_kumsaati", $"{Icons}/Ikon_KumSaati.fbx", new Vector3(0f, -20f, 8f)),
                Esya("e_asa", "staff", "mage", new Vector3(0f, 0f, -30f)),
                Esya("e_duman", "smokebomb", "rogue", new Vector3(0f, 30f, 0f)),
                Ikon("e_iksir", $"{Icons}/Ikon_Iksir.fbx", new Vector3(0f, -25f, 10f)),
                Esya("e_kupa", "mug_full", "barbarian", new Vector3(0f, 200f, 0f)),
                Esya("e_sadak", "quiver", "rogue", new Vector3(0f, 30f, -25f)),
                Esya("e_arbalet", "crossbow_1handed", "rogue", new Vector3(0f, 60f, -10f)),
                Esya("e_sans", "wand", "mage", new Vector3(0f, 0f, -35f)),
                Esya("e_ofke", "axe_2handed", "barbarian", new Vector3(0f, 0f, -30f)),
                Esya("e_koruyucu", "shield_badge_color", "knight", new Vector3(0f, 180f, 0f)),
                Ikon("e_kortasi", $"{Env}/Kul_Kristali.fbx", new Vector3(0f, 30f, 10f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonKirmizi.mat")),
                Ikon("e_kizildis", "Assets/_Game/Art/Items/dagger.fbx", new Vector3(0f, 0f, 140f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonKirmizi.mat")),
                Ikon("e_kanatli", $"{Icons}/Ikon_Cizme.fbx", new Vector3(-15f, 160f, 15f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonAltin.mat")),
                Esya("e_kemikzirh", "shield_round_color", "knight", new Vector3(0f, 150f, 25f)),
                Ikon("e_fener", $"{Env}/Mesale.fbx", new Vector3(0f, 25f, 10f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonAltin.mat")),
                Ikon("e_kemer", $"{Icons}/Ikon_Halkalar.fbx", new Vector3(60f, 0f, 0f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonDeri.mat")),
                Ikon("e_korkalbi", $"{Icons}/Ikon_Kalp.fbx", new Vector3(0f, 25f, -10f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonAltin.mat")),
                Ikon("e_firtina", $"{Icons}/Ikon_Simsek.fbx", new Vector3(0f, -20f, 15f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonMor.mat")),
                Ikon("e_muska", $"{Env}/Kul_Kristali.fbx", new Vector3(0f, -30f, -10f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonGumus.mat")),
                Ikon("e_golge", "Assets/_Game/Art/Items/smokebomb.fbx", new Vector3(0f, 30f, 0f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonMor.mat")),
                Ikon("e_buzkalbi", $"{Icons}/Ikon_Kalp.fbx", new Vector3(0f, -15f, 10f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonMavi.mat")),
                Ikon("e_kantasi", $"{Env}/Kul_Kristali.fbx", new Vector3(20f, 60f, -25f), AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/IkonKirmizi.mat")),
            };
            // Hasar, Can, Hız, Alan, Bekleme, Kritik, Tecrübe, Yenilenme, Zırh, Şans, Mıknatıs
            config.boonIcons = new[]
            {
                p[0], p[4], p[1], p[2], p[3],
                Esya("k_kritik", "dagger", "rogue", new Vector3(0f, 0f, 40f)),
                Ikon("k_tecrube", $"{Env}/Kristal.fbx", new Vector3(0f, 25f, 0f)),
                config.healIcon,
                Esya("k_zirh", "shield_round_color", "knight", new Vector3(0f, 180f, 0f)),
                Ikon("k_sans", $"{Env}/Sunak_Kristal.fbx", new Vector3(0f, 30f, 0f)),
                p[5],
            };
            config.characterPortraits = SahneKurucu.Kahramanlar.Select(k => Portre(k.material, k.fbx, SahneKurucu.KahramanMalzemesi(k.id), k.hide)).ToArray();
            EditorUtility.SetDirty(config);
        }

        // ---------- ikon malzemeleri ----------

        static void IkonMalzemeleri()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var colors = new (string n, Color c, float smooth, float metal, float emit)[]
            {
                ("IkonKirmizi", new Color(0.9f, 0.15f, 0.12f), 0.75f, 0f, 0.25f), ("IkonAltin", new Color(1f, 0.75f, 0.25f), 0.8f, 0.9f, 0.15f),
                ("IkonGumus", new Color(0.85f, 0.87f, 0.92f), 0.85f, 0.9f, 0.05f), ("IkonCam", new Color(0.7f, 0.9f, 1f), 0.95f, 0f, 0.2f),
                ("IkonKum", new Color(1f, 0.78f, 0.4f), 0.3f, 0f, 0.35f), ("IkonMavi", new Color(0.3f, 0.65f, 1f), 0.8f, 0f, 0.8f),
                ("IkonYesil", new Color(0.35f, 0.95f, 0.45f), 0.7f, 0f, 0.3f), ("IkonMor", new Color(0.7f, 0.4f, 1f), 0.7f, 0f, 0.6f),
                ("IkonAhsap", new Color(0.5f, 0.32f, 0.18f), 0.35f, 0f, 0f), ("IkonBeyaz", new Color(0.97f, 0.97f, 1f), 0.6f, 0f, 0.4f),
                ("IkonDeri", new Color(0.55f, 0.33f, 0.2f), 0.4f, 0f, 0f),
            };
            foreach (var (n, c, smooth, metal, emit) in colors)
            {
                var path = $"{Mats}/{n}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
                m.shader = lit;
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Smoothness", smooth);
                m.SetFloat("_Metallic", metal);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emit);
                EditorUtility.SetDirty(m);
            }
            foreach (var fbx in Directory.GetFiles(Icons, "*.fbx").Select(p => p.Replace('\\', '/')))
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
                imp.animationType = ModelImporterAnimationType.None;
                imp.importAnimation = false;
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                foreach (var n in IconMaterials.Concat(DunyaKurucu.MaterialNames))
                {
                    var m = AssetDatabase.LoadAssetAtPath<Material>($"{Mats}/{n}.mat");
                    if (m != null) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), m);
                }
                imp.SaveAndReimport();
            }
        }

        // ---------- ikon fotoğraflama ----------

        static Sprite Esya(string name, string fbx, string texture, Vector3 euler) =>
            Ikon(name, $"Assets/_Game/Art/Items/{fbx}.fbx", euler, SahneKurucu.EsyaMalzemesi(texture));

        /// <summary>Kahraman portresi: bekleme pozunda, gizli eşyalar kapalı, yüz kameraya dönük, üst gövde kadrajda.</summary>
        static Sprite Portre(string name, string fbx, Material mat, string[] hide) =>
            Ikon("portre_" + name.ToLowerInvariant(), fbx, new Vector3(0f, 165f, 0f), mat, go =>
            {
                SahneKurucu.GizliParcalariKapat(go, hide);
                // Humanoid kahramanların kendi klibi yok: UAL kütüphanesinin bekleme klibi
                var idle = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().FirstOrDefault(c => c.name == "Idle")
                           ?? AssetDatabase.LoadAllAssetsAtPath("Assets/_Game/Art/Characters/UAL1_Standard.fbx").OfType<AnimationClip>().FirstOrDefault(c => c.name == "Idle_Loop");
                if (idle != null) idle.SampleAnimation(go, 0.4f);
            }, zoom: 0.62f, lift: 0.55f);

        static Sprite Ikon(string name, string fbx, Vector3 euler, Material mat = null, System.Action<GameObject> prep = null, float zoom = 0.92f, float lift = 0f)
        {
            const int size = 512;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (prefab == null) { Debug.LogWarning("İkon modeli yok: " + fbx); return null; }
            var pru = new PreviewRenderUtility();
            try
            {
                pru.camera.clearFlags = CameraClearFlags.SolidColor;
                pru.camera.fieldOfView = 22f;
                pru.camera.nearClipPlane = 0.05f;
                pru.camera.farClipPlane = 100f;
                pru.lights[0].intensity = 1.25f;
                pru.lights[0].color = new Color(1f, 0.95f, 0.88f);
                pru.lights[0].transform.rotation = Quaternion.Euler(35f, -40f, 0f);
                pru.lights[1].intensity = 0.7f;
                pru.lights[1].color = new Color(0.55f, 0.65f, 1f);
                pru.lights[1].transform.rotation = Quaternion.Euler(-20f, 150f, 0f);
                pru.ambientColor = new Color(0.35f, 0.35f, 0.42f);

                var go = Object.Instantiate(prefab);
                go.transform.rotation = Quaternion.Euler(euler);
                if (mat != null) foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
                prep?.Invoke(go);
                pru.AddSingleGO(go);
                var rs = go.GetComponentsInChildren<Renderer>();
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                float radius = b.extents.magnitude;
                float dist = radius / Mathf.Sin(pru.camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * zoom;
                b.center += Vector3.up * b.extents.y * lift;

                pru.camera.transform.position = b.center + new Vector3(0f, 0.15f, -1f).normalized * dist;
                pru.camera.transform.LookAt(b.center);

                // Siyah ve beyaz zeminde iki kez çek: aradaki fark gerçek saydamlığı verir
                // (renk anahtarı mor/pembe nesneleri aşındırıyordu).
                var siyah = Cek(pru, size, Color.black);
                var beyaz = Cek(pru, size, Color.white);
                var px = new Color[siyah.Length];
                for (int i = 0; i < px.Length; i++)
                {
                    var k = siyah[i]; var w = beyaz[i];
                    float a = Mathf.Clamp01(1f - ((w.r - k.r) + (w.g - k.g) + (w.b - k.b)) / 3f);
                    px[i] = a < 0.004f ? new Color(0, 0, 0, 0) : new Color(Mathf.Clamp01(k.r / a), Mathf.Clamp01(k.g / a), Mathf.Clamp01(k.b / a), a);
                }
                px = DisHat(px, size, 5f, new Color(0.05f, 0.04f, 0.06f));
                var src = new Texture2D(size, size, TextureFormat.RGBA32, false);
                src.SetPixels(px);
                var path = $"{IconDir}/ikon_{name}.png";
                File.WriteAllBytes(path, src.EncodeToPNG());
                Object.DestroyImmediate(src);
                return Ice(path, 0, mip: true);
            }
            finally
            {
                pru.Cleanup();
            }
        }

        // ---------- prosedürel sprite'lar ----------

        static Sprite Sprite(string name, int size, int border, Color[] px)
        {
            var path = $"{UiDir}/{name}.png";
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return Ice(path, border, ppu: 100f * UiKat);
        }

        /// <summary>Önizleme kamerasını verilen zemin rengiyle çekip pikselleri döndürür.</summary>
        static Color[] Cek(PreviewRenderUtility pru, int size, Color zemin)
        {
            pru.camera.backgroundColor = zemin;
            pru.BeginStaticPreview(new Rect(0, 0, size, size));
            pru.camera.Render();
            var tex = pru.EndStaticPreview();
            var src = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
            var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            src.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = src.GetPixels();
            Object.DestroyImmediate(src);
            if (px.Length != size * size) System.Array.Resize(ref px, size * size);
            return px;
        }

        /// <summary>Saydam kenarın çevresine yumuşak koyu dış hat ekler (kart üstünde okunurluk).</summary>
        static Color[] DisHat(Color[] px, int size, float kalinlik, Color renk)
        {
            int r = Mathf.CeilToInt(kalinlik);
            var halo = new float[px.Length];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float best = 0f;
                    for (int dy = -r; dy <= r; dy++)
                    {
                        int yy = y + dy; if (yy < 0 || yy >= size) continue;
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int xx = x + dx; if (xx < 0 || xx >= size) continue;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            if (d > kalinlik + 1f) continue;
                            float w = px[yy * size + xx].a * Mathf.Clamp01(kalinlik + 1f - d);
                            if (w > best) best = w;
                        }
                    }
                    halo[y * size + x] = best;
                }
            var o = new Color[px.Length];
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                float ha = halo[i] * 0.85f;
                float a = c.a + ha * (1f - c.a);
                o[i] = a < 0.004f ? new Color(0, 0, 0, 0) : new Color((c.r * c.a + renk.r * ha * (1f - c.a)) / a, (c.g * c.a + renk.g * ha * (1f - c.a)) / a, (c.b * c.a + renk.b * ha * (1f - c.a)) / a, a);
            }
            return o;
        }

        /// <summary>Prosedürel arayüz sprite'larının çözünürlük katı (4K'da 2 kat büyütmeye pay bırakır).</summary>
        public const int UiKat = 4;

        static Sprite Ice(string path, int border, bool mip = false, float ppu = 100f)
        {
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = mip || ppu > 100f;
            imp.spritePixelsPerUnit = ppu;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.spriteBorder = new Vector4(border, border, border, border);
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Beyaz yuvarlak köşeli dikdörtgen; stroke > 0 ise sadece kenar çizgisi.</summary>
        static Color[] RoundedRect(int size, float radius, float stroke)
        {
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = RoundedDist(x + 0.5f, y + 0.5f, size, radius);
                    float inside = Mathf.Clamp01(0.5f - d);
                    float a = stroke > 0f ? inside * Mathf.Clamp01(d + stroke + 0.5f) : inside;
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            return px;
        }

        static Color[] Glow(int size, float radius, float falloff)
        {
            var px = new Color[size * size];
            float inset = falloff;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = RoundedDist(x + 0.5f, y + 0.5f, size, radius, inset);
                    float a = d <= 0f ? 1f : Mathf.Pow(Mathf.Clamp01(1f - d / falloff), 2.2f);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            return px;
        }

        static Color[] Radial(int size)
        {
            var px = new Color[size * size];
            float c = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c)) / c;
                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f));
                }
            return px;
        }

        static Color[] Band(int size)
        {
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float t = Mathf.Abs((x + 0.5f) / size - 0.5f) * 2f;
                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - t), 2f) * 0.9f);
                }
            return px;
        }

        /// <summary>Yuvarlak köşeli dikdörtgene işaretli uzaklık (içeride negatif).</summary>
        static float RoundedDist(float x, float y, int size, float radius, float inset = 0f)
        {
            float half = size / 2f - inset;
            float qx = Mathf.Abs(x - size / 2f) - (half - radius);
            float qy = Mathf.Abs(y - size / 2f) - (half - radius);
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }
    }
}
