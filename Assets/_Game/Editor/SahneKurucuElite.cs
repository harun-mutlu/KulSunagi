using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>Orman ve Mezarlık eliteleri: prefabları kurar, RunConfig'e bağlar. Sahneyi yeniden kurmaz.</summary>
    public static class SahneKurucuElite
    {
        const string Data = "Assets/_Game/Data";
        const string Monsters = "Assets/_Game/Art/Monsters";

        static RunConfig Ayarlar() => AssetDatabase.LoadAssetAtPath<RunConfig>(Data + "/KosuAyarlari.asset");

        /// <summary>
        /// Kefen Hayaleti: Blender'da yapılan kefenli gövde, karanlık yüz, buz mavisi gözler. Yerden hafif yukarıda süzülür,
        /// etek kodla salınır (ProceduralAnim.Wraith). Soluk opak malzeme (saydamlık yok, performans).
        /// </summary>
        public static string HayaletKur()
        {
            var kaynak = AssetDatabase.LoadAssetAtPath<GameObject>(Monsters + "/KefenHayaleti.fbx");
            if (kaynak == null) throw new System.Exception("KefenHayaleti.fbx yok");
            var bez = SahneKurucu.Malzeme("Kefen_Bez", new Color(0.66f, 0.70f, 0.76f), emission: new Color(0.05f, 0.08f, 0.12f), smooth: 0.1f);
            var yuz = SahneKurucu.Malzeme("Kefen_Yuz", new Color(0.02f, 0.02f, 0.03f), emission: Color.black, smooth: 0f);
            var goz = SahneKurucu.Malzeme("Kefen_Goz", new Color(0.6f, 0.85f, 1f), emission: new Color(0.55f, 0.85f, 1f) * 5f, smooth: 0.1f);

            var root = new GameObject("KefenHayaleti");
            root.AddComponent<Enemy>().kind = EnemyKind.ShroudWraith;
            var ucus = new GameObject("Ucus").transform;
            ucus.SetParent(root.transform, false);
            ucus.localPosition = Vector3.up * 1.15f;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(kaynak);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.SetParent(ucus, false);
            model.transform.localScale = Vector3.one * 1.5f;
            Transform etek = null;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name;
                var m = n.StartsWith("Goz") ? goz : n.StartsWith("Yuz") ? yuz : bez;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = m;
                r.sharedMaterials = mats;
                if (n.StartsWith("Etek")) etek = r.transform;
            }
            if (etek == null) foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name == "Etek") etek = t;
            var anim = root.AddComponent<ProceduralAnim>();
            anim.mode = ProceduralAnim.Mode.Wraith;
            anim.body = ucus;
            anim.skirt = etek;
            string etekDurum = etek != null ? "etek bağlı" : "ETEK YOK";
            var prefab = SahneKurucu.KaydetPrefab(root, "KefenHayaleti");
            var cfg = Ayarlar();
            cfg.wraithPrefab = prefab;
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            return $"Prefab: KefenHayaleti, {etekDurum} | " + SahneKurucu.IsimaAnahtarlari();
        }

        const string Dokular = Monsters + "/Dokular";

        /// <summary>Orman Trolü: taş tokmaklı trol, dokusu küle çekilmiş toprak tonu.</summary>
        public static string TrolKur()
        {
            var p = SahneKurucu.CanavarPrefabi("OrmanTrolu", 3.4f, EnemyKind.ForestTroll, run: "Kos", attack: "Saldiri", death: "Olum", loops: new[] { "Kos" });
            p = GercekBoyut(p, 3.4f);
            int n = Boya(p, (ad, c) => DokuIsleme.Doygunluk(c, 0.85f));
            var cfg = Ayarlar(); cfg.trollPrefab = p; Kaydet(cfg);
            return $"Prefab: OrmanTrolu, {n} malzeme";
        }

        /// <summary>Mantar Devi: şapka koyulaştırılır, mor-yeşile kaydırılır.</summary>
        public static string MantarKur()
        {
            var p = SahneKurucu.CanavarPrefabi("MantarDevi", 3.4f, EnemyKind.MushroomGiant, run: "Kos", attack: "Saldiri", death: "Olum", loops: new[] { "Kos" });
            p = GercekBoyut(p, 3.4f);
            int n = Boya(p, (ad, c) => DokuIsleme.Carp(DokuIsleme.Doygunluk(c, 0.8f), new Color(0.62f, 0.55f, 0.66f)));
            var cfg = Ayarlar(); cfg.mushroomPrefab = p; Kaydet(cfg);
            return $"Prefab: MantarDevi, {n} malzeme";
        }

        /// <summary>Ayaz Avcısı: dört ayaklı avcı, dokusu soluk buz mavisine çekilir.</summary>
        public static string AvciKur()
        {
            var p = SahneKurucu.CanavarPrefabi("AyazAvcisi", 3.6f, EnemyKind.FrostStalker, run: "Kos", attack: "Saldiri", death: null, loops: new[] { "Kos" });
            p = GercekBoyut(p, 3.6f);
            int n = Boya(p, (ad, c) => ad.Contains("Eyes") ? c : DokuIsleme.Carp(DokuIsleme.Doygunluk(c, 0.2f), new Color(0.82f, 0.95f, 1.15f)));
            var cfg = Ayarlar(); cfg.stalkerPrefab = p; Kaydet(cfg);
            return $"Prefab: AyazAvcisi, {n} malzeme";
        }

        /// <summary>Donmuş Kral: altın zırh soluk gümüşe, yüz gri-maviye döner; gözlere buz mavisi ışıma.</summary>
        public static string KralKur()
        {
            var p = SahneKurucu.CanavarPrefabi("DonmusKral", 2.6f, EnemyKind.FrozenKing, run: "Kos", attack: "Saldiri", death: null, loops: new[] { "Kos" }, yaw: 180f);
            p = GercekBoyut(p, 2.6f);
            int n = Boya(p, (ad, c) => ad.EndsWith("_head")
                ? DokuIsleme.Carp(DokuIsleme.Doygunluk(c, 0.1f), new Color(0.75f, 0.85f, 1f))
                : DokuIsleme.Carp(DokuIsleme.Doygunluk(c, 0.15f), new Color(0.8f, 0.84f, 0.9f)));
            var cfg = Ayarlar(); cfg.frozenKingPrefab = p; Kaydet(cfg);
            return $"Prefab: DonmusKral, {n} malzeme";
        }

        /// <summary>
        /// İskelette dev ölçekli kemik/boş nesne olan modellerde (Rock Golem, Mushroom Boss) Unity'nin sınır kutusu yanlış çıkıyor.
        /// Deriyi o anki pozda pişirip gerçek köşelerden boyutu ölçer: en büyük boyut <paramref name="size"/> metre olur, taban yere oturur,
        /// SkinnedMeshRenderer.localBounds da gerçek kutuya (%25 pay) ayarlanır.
        /// </summary>
        /// <summary>BakeMesh(useScale: false) köşeleri dönüşün ölçeksiz yerel uzayında verir: dünyaya konum + dönüşle çıkılır.</summary>
        static Vector3 Dunya(Transform t, Vector3 p, bool deri) => deri ? t.position + t.rotation * p : t.TransformPoint(p);

        internal static GameObject GercekBoyut(GameObject prefab, float size)
        {
            string yol = AssetDatabase.GetAssetPath(prefab);
            var kok = PrefabUtility.LoadPrefabContents(yol);
            try
            {
                var model = kok.transform.GetChild(0);
                if (model.name == "Ucus" && model.childCount > 0) model = model.GetChild(0);
                // Dinlenme pozu bozuk modeller için: koşu klibinin ilk karesini uygula (oyunda Animator zaten bu pozdan başlar)
                var animator = kok.GetComponentInChildren<Animator>(true);
                if (animator != null && animator.runtimeAnimatorController != null)
                    foreach (var clip in animator.runtimeAnimatorController.animationClips)
                        if (clip != null && clip.name.EndsWith("Kos")) { clip.SampleAnimation(animator.gameObject, 0f); break; }
                Bounds Olc()
                {
                    bool ilk = true; var b = new Bounds();
                    foreach (var r in kok.GetComponentsInChildren<Renderer>(true))
                    {
                        Vector3[] v; Transform t = r.transform; bool deri = r is SkinnedMeshRenderer;
                        if (r is SkinnedMeshRenderer smr) { var m = new Mesh(); smr.BakeMesh(m, false); v = m.vertices; Object.DestroyImmediate(m); }
                        else if (r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null) v = mf.sharedMesh.vertices;
                        else continue;
                        foreach (var p in v)
                        {
                            var w = Dunya(t, p, deri);
                            if (ilk) { b = new Bounds(w, Vector3.zero); ilk = false; } else b.Encapsulate(w);
                        }
                    }
                    return b;
                }
                var bb = Olc();
                float max = Mathf.Max(bb.size.x, bb.size.y, bb.size.z);
                if (max > 1e-5f) model.localScale *= size / max;
                bb = Olc();
                model.localPosition += new Vector3(-bb.center.x, -bb.min.y, -bb.center.z);
                foreach (var smr in kok.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var m = new Mesh(); smr.BakeMesh(m, false);
                    var uzay = smr.rootBone != null ? smr.rootBone : smr.transform;
                    bool ilk = true; var lb = new Bounds();
                    foreach (var p in m.vertices)
                    {
                        var q = uzay.InverseTransformPoint(Dunya(smr.transform, p, true));
                        if (ilk) { lb = new Bounds(q, Vector3.zero); ilk = false; } else lb.Encapsulate(q);
                    }
                    Object.DestroyImmediate(m);
                    lb.Expand(lb.size * 0.25f);
                    smr.localBounds = lb;
                }
                return PrefabUtility.SaveAsPrefabAsset(kok, yol);
            }
            finally { PrefabUtility.UnloadPrefabContents(kok); }
        }

        static void Kaydet(RunConfig cfg)
        {
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Prefabın malzemelerinin taban dokusunu işler: <c>Dokular/&lt;Model&gt;/&lt;doku&gt;_islenmis.png</c> yazar ve malzemeye bağlar.
        /// Kaynak doku her seferinde glTF'ten gelen özgün dosyadır, yani tekrar çalıştırmak tonu katlamaz.
        /// </summary>
        internal static int Boya(GameObject prefab, System.Func<string, Color, Color> f, System.Func<string, Color, Color> isima = null, Color? isimaRengi = null)
        {
            int n = 0;
            var gorulen = new HashSet<Material>();
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !gorulen.Add(m)) continue;
                    var tex = m.GetTexture("_BaseMap") as Texture2D;
                    if (tex == null) continue;
                    string kaynak = AssetDatabase.GetAssetPath(tex);
                    if (kaynak.Contains("_islenmis")) continue;
                    string ad = m.name;
                    var yeni = DokuIsleme.Isle(kaynak, c => f(ad, c));
                    m.SetTexture("_BaseMap", yeni);
                    m.SetColor("_BaseColor", Color.white);
                    if (isima != null)
                    {
                        var em = DokuIsleme.Isle(kaynak, c => isima(ad, c), "_isima");
                        m.EnableKeyword("_EMISSION");
                        m.SetTexture("_EmissionMap", em);
                        m.SetColor("_EmissionColor", isimaRengi ?? Color.white);
                        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    }
                    EditorUtility.SetDirty(m);
                    n++;
                }
            AssetDatabase.SaveAssets();
            return n;
        }

        /// <summary>Faz C elite prefablarının küçük resimleri (D:/OyunGelistirme/Proje/komut/elite_*.png).</summary>
        public static string Resimler()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var ad in new[] { "OrmanTrolu", "MantarDevi", "AyazAvcisi", "DonmusKral", "KefenHayaleti" })
            {
                string yol = $"{Data}/Prefabs/{ad}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(yol) == null) continue;
                sb.Append(Teshis.PrefabResmi(yol, $"D:/OyunGelistirme/Proje/komut/elite_{ad}.png", 150f)).AppendLine();
            }
            return sb.ToString();
        }
    }
}
