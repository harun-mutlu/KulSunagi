using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>Animasyon sorunlarını teşhis etmek için rapor üretir.</summary>
    public static class Teshis
    {
        /// <summary>Güncelleyiciyi editörde dener: GitHub'daki son sürüme bakar (denemede her sürüm yeni sayılır).</summary>
        public static string GuncellemeDenetle() { Guncelleyici.Deneme = true; Guncelleyici.DenemeKlasoru = System.IO.Path.GetFullPath("Build/Paket_0.3.1_deneme"); Guncelleyici.Baslat(); return "denetim başladı (" + Application.version + ")"; }

        /// <summary>Bulunan installer'ı geçici klasöre indirir; çalıştırmaz.</summary>
        public static string GuncellemeIndir() { Guncelleyici.Guncelle(); return GuncellemeDurumu(); }

        /// <summary>Play modunda: menüdeki GÜNCELLE'ye basılmış gibi indirmeyi başlatır ve paneli açar.</summary>
        public static string GuncellemePaneliAc()
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            if (ui == null) return "GameUI yok";
            Guncelleyici.Guncelle();
            ((GuncellemePaneli)typeof(GameUI).GetField("guncelleme", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui)).Open();
            return GuncellemeDurumu();
        }

        public static string GuncellemeDurumu() => $"{Guncelleyici.Durum} yeni={Guncelleyici.YeniSurum} %{Guncelleyici.Ilerleme * 100f:0} yol={Guncelleyici.Yol} inen={Guncelleyici.InenBayt}";

        /// <summary>Play modunda mod seçim ekranında Bölüm/Sonsuz kartını seçer.</summary>
        public static string ModBolum() => ModSec(RunMode.Bolum);

        /// <summary>Zorluk ekranında Normal'i seçer (kayıttaki tercih Normal kalır).</summary>
        public static string ZorlukNormal()
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            if (ui == null) return "Play modunda değil.";
            var sel = typeof(GameUI).GetField("select", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);
            sel.GetType().GetMethod("PickDiff", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(sel, new object[] { Zorluk.Normal });
            return "zorluk: Normal";
        }

        public static string ModSonsuz() => ModSec(RunMode.Sonsuz);

        /// <summary>Ses klasörünü yeniden içe aktarır (SesIceAktarici ayarları uygulansın).</summary>
        public static string SesYenidenAl()
        {
            AssetDatabase.ImportAsset("Assets/_Game/Resources/Ses", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            var sb = new StringBuilder();
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Game/Resources/Ses" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                var imp = (AudioImporter)AssetImporter.GetAtPath(path);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                sb.Append(System.IO.Path.GetFileNameWithoutExtension(path)).Append(' ').Append(clip.length.ToString("F2")).Append("s ")
                  .Append(imp.defaultSampleSettings.loadType).Append(imp.forceToMono ? " mono" : "").Append(" | ");
            }
            return sb.ToString();
        }

        public static string SesSayacSifirla() { GameAudio.ResetStats(); return "sıfırlandı"; }
        public static string SesSayacRapor() =>
            $"tepe ses {GameAudio.PeakVoices}, tepe toplam düzey {GameAudio.PeakSum:F2}, kesilen {GameAudio.Steals}, çalınan {GameAudio.Played}; sürüm kazancı {GameAudio.Instance?.GainSummary()}";

        /// <summary>Her klibin tepe ve RMS düzeyi (dBFS).</summary>
        public static string SesKlipTepe()
        {
            var sb = new StringBuilder();
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Game/Resources/Ses" }))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g));
                if (clip.loadType == AudioClipLoadType.Streaming) { sb.Append(clip.name).Append(" akış | "); continue; }
                var d = new float[clip.samples * clip.channels];
                if (!clip.GetData(d, 0)) { sb.Append(clip.name).Append(" ? | "); continue; }
                float pk = 0f; double sq = 0;
                foreach (var x in d) { float a = Mathf.Abs(x); if (a > pk) pk = a; sq += x * x; }
                float rms = (float)System.Math.Sqrt(sq / Mathf.Max(1, d.Length));
                sb.Append(clip.name).Append($" tepe {20f * Mathf.Log10(pk + 1e-9f):F1} rms {20f * Mathf.Log10(rms + 1e-9f):F1} | ");
            }
            return sb.ToString();
        }

        /// <summary>Play modunda: ses sisteminin durumu.</summary>
        public static string SesDurumu()
        {
            var a = Object.FindFirstObjectByType<GameAudio>();
            if (a == null) return "GameAudio yok";
            var sb = new StringBuilder();
            foreach (var s in a.GetComponents<AudioSource>())
                if (s.isPlaying) sb.Append(s.clip ? s.clip.name : "-").Append(" v=").Append(s.volume.ToString("F2")).Append(" | ");
            return "çalan: " + sb + " dinleyici=" + AudioListener.volume + " listener=" + (Object.FindFirstObjectByType<AudioListener>() != null);
        }
        /// <summary>Play modunda ayarlar panelini açar.</summary>
        public static string AyarlarAc()
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            var st = (SettingsPanel)typeof(GameUI).GetField("settings", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);
            st.Open();
            return "ayarlar açık";
        }
        static string ModSec(RunMode mode)
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            if (ui == null) return "GameUI yok (play modunda değil?)";
            var sel = typeof(GameUI).GetField("select", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(ui);
            if (sel == null) return "seçim ekranı yok";
            sel.GetType().GetMethod("PickMode", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(sel, new object[] { mode });
            return "mod: " + mode;
        }

        /// <summary>Play modunda: süreyi ileri sarar (sn).</summary>
        public static string Sar(float t)
        {
            var run = RunManager.Instance;
            typeof(RunManager).GetProperty("Elapsed").SetValue(run, t);
            return "süre: " + t;
        }
        public static string OnDakika() => Sar(605f);

        /// <summary>Play modunda kare ölçeri başlatır (5 sn pencere).</summary>
        public static string FpsOlcBaslat()
        {
            if (RunManager.Instance == null) return "Play modunda değil.";
            if (!RunManager.Instance.GetComponent<KareOlcer>()) RunManager.Instance.gameObject.AddComponent<KareOlcer>();
            return "kare ölçer açık";
        }

        /// <summary>Kaydetmeden kaliteyi değiştirir (ölçüm karşılaştırması).</summary>
        public static string KaliteDusuk() => KaliteSec(KaliteSeviyesi.Dusuk);
        public static string KaliteOrta() => KaliteSec(KaliteSeviyesi.Orta);
        public static string KaliteUltra() => KaliteSec(KaliteSeviyesi.Ultra);
        /// <summary>Terrain örneklemesi ile Zemin fonksiyonu arasındaki en büyük fark (m), 200 rastgele nokta.</summary>
        public static string AraziFarki()
        {
            var t = Terrain.activeTerrain;
            if (t == null) return "arazi yok";
            var rng = new System.Random(7);
            float worst = 0f; Vector3 at = default;
            for (int i = 0; i < 200; i++)
            {
                float x = (float)(rng.NextDouble() * 2 - 1) * Zemin.HaritaYarisi * 0.95f, z = (float)(rng.NextDouble() * 2 - 1) * Zemin.HaritaYarisi * 0.95f;
                var p = new Vector3(x, 0f, z);
                float d = Mathf.Abs(t.SampleHeight(p) + t.transform.position.y - Zemin.Yukseklik(x, z));
                if (d > worst) { worst = d; at = p; }
            }
            return $"en büyük fark {worst:0.000} m @ ({at.x:0},{at.z:0})";
        }

        /// <summary>Play: oyuncuyu oynanış alanındaki en yüksek noktaya ışınlar.</summary>
        public static string TepeyeGit()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            Vector3 best = Vector3.zero; float bh = -1f;
            for (float x = -120f; x <= 120f; x += 3f)
            for (float z = -120f; z <= 120f; z += 3f)
            {
                if (x * x + z * z > 120f * 120f) continue;
                float h = Zemin.Yukseklik(x, z);
                if (h > bh) { bh = h; best = new Vector3(x, 0f, z); }
            }
            run.Player.Teleport(Zemin.Yere(best, 0.3f));
            return $"tepe ({best.x:0},{best.z:0}) yükseklik {bh:0.0} m";
        }

        /// <summary>Play: oyuncuyu i. platonun ilk rampasının dibine koyar (kamera platoya dönük).</summary>
        public static string RampaDibineGit(int i)
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var ps = Zemin.Harita.platolar;
            var tp = ps[Mathf.Clamp(i, 0, ps.Length - 1)];
            float a = tp.rampalar[0] * Mathf.Deg2Rad;
            float d = tp.r + tp.RampaBoyu + 6f;
            var p = new Vector3(tp.x + Mathf.Cos(a) * d, 0f, tp.z + Mathf.Sin(a) * d);
            run.Player.Teleport(Zemin.Yere(p, 0.3f));
            float yaw = Mathf.Atan2(-Mathf.Cos(a), -Mathf.Sin(a)) * Mathf.Rad2Deg;
            if (FollowCamera.Instance) FollowCamera.Instance.SetView(yaw, 30f, 34f);
            return $"{tp.ad} rampa dibi ({p.x:0},{p.z:0}) yer {Zemin.Yukseklik(p.x, p.z):0.0} m, plato {Zemin.PlatoUstu(Mathf.Clamp(i, 0, ps.Length - 1)):0.0} m";
        }

        /// <summary>Play: oyuncuyu i. platonun ortasına koyar.</summary>
        public static string TepeUstuneGit(int i)
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var ps = Zemin.Harita.platolar;
            var tp = ps[Mathf.Clamp(i, 0, ps.Length - 1)];
            run.Player.Teleport(Zemin.Yere(new Vector3(tp.x, 0f, tp.z), 0.3f));
            if (FollowCamera.Instance) FollowCamera.Instance.SetView(200f, 60f, 34f);
            return $"{tp.ad} üstü y {Zemin.Yukseklik(tp.x, tp.z):0.0}";
        }
        public static string T0() => TepeUstuneGit(0);
        public static string T1() => TepeUstuneGit(1);
        public static string T2() => TepeUstuneGit(2);
        public static string T3() => TepeUstuneGit(3);
        public static string R0() => RampaDibineGit(0);
        public static string R2() => RampaDibineGit(2);

        public static string KartVarsaSec()
        {
            var run = RunManager.Instance;
            if (run == null) return "yok";
            if (run.CanChoose) { run.Choose(0); return "kart seçildi"; }
            if (run.IsPaused) { run.SetPaused(false); return "sürdürüldü"; }
            return "-";
        }

        static readonly Dictionary<Enemy, Vector3> takilanOnceki = new Dictionary<Enemy, Vector3>();

        /// <summary>
        /// Play: iki çağrı arasında 0,5 m'den az yer değiştiren, oyuncudan alçakta kalan (yarasa olmayan) 80 m içindeki mobları sayar;
        /// ilk birkaçının yerini, yol alanı durumunu ve eğimini yazar. İlk çağrı yalnız kaydeder.
        /// </summary>
        public static string Takilanlar()
        {
            var em = EnemyManager.Instance; var run = RunManager.Instance;
            if (em == null || run == null) return "Play modunda değil.";
            var pl = run.Player.transform.position;
            var sb = new System.Text.StringBuilder();
            int takili = 0, toplam = 0, yolsuz = 0, ayni = 0;
            var simdi = new Dictionary<Enemy, Vector3>();
            foreach (var e in em.Active)
            {
                if (e.kind == EnemyKind.Bug) continue;
                var p = e.transform.position;
                float dx = p.x - pl.x, dz = p.z - pl.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d > 80f) continue;
                simdi[e] = p;
                toplam++;
                if (p.y > pl.y - 2f) { ayni++; continue; }
                bool yolVar = em.YolYonu(p, out var yon, out float yol);
                if (!yolVar) yolsuz++;
                if (takilanOnceki.TryGetValue(e, out var o) && (new Vector2(p.x - o.x, p.z - o.z)).magnitude < 0.5f)
                {
                    takili++;
                    if (takili <= 6)
                        sb.Append($"\n  ({p.x:0.0},{p.z:0.0}) y {p.y:0.0} d {d:0} {e.kind} yol {(yolVar ? yol.ToString("0") : "YOK")} yön ({yon.x:0.00},{yon.y:0.00}) eğim {Zemin.Egim(p.x, p.z):0}° engel {Engeller.EnYakin(new Vector2(p.x, p.z), out float er):0.0} m (r {er:0.0}) ileri {Tirmanma.HizCarpani(Zemin.Yukseklik(p.x + yon.x * Tirmanma.IleriBakis, p.z + yon.y * Tirmanma.IleriBakis) - p.y, Tirmanma.IleriBakis, 3f):0.00}");
                }
            }
            takilanOnceki.Clear();
            foreach (var kv in simdi) takilanOnceki[kv.Key] = kv.Value;
            return $"80 m içinde {toplam} mob, aynı katta {ayni}, yolsuz {yolsuz}, takılı {takili}" + sb;
        }

        public static string ImlecDurumu()
        {
            var r = RunManager.Instance;
            return $"imleç {Cursor.lockState} görünür {Cursor.visible}" + (r ? $" | başladı {r.Started} duraklama {r.IsPaused} kart {r.CanChoose}" : "");
        }

        public static string YolSuresi() => $"yol alanı son {EnemyManager.SonYolMs:0.00} ms, en çok {EnemyManager.EnCokYolMs:0.00} ms";

        /// <summary>Play: düşmanların yerden yüksekliği (tırmanan/düşen sayısı).</summary>
        public static string DusmanYukseklikleri()
        {
            if (EnemyManager.Instance == null) return "yok";
            int havada = 0, toplam = 0, ayniKat = 0, yolda = 0; float enYuksek = 0f;
            foreach (var e in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                if (!e.gameObject.activeInHierarchy) continue;
                toplam++;
                float h = e.transform.position.y - Zemin.Yukseklik(e.transform.position.x, e.transform.position.z);
                if (h > 0.3f) havada++;
                if (e.kind != EnemyKind.Bug && e.transform.position.y > RunManager.Instance.Player.transform.position.y - 2f) ayniKat++;
                if (e.kind != EnemyKind.Bug && e.transform.position.y > 12f && e.transform.position.y < RunManager.Instance.Player.transform.position.y - 2f) yolda++;
                enYuksek = Mathf.Max(enYuksek, e.transform.position.y);
            }
            var pl = RunManager.Instance.Player.transform.position;
            return $"{toplam} düşman, {havada} havada, oyuncuyla aynı katta {ayniKat}, yokuşta (y>12) {yolda}, en yüksek y {enYuksek:0.0}, oyuncu y {pl.y:0.0}";
        }

        /// <summary>Play: yerdeki nesnelerin zeminden en büyük sapması (m). Düşman, kristal, sandık, dekor, oyuncu.</summary>
        public static string ZeminDenetimi()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var sb = new System.Text.StringBuilder();
            void Olc(string ad, System.Collections.Generic.IEnumerable<Transform> ts, float lift, float tol)
            {
                int n = 0, bad = 0; float worst = 0f; Vector3 at = default;
                foreach (var t in ts)
                {
                    if (t == null || !t.gameObject.activeInHierarchy) continue;
                    var p = t.position; n++;
                    float d = p.y - lift - Zemin.Yukseklik(p.x, p.z);
                    if (Mathf.Abs(d) > Mathf.Abs(worst)) { worst = d; at = p; }
                    if (Mathf.Abs(d) > tol) bad++;
                }
                sb.Append($"{ad}: {n} adet, en büyük sapma {worst:+0.00;-0.00} m @ ({at.x:0},{at.z:0}), tolerans dışı {bad}\n");
            }
            var em = EnemyManager.Instance;
            Olc("düşman", Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).Where(e => !EnemyRules.IsBoss(e.kind)).Select(e => e.transform), 0f, 0.05f);
            var gm = GemManager.Instance;
            if (gm != null)
            {
                var gp = new System.Collections.Generic.List<Vector3>();
                gm.Positions(gp);
                int bad = gp.Count(p => Mathf.Abs(p.y - 0.35f - Zemin.Yukseklik(p.x, p.z)) > 0.15f);
                sb.Append($"kristal: {gp.Count} adet, tolerans dışı {bad}\n");
            }
            if (ChestManager.Instance != null)
            {
                var homes = new System.Collections.Generic.List<Vector3>();
                ChestManager.Instance.WaitingPositions(homes);
                int bad = homes.Count(h => Mathf.Abs(h.y - Zemin.Yukseklik(h.x, h.z)) > 0.05f);
                sb.Append($"sandık: {homes.Count} adet, tolerans dışı {bad}\n");
            }
            var dunya = HaritaKoku.Etkin != null ? HaritaKoku.Etkin.gameObject : GameObject.Find("Dunya");
            if (dunya != null)
            {
                var props = new System.Collections.Generic.List<Transform>();
                foreach (Transform c in dunya.transform)
                    if (c.GetComponent<Terrain>() == null && c.GetComponent<InstancedScatter>() == null && c.GetComponentInChildren<Renderer>() != null) props.Add(c);
                Olc("dekor", props, 0f, 0.6f);
            }
            Olc("oyuncu", new[] { run.Player.transform }, 0f, 0.3f);
            return sb.ToString().TrimEnd();
        }

        /// <summary>Play: engel sayısı ve engelin içinde kalan düşman sayısı.</summary>
        public static string EngelDenetimi()
        {
            if (RunManager.Instance == null) return "Play modunda değil.";
            int inside = 0, n = 0;
            foreach (var e in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                if (!e.gameObject.activeInHierarchy || e.kind == EnemyKind.Bug) continue;
                n++;
                var p = new Vector2(e.transform.position.x, e.transform.position.z);
                if ((Engeller.DisariIt(p, e.radius * 0.5f) - p).sqrMagnitude > 0.01f) inside++;
            }
            return $"engel {Engeller.Sayi}, düşman {n}, engel içinde {inside}";
        }

        /// <summary>Play: oyuncuyu en yakın kaya kütlesinin arkasına (merkezden uzak yanına) ışınlar.</summary>
        public static string KayaArkasinaGit()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var kaya = GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "KayaKutlesi")
                .OrderBy(t => t.position.sqrMagnitude).FirstOrDefault();
            if (kaya == null) return "kaya kütlesi yok";
            var b = kaya.GetComponentInChildren<Renderer>().bounds;
            var c = new Vector3(b.center.x, 0f, b.center.z);
            var p = c + c.normalized * (Mathf.Max(b.extents.x, b.extents.z) + 2f);
            run.Player.Teleport(Zemin.Yere(p, 0.1f));
            return $"kaya @ ({c.x:0},{c.z:0}) çap {Mathf.Max(b.size.x, b.size.z):0.0} m";
        }

        /// <summary>Haritanın yükseltilmiş kuşbakışı karesi (sis geçici kapalı) → scratchpad/gorsel/kusbakisi.png.</summary>
        /// <summary>Minimap ikon atlasını büyütülmüş PNG olarak yazar (Temp/kul_ikonlar.png).</summary>
        public static string MinimapIkonOnizle()
        {
            var t = MinimapIkonlari.Atlas;
            int k = 3, w = t.width * k, h = t.height * k;
            var o = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var c = t.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h);
                o.SetPixel(x, y, Color.Lerp(new Color(0.85f, 0.6f, 0.25f), new Color(0.07f, 0.05f, 0.05f), c.a));
            }
            o.Apply();
            var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kul_ikonlar.png");
            System.IO.File.WriteAllBytes(path, o.EncodeToPNG());
            Object.DestroyImmediate(o);
            return path;
        }

        /// <summary>Etkin haritanın kuşbakışı, başlangıçtan yer bakışı ve simgelere yakın bakış (Temp/kul_harita_{bölge}_*.png).</summary>
        public static string HaritaGorsel()
        {
            var H = Zemin.Harita;
            string Yol(string ad) => System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"kul_harita_{H.bolge}_{ad}.png");
            var l = new System.Collections.Generic.List<string> { KusBakisiKaydet(Yol("kus")) };
            var b = H.baslangic;
            float by = Zemin.Yukseklik(b.x, b.y);
            l.Add(Goruntu(Yol("yer"), new Vector3(b.x, by + 9f, b.y - 26f), Quaternion.Euler(14f, 0f, 0f), 1280, 720, 60f));
            int n = 0;
            foreach (var s in H.simgeler)
            {
                if (n >= 4) break;
                var y = Zemin.Yukseklik(s.Merkez.x, s.Merkez.y);
                var rot = Quaternion.Euler(0f, 25f + n * 40f, 0f);
                var pos = new Vector3(s.Merkez.x, y, s.Merkez.y) + rot * new Vector3(0f, 14f + s.r * 0.35f, -(s.r + 24f));
                var look = Quaternion.LookRotation(new Vector3(s.Merkez.x, y + 3f, s.Merkez.y) - pos);
                l.Add(Goruntu(Yol("s" + n), pos, look, 1280, 720, 55f));
                n++;
            }
            return string.Join(" | ", l);
        }

        /// <summary>Tam tepeden bütün arena (lav nehirleri ve köprüler denetimi için; Temp/kul_tepeden.png).</summary>
        public static string Tepeden() => Goruntu(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kul_tepeden.png"),
            new Vector3(0f, RunConfig.ArenaRadius * 2.3f, 0f), Quaternion.Euler(90f, 0f, 0f), 1400, 1400, 60f);

        /// <summary>Oyuncunun önüne 260 küçük ve 12 büyük kristal saçar (küme birleşmesini görmek için).</summary>
        public static string KristalSac()
        {
            var gm = GemManager.Instance; var run = RunManager.Instance;
            if (gm == null || run == null) return "Play modunda değil.";
            var p = run.Player.transform.position + Vector3.forward * 14f;
            for (int i = 0; i < 260; i++) { var o = Random.insideUnitCircle * 9f; gm.Drop(p + new Vector3(o.x, 0f, o.y), 1 + i % 3); }
            for (int i = 0; i < 12; i++) { var o = Random.insideUnitCircle * 9f; gm.Drop(p + new Vector3(o.x, 0f, o.y), 6); }
            return $"kristal sayısı {gm.Count}";
        }

        /// <summary>Oyun kamerasının o anki görüntüsü (Temp/kul_oyun.png, küçük).</summary>
        public static string OyunBakisi()
        {
            var c = Camera.main;
            if (c == null) return "kamera yok";
            return Goruntu(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kul_oyun.png"), c.transform.position, c.transform.rotation, 960, 540, c.fieldOfView);
        }

        public static string KusBakisi() => KusBakisiKaydet(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kul_kusbakisi.png"));

        public static string KusBakisiKaydet(string path)
        {
            float R = RunConfig.ArenaRadius;
            return Goruntu(path, new Vector3(0f, R * 0.95f, -R * 1.2f), Quaternion.Euler(40f, 0f, 0f), 1600, 900, 55f);
        }

        /// <summary>Küllü Orman simgelerine yakın bakış: Kül Ağacı, dikili taşlar, oduncu köyü, köprü, plato rampası (Temp/kul_simge_*.png).</summary>
        public static string SimgeBakisi()
        {
            var H = Zemin.Harita;
            var l = new System.Collections.Generic.List<string>();
            void Bak(string ad, Vector2 hedef, float uzak, float yuk, float yaw)
            {
                var y = Zemin.Yukseklik(hedef.x, hedef.y);
                var rot = Quaternion.Euler(0f, yaw, 0f);
                var pos = new Vector3(hedef.x, y, hedef.y) + rot * new Vector3(0f, yuk, -uzak);
                var look = Quaternion.LookRotation(new Vector3(hedef.x, y + 3f, hedef.y) - pos);
                l.Add(Goruntu(System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"kul_simge_{ad}.png"), pos, look, 960, 540, 50f));
            }
            foreach (var s in H.simgeler) Bak(s.tur.ToString(), s.Merkez, s.r + 22f, 16f, 25f);
            if (H.kopruler.Length > 0)
            {
                H.Kopru(0, out var o, out var yon);
                Bak("Kopru", o, 22f, 9f, Mathf.Atan2(yon.x, yon.y) * Mathf.Rad2Deg + 40f);
            }
            var t = H.platolar[0];
            float a = t.rampalar[0] * Mathf.Deg2Rad;
            var uc = t.Merkez + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (t.r + t.RampaBoyu);
            Bak("Rampa", uc, 30f, 14f, Mathf.Atan2(-Mathf.Cos(a), -Mathf.Sin(a)) * Mathf.Rad2Deg + 30f);
            return string.Join(" | ", l);
        }

        /// <summary>Kül Ağacı'nı tepesi de görünecek kadar geriden çeker.</summary>
        public static string KulAgaciBakisi()
        {
            foreach (var s in Zemin.Harita.simgeler)
            {
                if (s.tur != HaritaVerisi.SimgeTuru.KulAgaci) continue;
                float y = Zemin.Yukseklik(s.Merkez.x, s.Merkez.y);
                var hedef = new Vector3(s.Merkez.x, y + 12f, s.Merkez.y);
                var pos = hedef + Quaternion.Euler(0f, 25f, 0f) * new Vector3(0f, 10f, -34f);
                return Goruntu(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kul_agac_tepe.png"), pos, Quaternion.LookRotation(hedef - pos), 960, 540, 50f);
            }
            return "Kül Ağacı yok.";
        }

        static string Goruntu(string path, Vector3 pos, Quaternion rot, int w, int h, float fov)
        {
            var go = new GameObject("KusBakisiKamera");
            var cam = go.AddComponent<Camera>();
            var main = Camera.main;
            if (main != null) cam.CopyFrom(main);
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = fov;
            cam.farClipPlane = 1200f;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            try
            {
                cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            finally
            {
                RenderSettings.fog = fog;
                cam.targetTexture = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(go);
            }
            return path;
        }

        public static string Yerden() => RunManager.Instance == null ? "Play modunda değil." :
            $"oyuncu yerden {RunManager.Instance.Player.HeightAboveGround:0.00} m, y {RunManager.Instance.Player.transform.position.y:0.00}";

        /// <summary>URP varlıklarının bellekteki değerleri (play sonrası geri alındı mı?).</summary>
        public static string UrpDurumu()
        {
            var sb = new StringBuilder();
            foreach (var p in new[] { "Assets/Settings/PC_RPAsset.asset", "Assets/Settings/Mobile_RPAsset.asset" })
                if (AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(p) is { } a)
                    sb.Append($"{System.IO.Path.GetFileNameWithoutExtension(p)}: msaa {a.msaaSampleCount}, gölge {a.mainLightShadowmapResolution}, mesafe {a.shadowDistance}, kademe {a.shadowCascadeCount}; ");
            return sb.ToString();
        }
        static string KaliteSec(KaliteSeviyesi k) { GameSettings.Graphics = (int)k; GameSettings.Apply(); return "kalite " + k; }

        /// <summary>Son 5 sn: ortalama fps, en kötü kare, takılma (&gt;33 ms) sayısı, canlı düşman ve kalite.</summary>
        public static string FpsOlc()
        {
            var o = RunManager.Instance ? RunManager.Instance.GetComponent<KareOlcer>() : null;
            if (o == null) return "Önce FpsOlcBaslat.";
            var (fps, worst, spikes, n) = o.Rapor();
            int enemies = EnemyManager.Instance ? EnemyManager.Instance.Active.Count : 0;
            return $"fps {fps:0.0}, en kötü {worst:0.0} ms, takılma {spikes}/{n}, düşman {enemies}, kalite {GameSettings.Quality} | {o.Sayaclar()} | {SahneSayimi()}";
        }

        /// <summary>Açık ışıkların ada göre dağılımı.</summary>
        public static string IsikListesi()
        {
            var d = new System.Collections.Generic.Dictionary<string, int>();
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.isActiveAndEnabled) { var n = (l.transform.parent ? l.transform.parent.name + "/" : "") + l.name + " " + l.type; d[n] = d.TryGetValue(n, out var c) ? c + 1 : 1; }
            return string.Join(", ", System.Linq.Enumerable.Select(d, kv => kv.Key + " x" + kv.Value));
        }

        /// <summary>Sahnedeki etkin ışık, animatör, deri ve parçacık sayısı.</summary>
        static string SahneSayimi()
        {
            int lights = 0, anims = 0, animsOn = 0, skins = 0, ps = 0, trails = 0;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.isActiveAndEnabled) lights++;
            foreach (var a in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None)) if (a.isActiveAndEnabled) { anims++; if (a.cullingMode == AnimatorCullingMode.AlwaysAnimate) animsOn++; }
            foreach (var s in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)) if (s.isVisible) skins++;
            foreach (var p in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) if (p.isPlaying) ps++;
            foreach (var t in Object.FindObjectsByType<TrailRenderer>(FindObjectsSortMode.None)) if (t.isVisible) trails++;
            return $"ışık {lights}, animatör {anims} (hep oynayan {animsOn}), görünen deri {skins}, parçacık {ps}, iz {trails}, ekran {Screen.width}x{Screen.height}";
        }
        public static string SuruOncesi() => Sar(SwarmSchedule.Time(EnemyManager.Instance.SwarmIndex) - 3.5f);
        public static string CemberSuruOncesi() => Sar(SwarmSchedule.Time(2) - 3.5f);
        public static string AraBossOncesi() => Sar(ModeRules.MiniBossTime(RunManager.Instance.Mode, 0) - 3f);

        /// <summary>Kahraman ve eşya FBX'lerindeki renderer'ların adları, mesh'leri ve malzemeleri.</summary>
        public static string Hiyerarsi()
        {
            var sb = new StringBuilder();
            foreach (var path in new[] { "Characters/Mage", "Characters/Knight", "Characters/Barbarian", "Characters/Rogue", "Items/axe_1handed", "Items/dagger", "Items/staff" })
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Art/{path}.fbx");
                if (go == null) { sb.AppendLine(path + ": YOK"); continue; }
                sb.Append(path).Append(": ");
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var mesh = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                    sb.Append(r.name).Append(r is SkinnedMeshRenderer ? "(S)" : "").Append('[').Append(r.transform.parent ? r.transform.parent.name : "-").Append("] ");
                    sb.Append(string.Join("/", r.sharedMaterials.Select(m => m ? m.name : "null"))).Append(" b=").Append(mesh ? mesh.bounds.size.ToString("F2") : "?").Append(" | ");
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }

        /// <summary>Play modunda: her canavar türünden bir örneğin renderer malzemeleri ve özellik bloğu.</summary>
        public static string CanliCanavarMalzemesi()
        {
            var sb = new StringBuilder();
            var seen = new HashSet<EnemyKind>();
            var mpb = new MaterialPropertyBlock();
            foreach (var e in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                if (!e.gameObject.activeInHierarchy || !seen.Add(e.kind)) continue;
                foreach (var r in e.GetComponentsInChildren<Renderer>().Take(2))
                {
                    r.GetPropertyBlock(mpb);
                    var m = r.sharedMaterial;
                    sb.AppendLine($"{e.kind} {r.name}: mat={m.name} shader={m.shader.name} base={(m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "-")} " +
                                  $"mpbEmisyon={(mpb.isEmpty ? "bos" : mpb.GetColor("_EmissionColor").ToString())} matEmisyon={m.GetColor("_EmissionColor")}");
                }
            }
            return sb.ToString();
        }

        /// <summary>Canavar malzemelerinin shader, doku ve emisyon durumu.</summary>
        public static string CanavarMalzemeleri()
        {
            var sb = new StringBuilder();
            foreach (var path in System.IO.Directory.GetFiles("Assets/_Game/Data/Materials/Canavar", "*.mat"))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(path.Replace('\\', '/'));
                string Tex(string p) => m.HasProperty(p) && m.GetTexture(p) ? m.GetTexture(p).name : "-";
                sb.AppendLine($"{m.name}: shader={m.shader.name} base={Tex("_BaseMap")} baseRenk={(m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "-")} " +
                              $"emisyonKw={m.IsKeywordEnabled("_EMISSION")} emisyonRenk={(m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor").ToString() : "-")} emisyonMap={Tex("_EmissionMap")} normal={Tex("_BumpMap")} metal={Tex("_MetallicGlossMap")}");
            }
            return sb.ToString();
        }

        // ---------- oyun içi deneme kısayolları (köprüden çağrılır) ----------

        static string Sec(CharacterId id)
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            if (ui == null) return "Play modunda değil.";
            var select = typeof(GameUI).GetField("select", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);
            select.GetType().GetMethod("Pick", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(select, new object[] { id });
            return id + " seçildi.";
        }
        public static string SecBuyucu() => Sec(CharacterId.Buyucu);
        public static string SecSovalye() => Sec(CharacterId.Sovalye);
        public static string SecBarbar() => Sec(CharacterId.Barbar);
        public static string SecHaydut() => Sec(CharacterId.Haydut);

        /// <summary>Oyuncunun önüne (kamera tarafına) hazine sandığı düşürür; yaklaşınca açılır.</summary>
        public static string SandikDusur()
        {
            var run = RunManager.Instance;
            if (run == null || ChestManager.Instance == null) return "Play modunda değil.";
            var fwd = -Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
            ChestManager.Instance.Drop(run.Player.transform.position + fwd * 4f);
            return "Sandık düştü.";
        }

        static void Isinla(Vector3 p)
        {
            var pl = RunManager.Instance.Player;
            var cc = pl.GetComponent<CharacterController>();
            cc.enabled = false;
            pl.transform.position = p;
            cc.enabled = true;
        }

        /// <summary>Oyuncuyu sandığın / en yakın kullanılmamış sunağın yanına ışınlar.</summary>
        public static string SandigaGit()
        {
            var chest = GameObject.Find("Sandik(Clone)");
            if (chest == null) return "Sandık yok.";
            Isinla(chest.transform.position + Vector3.back * 1.5f);
            return "Sandığa gidildi.";
        }

        public static string SunagaGit()
        {
            if (RunManager.Instance == null) return "Play modunda değil.";
            var p = RunManager.Instance.Player.transform.position;
            var a = Altar.All.Where(x => !x.Used).OrderBy(x => (x.transform.position - p).sqrMagnitude).FirstOrDefault();
            if (a == null) return "Sunak kalmadı.";
            Isinla(a.transform.position + Vector3.back * 2f);
            return $"{a.Title} ({a.transform.position.x:0},{a.transform.position.z:0}) yanına gidildi. Toplam sunak: {Altar.All.Count}";
        }

        /// <summary>Play: kullanılmamış ilk mıknatıs sunağının ortasına ışınlar (dolması için orada durulur).</summary>
        public static string MiknatisSunaginaGit()
        {
            if (RunManager.Instance == null) return "Play modunda değil.";
            var a = Altar.All.FirstOrDefault(x => x.type == Altar.AltarType.Miknatis && !x.Used);
            if (a == null) return "Mıknatıs sunağı kalmadı.";
            Isinla(a.transform.position + Vector3.back * 1f);
            return $"{a.Title} ({a.transform.position.x:0},{a.transform.position.z:0}) uyanık {a.IsAwake}, uyanmaya {a.WakeIn:0} sn";
        }

        /// <summary>Play: mıknatıs sunaklarının durumu.</summary>
        public static string MiknatisDurumu() => string.Join(" | ", Altar.All.Where(x => x.type == Altar.AltarType.Miknatis)
            .Select(x => $"({x.transform.position.x:0},{x.transform.position.z:0}) uyanık {x.IsAwake} kullanıldı {x.Used} dolum {x.Charge:0.00}"));

        public static string SunakYakini()
        {
            if (RunManager.Instance == null) return "Play modunda değil.";
            var p = RunManager.Instance.Player.transform.position;
            var a = Altar.All.Where(x => !x.Used).OrderBy(x => (x.transform.position - p).sqrMagnitude).FirstOrDefault();
            if (a == null) return "Sunak kalmadı.";
            Isinla(a.transform.position + Vector3.back * 6.5f);
            return "Sunağın 6.5 m önüne gidildi.";
        }

        /// <summary>Her eşyadan birkaç tane verir (envanter ızgarasını doldurmak için).</summary>
        public static string EsyalariVer()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var rng = new System.Random(3);
            foreach (ItemId id in System.Enum.GetValues(typeof(ItemId)))
                for (int i = 0, n = rng.Next(1, 4); i < n; i++) { run.Items.Add(id); run.Stats.ApplyItem(id); }
            foreach (BoonId id in System.Enum.GetValues(typeof(BoonId))) run.Stats.ApplyBoon(id, 1f + rng.Next(0, 3));
            return "Tüm eşyalar ve kutsamalar verildi: " + run.Items.Total;
        }

        public static string TabAc()
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            if (ui == null) return "Play modunda değil.";
            var stats = (StatsPanel)typeof(GameUI).GetField("stats", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);
            if (stats.IsOpen) { RunManager.Instance.SetPaused(false); return "Kapandı."; }
            stats.Open();
            RunManager.Instance.SetPaused(true);
            return "Tab paneli açıldı.";
        }

        static T UiAlan<T>(string ad) where T : class
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            return ui == null ? null : typeof(GameUI).GetField(ad, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui) as T;
        }

        /// <summary>Evrim Kitabı'nı açar ya da kapatır.</summary>
        public static string KitapAc()
        {
            var k = UiAlan<EvrimKitabi>("kitap");
            if (k == null) return "Play modunda değil.";
            if (k.IsOpen) { k.Close(); return "Kitap kapandı."; }
            k.Open();
            return "Kitap açık.";
        }

        /// <summary>Başarımlar panelini açar ya da kapatır.</summary>
        public static string BasarimAc()
        {
            var b = UiAlan<AchievementsPanel>("achievements");
            if (b == null) return "Play modunda değil.";
            if (b.IsOpen) { b.Close(); return "Başarımlar kapandı."; }
            b.Open();
            return "Başarımlar açık.";
        }

        /// <summary>Açık Tab panelinde ilk silahın ayrıntı kutusunu gösterir.</summary>
        public static string TabSilahIpucu()
        {
            var st = UiAlan<StatsPanel>("stats");
            var run = RunManager.Instance;
            if (st == null || run == null || !st.IsOpen) return "Tab paneli açık değil.";
            SkillId id = default;
            foreach (var k in run.Skills.Keys) { id = k; break; }
            typeof(StatsPanel).GetMethod("SilahTip", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(st, new object[] { id, run });
            var tip = (RectTransform)typeof(StatsPanel).GetField("tip", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(st);
            var icerik = (RectTransform)typeof(StatsPanel).GetField("content", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(st);
            var fare = UnityEngine.InputSystem.Mouse.current != null ? UnityEngine.InputSystem.Mouse.current.position.ReadValue() : Vector2.zero;
            return $"{id}: hasar {run.DamageOf(id):0}, dps {run.DpsOf(id):0}, öldürme {run.Kayit.KillsOf(id)}, alınma {run.Kayit.Alinma(id)} | kutu {tip.anchoredPosition} boy {tip.sizeDelta} alan {icerik.rect} fare {fare} ekran {Screen.width}x{Screen.height}";
        }

        /// <summary>Zorluk kilitleri (kayıttaki durum).</summary>
        public static string ZorlukKilitleri()
        {
            var b = AchievementBook.Shared;
            var sb = new System.Text.StringBuilder();
            foreach (Zorluk z in System.Enum.GetValues(typeof(Zorluk))) sb.Append($"{z}:{(b.ZorlukAcik(z) ? "açık" : "kilitli")} ");
            return sb.Append($"toplam öldürme {b.ToplamOldurme}").ToString();
        }

        public static string KartSec1() { RunManager.Instance.Choose(0); return "1. kart seçildi."; }

        static void SetProp(object o, string name, object v) => o.GetType().GetProperty(name).SetValue(o, v);

        internal static object Giris()
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            return ui == null ? null : typeof(GameUI).GetField("giris", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);
        }

        /// <summary>Girişi baştan başlatıp verilen saniyede dondurur (görüntü almak için). GirisDevam sürdürür.</summary>
        static string GirisAn(float t)
        {
            var g = Giris();
            if (g == null) return "Play modunda değil.";
            var tp = g.GetType();
            tp.GetMethod("Begin").Invoke(g, null);
            tp.GetField("t", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(g, t);
            tp.GetMethod("Update").Invoke(g, new object[] { 0f });
            tp.GetField("active", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(g, false);
            return $"giriş {t} sn'de donduruldu. " + GirisDurumu();
        }
        public static string GirisIniste() => GirisAn(0.6f);
        public static string GirisTurda() => GirisAn(3.2f);
        public static string GirisSayi() => GirisAn(5.6f);
        public static string GirisBasla() => GirisAn(7.0f);
        public static string GirisDevam()
        {
            var g = Giris();
            if (g == null) return "Play modunda değil.";
            g.GetType().GetField("active", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(g, true);
            return "sürüyor.";
        }

        /// <summary>Giriş animasyonunun anlık durumu.</summary>

        public static string GirisDurumu()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            return $"started={run.Started} intro={run.IntroActive} lift={run.Player.IntroLift:0.00} yaw={FollowCamera.IntroYawOffset:0.0} elapsed={run.Elapsed:0.00} dusman={EnemyManager.Instance?.Active.Count}";
        }

        /// <summary>Kayda dokunmadan bu koşuya 2 Ele + 2 Yeniden Seç hakkı verir ve kart ekranını açar.</summary>
        public static string KartHakVer()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            SetProp(run, "RerollsLeft", 2); SetProp(run, "RerollsOwned", 2);
            SetProp(run, "BanishesLeft", 2); SetProp(run, "BanishesOwned", 2);
            run.AddXp(run.Xp.XpToNext - run.Xp.Xp);
            return "Haklar verildi, seviye atlatıldı.";
        }

        /// <summary>Ekrandaki kartlar ve elenenler; sonra gerçek koşu durumuyla 3000 çekiliş yapıp elenen kart geldi mi sayar.</summary>
        public static string EleTara()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var f = BindingFlags.NonPublic | BindingFlags.Instance;
            var cur = (List<KulSunagi.UpgradeOption>)typeof(RunManager).GetField("currentChoices", f).GetValue(run);
            var ban = (HashSet<string>)typeof(RunManager).GetField("banned", f).GetValue(run);
            var sb = new StringBuilder();
            sb.Append("ekran=").Append(cur == null ? "-" : string.Join(",", cur.Select(o => o.Key))).Append(" elenen=").Append(string.Join(",", ban));
            var rng = new System.Random(7); int hit = 0;
            for (int i = 0; i < 3000; i++)
                foreach (var o in KulSunagi.UpgradePicker.Pick(run.Skills, run.Stats, rng, luck: run.Stats.Luck, banned: ban))
                    if (ban.Contains(o.Key)) hit++;
            return sb.Append(" sizinti=").Append(hit).ToString();
        }

        /// <summary>Atılma hakkını 3'e çıkarıp birini harcar: göstergede 2 dolu + 1 dolan bölme görünmeli.</summary>
        public static string AtilmaHaklariGoster()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            run.Atilma.HakEkle(); run.Atilma.HakEkle(); run.Atilma.Kullan();
            return $"hak={run.Atilma.Hak}/{run.Atilma.EnCok}";
        }

        public static string KartEle1() { RunManager.Instance.Banish(0); return $"Elendi. kalan ele={RunManager.Instance.BanishesLeft}"; }
        public static string DirilKabul() { RunManager.Instance.AcceptRevive(); var r = RunManager.Instance; return $"ölü={r.PlayerHealth.IsDead} can={r.PlayerHealth.Current:0} bekliyor={r.AwaitingRevive} hak={r.RevivesLeft}"; }

        public static string KartYenidenSec() { RunManager.Instance.Reroll(); return $"Yenilendi. kalan={RunManager.Instance.RerollsLeft}"; }

        /// <summary>Kayda dokunmadan 1 dirilme hakkı verip oyuncuyu öldürür: dirilme sorusu çıkmalı.</summary>
        public static string DirilmeDene()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            SetProp(run, "RevivesLeft", 1);
            run.PlayerHealth.TakeDamage(99999f, run.Elapsed + 100f);
            return "Oyuncu öldürüldü (1 hak).";
        }

        /// <summary>Play modunda: hemen seviye atlatıp kart ekranını açar.</summary>
        public static string KartlariAc()

        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            run.AddXp(run.Xp.XpToNext - run.Xp.Xp);
            return "Seviye atlatıldı.";
        }

        /// <summary>Play modunda: oyuncunun kameradan uzak tarafına balçık ve yarasa koyar (kameraya doğru yürürler).</summary>
        public static string YeniDusmanlariGetir()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var p = run.Player.transform.position;
            var fwd = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, fwd);
            for (int i = -1; i <= 1; i++) EnemyManager.Instance.Spawn(EnemyKind.Spider, p + fwd * 11f + right * (i * 3f));
            EnemyManager.Instance.Spawn(EnemyKind.Bug, p + fwd * 8f + right * 3f);
            EnemyManager.Instance.Spawn(EnemyKind.Mage, p + fwd * 8f - right * 4f);
            EnemyManager.Instance.Spawn(EnemyKind.Rogue, p + fwd * 7f);
            EnemyManager.Instance.Spawn(EnemyKind.Scorpion, p + fwd * 9f - right * 1.5f);
            EnemyManager.Instance.Spawn(EnemyKind.Elite, p + fwd * 12f + right * 1f);
            return "Örümcek, böcek, büyücü, haydut, akrep, ayı getirildi.";
        }

        /// <summary>Play modunda: lav mobları ve bölge elitelerini oyuncunun önüne yayar.</summary>
        public static string LavEliteleriGetir()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var p = run.Player.transform.position;
            var fwd = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, fwd);
            var turler = new[] { EnemyKind.MagmaSlime, EnemyKind.EmberSpirit, EnemyKind.ObsidianGolem, EnemyKind.KorAkrebi, EnemyKind.BlightQueen,
                EnemyKind.ForestTroll, EnemyKind.MushroomGiant, EnemyKind.FrostStalker, EnemyKind.FrozenKing, EnemyKind.ShroudWraith };
            for (int i = 0; i < turler.Length; i++)
            {
                int sira = i / 5, k = i % 5 - 2;
                EnemyManager.Instance.Spawn(turler[i], p + fwd * (9f + sira * 6f) + right * (k * 4.5f));
            }
            return string.Join(", ", turler) + " getirildi.";
        }

        /// <summary>Play modunda: her canlı düşmanın türü, uzaklığı, oyuncuya göre yön açısı, animatör durumu ve görünürlüğü.</summary>
        public static string DusmanDurumu()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var p = run.Player.transform.position;
            var sb = new System.Text.StringBuilder($"zaman {Time.timeScale}, can {run.PlayerHealth.Current:0} | ");
            foreach (var e in EnemyManager.Instance.Active)
            {
                if (e == null || !e.isActiveAndEnabled) continue;
                var d = p - e.transform.position; d.y = 0;
                float aci = Vector3.SignedAngle(Vector3.ProjectOnPlane(e.transform.forward, Vector3.up), d, Vector3.up);
                var a = e.GetComponentInChildren<Animator>();
                string anim = "-";
                if (a != null && a.runtimeAnimatorController != null)
                {
                    var ci = a.GetCurrentAnimatorClipInfo(0);
                    anim = (ci.Length > 0 ? ci[0].clip.name : "?") + $"@{a.GetCurrentAnimatorStateInfo(0).normalizedTime:0.0} hız{a.speed:0.0}";
                }
                var rs = e.GetComponentsInChildren<Renderer>();
                int gor = 0; foreach (var r in rs) if (r.enabled && r.isVisible) gor++;
                var b = rs.Length > 0 ? rs[0].bounds.size : Vector3.zero;
                sb.Append($"{e.kind} {d.magnitude:0.0}m açı {aci:0} anim {anim} görünen {gor}/{rs.Length} boy {b.y:0.0} | ");
            }
            return sb.ToString();
        }

        public static string EjderhaKur() => SahneKurucu.EjderhaKur();

        static string AraBoss(RegionId r)
        {
            var bd = BossDirector.Instance;
            if (bd == null) return "Play modunda değil.";
            typeof(BossDirector).GetMethod("SpawnMiniBoss", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(bd, new object[] { RunManager.Instance, EnemyManager.Instance, Effects.Instance, r });
            return RegionInfo.MiniBossName(r) + " geldi";
        }
        public static string OrumcekAnasi() => AraBoss(RegionId.DonmusMezarlik);
        public static string RuhAyisi() => AraBoss(RegionId.KulluOrman);
        public static string KorAkrebi() => AraBoss(RegionId.LavSunagi);
        public static string AraBossDurumu()
        {
            var sb = new StringBuilder();
            foreach (var e in EnemyManager.Instance.Active)
                if (e.champion) sb.Append($"{e.kind} can={e.hp:0}/{e.maxHp:0} hasar={e.damage:0} r={e.radius:0.0} | ");
            int small = 0;
            foreach (var e in EnemyManager.Instance.Active) if (e.kind == EnemyKind.SpiderSmall) small++;
            return sb + $"yavru={small} ağ={OrumcekAglari.Count} yavaş={OrumcekAglari.PlayerSlowed} oyuncuCan={RunManager.Instance.PlayerHealth.Current:0}";
        }

        /// <summary>Play modunda deneme: oyuncu canı çok yüksek (ölmesin), 4. seviye silah.</summary>
        /// <summary>Kurt Şövalye prefabının köşe dağılımı: her yükseklik bandında x doluluğu (bacak arası boşluğu bulmak için).</summary>
        public static string KurtGeometri()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Data/Prefabs/KurtSovalye.prefab");
            var sb = new StringBuilder();
            float minX = 9, maxX = -9, minZ = 9, maxZ = -9, maxY = 0; int total = 0;
            var pts = new List<Vector3>();
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh; if (m == null) continue;
                var tr = prefab.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                foreach (var v in m.vertices) pts.Add(tr.MultiplyPoint3x4(v));
                sb.Append(mf.name).Append(" v=").Append(m.vertexCount).Append(" sub=").Append(m.subMeshCount).Append(" | ");
            }
            foreach (var smr in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true)) sb.Append("SKIN ").Append(smr.name).Append(" | ");
            foreach (var v in pts) { minX = Mathf.Min(minX, v.x); maxX = Mathf.Max(maxX, v.x); minZ = Mathf.Min(minZ, v.z); maxZ = Mathf.Max(maxZ, v.z); maxY = Mathf.Max(maxY, v.y); total++; }
            sb.Append($"x[{minX:F2},{maxX:F2}] z[{minZ:F2},{maxZ:F2}] ymax {maxY:F2} n {total} || ");
            for (float y = 0f; y < maxY; y += 0.15f)
            {
                var row = new char[30];
                for (int i = 0; i < 30; i++) row[i] = '.';
                float zs = 0; int zc = 0;
                foreach (var v in pts)
                {
                    if (v.y < y || v.y >= y + 0.15f) continue;
                    int i = Mathf.Clamp((int)((v.z + 1.5f) / 3f * 30f), 0, 29);
                    row[i] = '#'; zs += v.z; zc++;
                }
                sb.Append($"y{y:F2} {new string(row)} Z || ");
            }
            return sb.ToString();
        }

        /// <summary>Bir prefabı sahne dışında geçici kamerayla önden/yandan çizip PNG kaydeder (edit modunda, sahneyi kirletmeden).</summary>
        public static string PrefabResmi(string prefabPath, string outPath, float yaw, float legSwing = 0f)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return "prefab yok";
            var go = (GameObject)Object.Instantiate(prefab, new Vector3(5000f, 0f, 5000f), Quaternion.Euler(0f, yaw, 0f));
            go.hideFlags = HideFlags.HideAndDontSave;
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
            var pa = go.GetComponent<ProceduralAnim>();
            if (pa && pa.legLeft) { pa.legLeft.localRotation = Quaternion.Euler(legSwing, 0f, 0f); pa.legRight.localRotation = Quaternion.Euler(-legSwing, 0f, 0f); }
            var lightGo = new GameObject("tmpLight") { hideFlags = HideFlags.HideAndDontSave };
            var li = lightGo.AddComponent<Light>(); li.type = LightType.Directional; li.intensity = 1.6f;
            lightGo.transform.rotation = Quaternion.Euler(35f, yaw + 160f, 0f);
            var camGo = new GameObject("tmpCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.35f, 0.38f, 0.42f);
            cam.orthographic = true; cam.orthographicSize = 1.8f;
            cam.transform.position = new Vector3(5000f, 1.5f, 5000f) + new Vector3(0f, 0f, -10f);
            cam.transform.rotation = Quaternion.identity;
            var rt = new RenderTexture(512, 512, 24);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(512, 512, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); tex.Apply();
            System.IO.File.WriteAllBytes(outPath, tex.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); Object.DestroyImmediate(lightGo);
            return "kaydedildi " + outPath;
        }

        /// <summary>Prefabı sınırlarına sığdırıp yandan ve tepeden çeker; animasyon karesi (klip adı, 0-1) verilebilir.</summary>
        public static string SigdirResim(string prefabPath, string outPath, float yaw, bool top, string clip = null, float t = 0f)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return "prefab yok";
            var at = new Vector3(5000f, 0f, 5000f);
            var go = (GameObject)Object.Instantiate(prefab, at, Quaternion.Euler(0f, yaw, 0f));
            go.hideFlags = HideFlags.HideAndDontSave;
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
            var anim = go.GetComponentInChildren<Animator>();
            if (clip != null && anim != null && anim.runtimeAnimatorController != null)
            {
                var c = anim.runtimeAnimatorController.animationClips.FirstOrDefault(x => x.name.EndsWith(clip));
                if (c != null) c.SampleAnimation(anim.gameObject, c.length * t);
            }
            var rs = go.GetComponentsInChildren<Renderer>(true);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var lightGo = new GameObject("tmpLight") { hideFlags = HideFlags.HideAndDontSave };
            var li = lightGo.AddComponent<Light>(); li.type = LightType.Directional; li.intensity = 1.6f;
            lightGo.transform.rotation = Quaternion.Euler(45f, 200f, 0f);
            var camGo = new GameObject("tmpCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.35f, 0.38f, 0.42f);
            cam.orthographic = true; cam.farClipPlane = 500f;
            cam.orthographicSize = Mathf.Max(b.size.x, b.size.y, b.size.z) * 0.6f;
            cam.transform.position = top ? b.center + Vector3.up * 100f : b.center + Vector3.back * 100f;
            cam.transform.rotation = top ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            var rt = new RenderTexture(512, 512, 24);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(512, 512, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); tex.Apply();
            System.IO.File.WriteAllBytes(outPath, tex.EncodeToPNG());
            RenderTexture.active = null; cam.targetTexture = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); Object.DestroyImmediate(lightGo);
            return $"boyut {b.size}";
        }

        public static string EjderhaResimleri()
        {
            var p = "Assets/_Game/Data/Prefabs/KulEjderhasi.prefab";
            var d = "D:/OyunGelistirme/Proje/komut/";
            return SigdirResim(p, d + "ejder_yan.png", 90f, false, "Walk") + " / " + SigdirResim(p, d + "ejder_ust.png", 0f, true, "Walk")
                 + " / " + SigdirResim(p, d + "ejder_saldiri.png", 90f, false, "Saldiri", 0.53f) + " / " + SigdirResim(p, d + "ejder_olum.png", 90f, false, "Olum", 1f);
        }

        public static string EjderhaKlipleri()
        {
            var p = "Assets/_Game/Data/Prefabs/KulEjderhasi.prefab";
            var d = "D:/OyunGelistirme/Proje/komut/ejk_";
            var sb = new StringBuilder();
            foreach (var c in new[] { "Idle_Stand", "Walk", "Fly", "Saldiri" }) sb.Append(c + ":" + SigdirResim(p, d + c + ".png", 0f, true, c, 0.3f) + " ");
            var anim = AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponentInChildren<Animator>();
            foreach (var c in anim.runtimeAnimatorController.animationClips) sb.Append($"[{c.name} {c.length:0.00}s]");
            return sb.ToString();
        }

        public static string EjderhaEgrileri()
        {
            var sb = new StringBuilder();
            foreach (var c in AssetDatabase.LoadAllAssetsAtPath("Assets/_Game/Art/Monsters/KulEjderhasi.fbx").OfType<AnimationClip>().Where(x => !x.name.StartsWith("__")))
            {
                var bs = AnimationUtility.GetCurveBindings(c);
                var ust = bs.Where(b => b.path.Split('/').Length <= 2).Select(b => b.path + ":" + b.propertyName).Distinct();
                var rx = bs.FirstOrDefault(b => b.path.EndsWith("_rootJoint") && b.propertyName.StartsWith("m_LocalRotation.x"));
                string kok = rx.path != null ? AnimationUtility.GetEditorCurve(c, rx).Evaluate(0f).ToString("0.00") : "-";
                sb.Append($"[{c.name} n={bs.Length} kökRx={kok} üst: {string.Join(",", ust.Take(8))}] ");
            }
            return sb.ToString();
        }

        /// <summary>Bölüm modunda ara bossların doğacakları andaki canı (bölgeye göre).</summary>
        public static string AraBossCanlari()
        {
            var elite = EnemyManager.Types[(int)EnemyKind.Elite];
            var sb = new StringBuilder();
            for (int n = 0; n < ModeRules.StageMiniBossCount; n++)
            {
                float t = ModeRules.MiniBossTime(RunMode.Bolum, n);
                sb.Append($"{n + 1}. ara boss {t / 60f:0.0} dk: ");
                foreach (RegionId r in System.Enum.GetValues(typeof(RegionId)))
                    sb.Append($"{r}={elite.hp * SpawnSchedule.BossHealthCurve(t) * SpawnSchedule.EndlessSurge(t) * RegionInfo.HealthMul(r) * ModeRules.MiniBossHealth * DengeKurallari.SertCan:0} ");
                sb.Append("| ");
            }
            for (int n = 0; n < ModeRules.StageBossCount; n++)
            {
                float t = ModeRules.BossTime(RunMode.Bolum, n);
                var k = ModeRules.BossKindAt(RunMode.Bolum, n, RegionId.KulluOrman);
                var tp = EnemyManager.Types[(int)ModeRules.EnemyKindOf(k)];
                float late = Mathf.Max(1f, SpawnSchedule.BossHealthCurve(t) / SpawnSchedule.BossHealthCurve(240f));
                float hp = tp.hp * late * ModeRules.BossHealthScale(n) * ModeRules.StageBossHealthMul(RunMode.Bolum, k) * ModeRules.BossHealthBuff(k) * DengeKurallari.BossSertCan(k);
                sb.Append($"{ModeRules.BossTitle(k)} {t / 60f:0.0} dk: zorluksuz {hp:0} ");
                foreach (Zorluk z in System.Enum.GetValues(typeof(Zorluk))) sb.Append($"{z}={hp * ZorlukKurallari.BossCanMul(z):0} ");
                sb.Append("| ");
            }
            return sb.ToString();
        }

        public static string KurtHamResim()
        {
            return PrefabResmi("Assets/_Game/Art/Monsters/KurtSovalye_Ham.fbx", "D:/OyunGelistirme/Proje/komut/kurt_ham.png", 90f)
                 + " / " + PrefabResmi("Assets/_Game/Art/Monsters/KurtSovalye.fbx", "D:/OyunGelistirme/Proje/komut/kurt_fbx.png", 90f);
        }

        public static string KurtResimleri()
        {
            var p = "Assets/_Game/Data/Prefabs/KurtSovalye.prefab";
            return PrefabResmi(p, "D:/OyunGelistirme/Proje/komut/kurt_on.png", 180f) + " / "
                 + PrefabResmi(p, "D:/OyunGelistirme/Proje/komut/kurt_yan.png", 90f, 25f);
        }

        // ---------- Silah kıyası: her silah tek başına 6. seviyede, aynı kalabalıkta, oyuncu daire çizerek yürür ----------
        static bool kiyasAcik;
        static Vector3 kiyasMerkez;
        static float kiyasAci;
        static int kiyasOldurme;
        static float kiyasYaricap = 9f;
        static readonly List<Enemy> kuklalar = new List<Enemy>();

        /// <summary>Kukla kıyası: oyuncu 3 m'lik dairede yürür, çevresinde ölmeyen ve kıpırdamayan 40 hedef (2-14 m).</summary>
        public static string SilahKuklaKalabalik() => KuklaKur(40);
        /// <summary>Tek hedef kıyası (boss gibi): 6 m ötede ölmeyen tek kukla.</summary>
        public static string SilahKuklaTek() => KuklaKur(1);

        static string KuklaKur(int n)
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            Olumsuz();
            if (!kiyasAcik) { kiyasMerkez = run.Player.transform.position; EditorApplication.update += KiyasAdim; }
            kiyasAcik = true;
            kiyasSira = -1;
            kiyasYaricap = 3f;
            foreach (var k in kuklalar) if (k != null && k.index >= 0) { k.external = false; k.hp = k.maxHp = 1f; EnemyManager.Instance.Damage(k, 10f, Vector3.zero, SkillId.Kivilcim); }
            kuklalar.Clear();
            var rng = new System.Random(7);
            for (int i = 0; i < n; i++)
            {
                float a = n == 1 ? 0f : (float)(rng.NextDouble() * Mathf.PI * 2f);
                float r = n == 1 ? 6f : Mathf.Sqrt(Mathf.Lerp(4f, 196f, (float)rng.NextDouble()));
                var e = EnemyManager.Instance.Spawn(EnemyKind.Minion, Zemin.Yere(kiyasMerkez + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r));
                if (e == null) continue;
                e.hp = e.maxHp = 1e8f;
                e.external = true;
                kuklalar.Add(e);
            }
            return $"{kuklalar.Count} kukla";
        }

        static float kiyasZaman = 600f;
        static int kiyasSeviye = 6;
        /// <summary>Sonraki kıyas erken oyunu ölçer: 2,5. dakika, silahlar 2. seviyede.</summary>
        public static string KiyasErken() { kiyasZaman = 150f; kiyasSeviye = 2; return "erken"; }
        /// <summary>Sonraki kıyas geç oyunu ölçer: 10. dakika, silahlar 6. seviyede.</summary>
        public static string KiyasGec() { kiyasZaman = 600f; kiyasSeviye = 6; return "geç"; }

        /// <summary>Play modunda: 10. dakikaya sarar, ölümsüz yapar, seviye kartlarını kapatır, oyuncuyu 9 m'lik dairede yürütür.</summary>
        public static string SilahKiyasBasla()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            Olumsuz();
            typeof(RunManager).GetProperty("Elapsed").SetValue(run, kiyasZaman);
            kiyasMerkez = run.Player.transform.position;
            if (!kiyasAcik) EditorApplication.update += KiyasAdim;
            kiyasAcik = true;
            kiyasSira = -1;
            return "kıyas açık";
        }

        static void KiyasAdim()
        {
            var run = RunManager.Instance;
            if (!EditorApplication.isPlaying || run == null) { EditorApplication.update -= KiyasAdim; kiyasAcik = false; return; }
            typeof(RunManager).GetField("pendingLevels", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(run, 0);
            // Sandık/sunak seçimi oyunu durdurmasın; seçimden gelen silah ölçülen silahın yanına eklenmesin
            if (run.CanChoose) run.Choose(0);
            if (run.IsPaused) run.SetPaused(false);
            if (kiyasSira >= 0)
            {
                var skills = (Dictionary<SkillId, int>)typeof(RunManager).GetField("skills", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
                if (skills.Count != 1 || !skills.ContainsKey((SkillId)kiyasSira)) { skills.Clear(); skills[(SkillId)kiyasSira] = kiyasSeviye; }
            }
            if (Time.timeScale <= 0f) Time.timeScale = 1f;
            kiyasAci += Time.deltaTime * 5f / 9f;
            run.Player.transform.position = Zemin.Yere(kiyasMerkez + new Vector3(Mathf.Cos(kiyasAci), 0f, Mathf.Sin(kiyasAci)) * kiyasYaricap);
            foreach (var k in kuklalar) if (k != null && k.index >= 0 && k.external) { k.hp = k.maxHp; k.stun = 1f; }
        }

        /// <summary>Yalnız verilen silah (SkillId sırası) 6. seviyede kalır, hasar sayaçları sıfırlanır.</summary>
        static int kiyasSira = -1;
        /// <summary>Sıradaki silaha geçer (köprü argüman almaz).</summary>
        public static string SilahSiradaki() { kiyasSira = (kiyasSira + 1) % System.Enum.GetValues(typeof(SkillId)).Length; return SilahTek(kiyasSira); }
        /// <summary>O anki silahın sayaçlarını sıfırlar (ısınmadan sonra).</summary>
        public static string SilahSifirla() => SilahTek(System.Math.Max(0, kiyasSira));
        public static string SilahSonucu() => SilahSonuc(System.Math.Max(0, kiyasSira));

        public static string SilahTek(int i)
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var skills = (Dictionary<SkillId, int>)typeof(RunManager).GetField("skills", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
            skills.Clear();
            skills[(SkillId)i] = kiyasSeviye;
            var dmg = (float[])typeof(RunManager).GetField("damageBySkill", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
            System.Array.Clear(dmg, 0, dmg.Length);
            kiyasOldurme = run.Kills;
            return ((SkillId)i).ToString();
        }

        public static string SilahSonuc(int i)
        {
            var run = RunManager.Instance;
            return $"{(SkillId)i}	{run.DamageOf((SkillId)i):0}	{run.Kills - kiyasOldurme}	{EnemyManager.Instance.Active.Count}";
        }

        /// <summary>Kor Zinciri'nin son atışındaki yol uzunluğu ve bekleme süresi.</summary>
        public static string ZincirIz()
        {
            var c = Object.FindAnyObjectByType<ChainSkill>();
            if (c == null) return "zincir yok";
            var f = BindingFlags.NonPublic | BindingFlags.Instance;
            var path = (System.Collections.IList)typeof(ChainSkill).GetField("path", f).GetValue(c);
            return $"yol={path.Count} bekleme={typeof(ChainSkill).GetField("cooldown", f).GetValue(c)} seviye={RunManager.Instance.LevelOf(SkillId.Zincir)} hasar={RunManager.Instance.DamageOf(SkillId.Zincir):0} cdMul={RunManager.Instance.Stats.CooldownMul} dmgMul={RunManager.Instance.Stats.SkillDamageMul(SkillId.Zincir)} genelHasar={RunManager.Instance.Stats.DamageMul}";
        }

        public static string Olumsuz()
        {
            var h = RunManager.Instance.PlayerHealth;
            typeof(Health).GetProperty("Max").SetValue(h, 100000f);
            typeof(Health).GetProperty("Current").SetValue(h, 100000f);
            return "ölümsüz";
        }

        /// <summary>Ejderhanın malzeme/renk durumu (sahnedeki örnek).</summary>
        public static string EjderhaMalzeme()
        {
            var b = BossDirector.Instance?.Boss;
            if (b == null) return "boss yok";
            var sb = new StringBuilder();
            foreach (var r in b.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterial;
                var mpb = new MaterialPropertyBlock();
                r.GetPropertyBlock(mpb);
                sb.AppendLine($"{r.name}: {m.name} shader={m.shader.name} base={m.GetColor("_BaseColor")} tex={(m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "-")} emis={m.GetColor("_EmissionColor")} mpbBase={mpb.GetColor("_BaseColor")} mpbEmis={mpb.GetColor("_EmissionColor")} enabled={r.enabled} pos={r.bounds.center}");
            }
            return sb.ToString();
        }

        /// <summary>Verilen prefabın malzemelerinin ışıma/metal ayrıntıları (editörde).</summary>
        public static string MalzemeAyrinti(string prefab)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Data/Prefabs/{prefab}.prefab");
            if (go == null) return "prefab yok";
            var sb = new StringBuilder();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    var em = m.GetTexture("_EmissionMap"); var mg = m.GetTexture("_MetallicGlossMap");
                    sb.Append($"{r.name}/{m.name} @{AssetDatabase.GetAssetPath(m)}#{m.GetInstanceID()}: kw[{string.Join(",", m.shaderKeywords)}] emis={m.GetColor("_EmissionColor")} emMap={(em ? em.name : "-")} metal={m.GetFloat("_Metallic")} smooth={m.GetFloat("_Smoothness")} mgMap={(mg ? mg.name : "-")} workflow={m.GetFloat("_WorkflowMode")} gi={m.globalIlluminationFlags} | ");
                }
            return sb.ToString();
        }

        /// <summary>Play modunda: oyuncuyu sahadaki bossun 8 m önüne ışınlar.</summary>
        public static string BossaIsinla()
        {
            var b = BossDirector.Instance?.Boss;
            if (b == null) return "boss yok";
            Isinla(b.transform.position + b.transform.forward * 8f);
            return "ışınlandı";
        }

        /// <summary>Play modunda (Bölüm): sıradaki büyük boss Magma Devi olsun, uyarının hemen öncesine sar, oyuncu ölümsüz.</summary>
        public static string MagmaDeviDene()
        {
            var run = RunManager.Instance;
            var bd = BossDirector.Instance;
            if (run == null || bd == null) return "Play modunda değil.";
            typeof(BossDirector).GetField("bossIndex", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(bd, 0);
            typeof(RunManager).GetProperty("Elapsed").SetValue(run, ModeRules.BossTime(run.Mode, 0) - BossDirector.WarningTime - 1f);
            Karsilasmaya(bd, BossSirasi.Sira(run.Mode, 0, true), ModeRules.BossTime(run.Mode, 0));
            typeof(EnemyManager).GetField("nextElite", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(EnemyManager.Instance, run.Elapsed + 60f);
            Olumsuz();
            return $"sıradaki: {bd.CurrentName}, süre {run.Elapsed}";
        }

        /// <summary>Play modunda: sıradaki boss ejderha olsun ve uyarının hemen öncesine sar.</summary>
        /// <summary>Koşu yoksa başlatır, girişi atlar, ölümsüz yapar ve Kül Ejderhası karşılaşmasına ışınlar.</summary>
        public static string EjderhaOnizleme()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            if (!run.Started) run.StartRun(CharacterId.Buyucu, RunMode.Bolum, Zorluk.Normal);
            GameObject.Find("KahramanSecimi")?.SetActive(false);
            var g = Giris();
            g?.GetType().GetMethod("Finish", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(g, null);
            Olumsuz();
            return EjderhayaIsinla();
        }

        public static string BossBoyutu()
        {
            var b = BossDirector.Instance ? BossDirector.Instance.Boss : null;
            if (b == null) return "boss yok";
            var rs = b.GetComponentsInChildren<Renderer>(true);
            var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
            var anim = b.GetComponentInChildren<Animator>();
            var st = anim ? anim.GetCurrentAnimatorClipInfo(0) : null;
            var bas = b.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name.Contains("Teeth_Bottom"));
            var kuyruk = b.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name.Contains("tail.010"));
            string yon = bas && kuyruk ? $"baş-kuyruk yerel {b.transform.InverseTransformDirection(bas.position - kuyruk.position).normalized}" : "kemik yok";
            var oy = RunManager.Instance.Player.transform.position - b.transform.position; oy.y = 0f;
            yon += $" ileri {b.transform.forward} oyuncuya {oy.normalized} açı {Vector3.SignedAngle(b.transform.forward, oy, Vector3.up):0}";
            return $"{yon} konum {b.transform.position} ölçek {b.transform.localScale} sınır {bb.size} merkez {bb.center} görünür {rs.Count(r => r.enabled && r.gameObject.activeInHierarchy)}/{rs.Length} klip {(st != null && st.Length > 0 ? st[0].clip.name : "-")} oyuncu {RunManager.Instance.Player.transform.position}";
        }

        public static string EjderhayaIsinla()
        {
            var run = RunManager.Instance;
            var bd = BossDirector.Instance;
            if (run == null || bd == null) return "Play modunda değil.";
            if (bd.CurrentKind != BossKind.KulEjderhasi)
                typeof(BossDirector).GetField("bossIndex", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(bd, 1);
            typeof(RunManager).GetProperty("Elapsed").SetValue(run, ModeRules.BossTime(run.Mode, 1) - BossDirector.WarningTime - 1f);
            Karsilasmaya(bd, BossSirasi.Sira(run.Mode, 1, true), ModeRules.BossTime(run.Mode, 1));
            // Işınlanınca geride kalan elit sayacı her karede elit doğurmasın
            typeof(EnemyManager).GetField("nextElite", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(EnemyManager.Instance, run.Elapsed + 60f);
            return $"sıradaki: {bd.CurrentName}, süre {run.Elapsed}";
        }

        /// <summary>Boss sırasını k'ıncı karşılaşmaya ve verilen zamana ayarlar (ara boss ölmüş sayılır).</summary>
        static void Karsilasmaya(BossDirector bd, int k, float at)
        {
            if (bd == null || k < 0) return;
            var f = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(BossDirector).GetField("encounter", f).SetValue(bd, k);
            typeof(BossDirector).GetField("nextAt", f).SetValue(bd, at);
            typeof(BossDirector).GetProperty("Mini").SetValue(bd, null);
        }

        /// <summary>Sıradaki ara bossu hemen getirir.</summary>
        public static string AraBossGetir()
        {
            var run = RunManager.Instance; var bd = BossDirector.Instance;
            if (run == null || bd == null) return "Play modunda değil.";
            int k = BossSirasi.Sira(run.Mode, 0, false);
            Karsilasmaya(bd, k, run.Elapsed + 0.5f);
            return $"ara boss geliyor (sıra {k})";
        }

        /// <summary>Boss dışındaki bütün düşmanları öldürür.</summary>
        public static string SahayiTemizle()
        {
            var en = EnemyManager.Instance;
            var list = new List<Enemy>(en.Active);
            int n = 0;
            foreach (var e in list) if (e.index >= 0 && !EnemyRules.IsBoss(e.kind)) { en.Damage(e, e.hp + 1f, Vector3.zero); n++; }
            return n + " düşman temizlendi";
        }

        /// <summary>Sahadaki bossun canı ve ejderhanın konumu/oyuncuya uzaklığı.</summary>
        public static string BossDurumu()
        {
            var bd = BossDirector.Instance;
            var run = RunManager.Instance;
            if (bd == null || run == null) return "Play modunda değil.";
            var b = bd.Boss;
            string s = $"tür={bd.CurrentKind} sahada={bd.HasArrived} yenilen={bd.Defeated} oyuncuCan={run.PlayerHealth.Current:0}/{run.PlayerHealth.Max:0}";
            if (b != null) s += $" bossCan={b.hp:0}/{b.maxHp:0} uzaklık={Vector3.Distance(b.transform.position, run.Player.transform.position):0.0}";
            return s;
        }

        /// <summary>Sahadaki bossu öldürür (zincir: Kemik Lordu → ejderha).</summary>
        /// <summary>Magma Devi'nin saldırı sayacı, sıradaki saldırısı, birikinti sayısı ve ışıma durumu.</summary>
        public static string MagmaDurumu()
        {
            var bd = BossDirector.Instance;
            if (bd == null) return "play yok";
            var f = typeof(BossDirector).GetField("bossMagma", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(bd);
            var t = f.GetType();
            object G(string n) => t.GetField(n).GetValue(f);
            string em = "-";
            if (bd.Boss != null) { var r = bd.Boss.GetComponentInChildren<Renderer>(); if (r) em = r.sharedMaterial.IsKeywordEnabled("_EMISSION") + " " + r.sharedMaterial.GetColor("_EmissionColor"); }
            var st = typeof(BossDirector).GetField("state", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(bd);
            return $"durum={st} ts={Time.timeScale} over={RunManager.Instance.IsOver} boss={(bd.Boss ? bd.Boss.name : "yok")} idx={(bd.Boss ? bd.Boss.index : -9)} sayac={G("counter")} saldiri={G("attack")} t={G("t")} cd={G("cd")} yagmur={((System.Collections.ICollection)G("rain")).Count} birikinti={bd.LavHavuzlari.Count} isima={em}";
        }

        public static string BossuOldur()
        {
            var bd = BossDirector.Instance;
            if (bd == null || bd.Boss == null) return "boss yok";
            EnemyManager.Instance.Damage(bd.Boss, bd.Boss.hp + 1f, Vector3.zero);
            return "öldü; yenilen=" + bd.Defeated + " sıradaki=" + bd.CurrentName + " zaman=" + bd.NextBossTime;
        }

        public static string UcYeniTur()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var p = run.Player.transform.position;
            var fwd = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, fwd);
            for (int i = -1; i <= 1; i++) EnemyManager.Instance.Spawn(EnemyKind.ShieldBearer, p + fwd * 6f + right * (i * 2.2f));
            EnemyManager.Instance.Spawn(EnemyKind.Exploder, p - right * 6f);
            EnemyManager.Instance.Spawn(EnemyKind.Exploder, p - right * 7f + fwd * 1.5f);
            EnemyManager.Instance.Spawn(EnemyKind.Archer, p + right * 9f + fwd * 2f);
            EnemyManager.Instance.Spawn(EnemyKind.Archer, p + right * 10f - fwd * 1f);
            return "kalkanlı x3, kor hortlağı x2, okçu x2";
        }

        /// <summary>Başlangıç silahını en üst seviyeye çıkarıp kart ekranını açar: ilk kart evrim olmalı.</summary>
        public static string EvrimHazirla()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var skills = (Dictionary<SkillId, int>)typeof(RunManager).GetField("skills", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
            var id = CharacterInfo.StartSkill(run.Character);
            skills[id] = SkillInfo.MaxLevel;
            run.AddXp(run.Xp.XpToNext - run.Xp.Xp);
            return $"{SkillInfo.Title(id)} 6. seviye, seviye atlatıldı.";
        }

        /// <summary>Editörün sesini kapatır/açar (Harun başka oyundayken sessiz çalışmak için).</summary>
        /// <summary>Kül Sunağı'nı açar. ornek=true: kayda dokunmadan bellekteki örnek bankayla (400 Kül, birkaç seviye) gösterir.</summary>
        public static string KulDukkaniAc() => KulDukkani(true);
        public static string KulDukkaniGercek() => KulDukkani(false);

        static string KulDukkani(bool ornek)
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            if (ui == null) return "Play modunda değil.";
            var shop = (KulShopPanel)typeof(GameUI).GetField("shop", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);
            if (ornek)
            {
                var demo = new KulBank(new MemoryKulStore());
                demo.Add(2000);
                demo.TryBuy(KulUpgrade.Guc); demo.TryBuy(KulUpgrade.Guc); demo.TryBuy(KulUpgrade.Can);
                demo.TryBuy(KulUpgrade.Miknatis); demo.TryBuy(KulUpgrade.Miknatis); demo.TryBuy(KulUpgrade.Miknatis);
                int spend = demo.Balance - 400;
                var store = (IKulStore)typeof(KulBank).GetField("store", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(demo);
                store.SetInt("Kul.Bakiye", demo.Balance - spend);
                typeof(KulShopPanel).GetField("bank", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(shop, demo);
            }
            shop.Open();
            return ornek ? "Kül Sunağı açık (örnek banka, kayıt değişmedi)" : "Kül Sunağı açık (gerçek kayıt)";
        }

        /// <summary>Kül ve başarım kaydını bu play oturumu için belleğe yönlendirir: test koşuları gerçek kaydı değiştirmez.</summary>
        public static string DemoKayit()
        {
            var store = new MemoryKulStore();
            typeof(KulBank).GetField("shared", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, new KulBank(store));
            typeof(AchievementBook).GetField("shared", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, new AchievementBook(store));
            // Sonsuz rekoru da koru: play modundan çıkınca eski değere döndür
            float saved = PlayerPrefs.GetFloat("SonsuzRekor", 0f);
            void Restore(PlayModeStateChange st)
            {
                if (st != PlayModeStateChange.EnteredEditMode) return;
                PlayerPrefs.SetFloat("SonsuzRekor", saved);
                PlayerPrefs.Save();
                EditorApplication.playModeStateChanged -= Restore;
            }
            EditorApplication.playModeStateChanged += Restore;
            return "Demo kayıt açık (gerçek kayıt ve rekor korunuyor).";
        }

        public static string Rekor() => "Sonsuz rekor: " + ModeRules.FormatTime(PlayerPrefs.GetFloat("SonsuzRekor", 0f));

        public static string BasarimlarAc()
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            if (ui == null) return "Play modunda değil.";
            var p = (AchievementsPanel)typeof(GameUI).GetField("achievements", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);
            p.Open();
            return "Başarımlar açık";
        }

        public static string BasarimlariKapat()
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            var p = (AchievementsPanel)typeof(GameUI).GetField("achievements", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);
            p.Close();
            return "kapandı";
        }

        static Enemy Sampiyon()
        {
            foreach (var e in EnemyManager.Instance.Active) if (e.champion && e.hp > 0f) return e;
            return null;
        }

        public static string AraBossaIsinla()
        {
            var e = Sampiyon();
            if (e == null) return "ara boss yok";
            RunManager.Instance.Player.Teleport(e.transform.position + new Vector3(2.5f, 0f, 0f));
            return $"ışınlandı · ara boss hasarı {e.damage:0.0}, yarıçap {e.radius:0.00}";
        }

        public static string CanDurumu()
        {
            var run = RunManager.Instance;
            var e = Sampiyon();
            string boss = e == null ? "ara boss yok" : $"ara boss hasar {e.damage:0.0} mesafe {Vector3.Distance(e.transform.position, run.Player.transform.position):0.0}";
            return $"t={run.Elapsed:0.0} can {run.PlayerHealth.Current:0.0}/{run.PlayerHealth.Max:0} · {boss} · bitti={run.IsOver}";
        }

        /// <summary>HUD görünümü için: canı %25'e indirir (gecikme izi görünsün), biraz tecrübe verir.</summary>
        public static string HudVitrin()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var h = run.PlayerHealth;
            h.TakeDamage(h.Current - h.Max * 0.25f, float.MaxValue);
            run.AddXp(3);
            return $"can {h.Current:0}/{h.Max:0}, xp {run.Xp.Fraction:0.00}";
        }

        /// <summary>Kart ikonlarını (yeni silah/pasifler dahil) yeniden fotoğraflar.</summary>
        public static string IkonlariYenile()
        {
            var config = AssetDatabase.LoadAssetAtPath<RunConfig>("Assets/_Game/Data/KosuAyarlari.asset");
            if (config == null) return "KosuAyarlari yok.";
            KartGorselleri.Kur(config);
            AssetDatabase.SaveAssets();
            return $"silah ikonu {config.skillIcons.Length} (boş {config.skillIcons.Count(x => x == null)}), pasif {config.passiveIcons.Length} (boş {config.passiveIcons.Count(x => x == null)})";
        }

        /// <summary>Alev İzi ve Buz Mızrağı'nı 4. seviyeden verir, iki yeni pasifi ekler, etrafa düşman döker.</summary>
        public static string YeniSilahlar()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var skills = (Dictionary<SkillId, int>)typeof(RunManager).GetField("skills", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
            skills[SkillId.Alev] = 4;
            skills[SkillId.Buz] = 4;
            if (run.Stats.LevelOf(PassiveId.KanEmici) == 0) run.Stats.Apply(PassiveId.KanEmici);
            if (run.Stats.LevelOf(PassiveId.DevAvcisi) == 0) run.Stats.Apply(PassiveId.DevAvcisi);
            var p = run.Player.transform.position;
            for (int i = 0; i < 24; i++)
            {
                float ang = i / 24f * Mathf.PI * 2f;
                EnemyManager.Instance.Spawn(EnemyKind.Minion, p + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * (7f + (i % 3) * 2f));
            }
            for (int i = 0; i < 3; i++) EnemyManager.Instance.Spawn(EnemyKind.Elite, p + new Vector3(10f, 0f, -4f + i * 4f));
            return $"Alev 4, Buz 4, kan emici {run.Stats.LifeSteal:0.000}, dev avcısı {run.Stats.BigGameDamage:0.00}";
        }

        /// <summary>Oyuncuyu yavaşça daire çizerek yürütür (Alev İzi'nin izini görmek için) — Calisan ile aynı mantık değil, tek seferlik konum kaydırma.</summary>
        public static string Kaydir()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var t = run.Player.transform;
            t.position += new Vector3(2.2f, 0f, 0.8f);
            return "oyuncu kaydırıldı: " + t.position;
        }

        /// <summary>Alev vitrini: oyuncu yerinde durur, 4 m çevresinde ölümsüz 4 kukla; yalnız Alev 6. seviyede.</summary>
        public static string AlevVitrin()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            KuklaKur(0);
            kiyasYaricap = 0f;
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2f + 0.4f;
                var e = EnemyManager.Instance.Spawn(EnemyKind.Minion, Zemin.Yere(kiyasMerkez + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 4f));
                if (e == null) continue;
                e.hp = e.maxHp = 1e8f;
                e.external = true;
                kuklalar.Add(e);
            }
            kiyasSira = (int)SkillId.Alev;
            return SilahTek(kiyasSira) + $" {kuklalar.Count} kukla";
        }

        /// <summary>Alev Çemberi parçacıkları: yanık alevi ve halka dili sayısı, yananların yeri.</summary>
        public static string AlevParcacik()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var flame = run.GetComponent<FlameTrailSkill>();
            var t = typeof(FlameTrailSkill);
            var f = (ParticleSystem)t.GetField("flames", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(flame);
            var h = (ParticleSystem)t.GetField("halka", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(flame);
            var yanan = (System.Collections.IDictionary)t.GetField("yananlar", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(flame);
            var sb = new StringBuilder($"yanik {f.particleCount} halka {h.particleCount} yanan {yanan.Count} oyuncu {run.Player.transform.position} |");
            foreach (var k in yanan.Keys) { var e = (Enemy)k; sb.Append($" {e.kind} {e.transform.position} r{e.radius:0.0}"); }
            var dizi = new ParticleSystem.Particle[3];
            int n = f.GetParticles(dizi);
            for (int i = 0; i < n; i++) sb.Append($" | p{dizi[i].position} boy{dizi[i].GetCurrentSize(f):0.00} renk{dizi[i].GetCurrentColor(f)}");
            var r = f.GetComponent<ParticleSystemRenderer>();
            sb.Append($" | aktif {f.gameObject.activeInHierarchy} rend {r.enabled} katman {f.gameObject.layer} halkaKatman {h.gameObject.layer} sinir {r.bounds} yerel {f.main.simulationSpace}");
            return sb.ToString();
        }

        public static string SilahDurumu()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var sb = new StringBuilder();
            sb.Append($"timeScale {Time.timeScale}, duraklama {run.IsPaused}, oyuncu {run.Player.transform.position} | ");
            var flame = run.GetComponent<FlameTrailSkill>();
            var yanan = (System.Collections.ICollection)typeof(FlameTrailSkill).GetField("yananlar", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(flame);
            sb.Append($"yanan düşman {yanan.Count} tutuşma {FlameTrailSkill.ToplamTutusma} sekme {FlameTrailSkill.ToplamSekme} | ");
            foreach (var e in EnemyManager.Instance.Active)
                if (e.kind != EnemyKind.Minion) sb.Append($"{e.kind} can {e.hp:0}/{e.maxHp:0} yavaş {e.slow:0.00} uzaklık {Vector3.Distance(e.transform.position, run.Player.transform.position):0.0} | ");
            return sb.ToString();
        }

        /// <summary>15. dakika civarı tipik bir kurulum (6 silah, birkaç pasif), tecrübe kapalı; süreyi Kemik Lordu'nun hemen öncesine sarar.</summary>
        public static string GecOyun()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var skills = (Dictionary<SkillId, int>)typeof(RunManager).GetField("skills", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
            skills.Clear();
            skills[SkillId.Kivilcim] = 6; skills[SkillId.Bicak] = 6; skills[SkillId.Yildirim] = 6;
            skills[SkillId.Halka] = 5; skills[SkillId.Balta] = 5; skills[SkillId.Buz] = 4;
            var st = run.Stats;
            for (int i = 0; i < 3; i++) st.Apply(PassiveId.Guc);
            for (int i = 0; i < 2; i++) { st.Apply(PassiveId.SeriEl); st.Apply(PassiveId.Genislik); st.Apply(PassiveId.Dayaniklilik); st.Apply(PassiveId.Zirh); }
            st.Evolve(SkillId.Kivilcim);
            st.AddXp(-st.XpMul);
            run.PlayerHealth.SetMax(st.MaxHealth, fill: true);
            typeof(RunManager).GetProperty("Elapsed").SetValue(run, ModeRules.BossTime(run.Mode, 0) - BossDirector.WarningTime - 1f);
            Karsilasmaya(BossDirector.Instance, BossSirasi.Sira(run.Mode, 0, true), ModeRules.BossTime(run.Mode, 0));
            typeof(EnemyManager).GetField("nextElite", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(EnemyManager.Instance, run.Elapsed + 600f);
            return $"mod {run.Mode}, süre {run.Elapsed:0}, can {st.MaxHealth:0}, zırh {st.Armor:0.00}, hasar x{st.DamageMul:0.00}";
        }

        public static string KurtKur() => SahneKurucu.KurtKur();
        public static string TaziKur() => SahneKurucu.TaziKur();

        static string Kamera(float yaw, float pitch, float dist)
        {
            if (FollowCamera.Instance == null) return "Kamera yok.";
            FollowCamera.Instance.SetView(yaw, pitch, dist);
            return FollowCamera.Instance.Describe();
        }
        public static string KameraAlcak() => Kamera(135f, 15f, 12f);
        public static string KameraUzak() => Kamera(250f, 75f, 34f);
        public static string KameraVarsayilan() => Kamera(0f, 48f, 18f);

        static string donusRapor = "henüz yok";
        /// <summary>Kamerayı ~2 sn fareyle sürükler gibi döndürür; her kare oyuncunun ekrandaki yerini ölçer (sallanma testi).</summary>
        public static string KameraDonusOlc()
        {
            var cam = Camera.main; var fc = FollowCamera.Instance; var run = RunManager.Instance;
            if (cam == null || fc == null || run == null) return "Play modunda değil.";
            int n = 0; float maxOff = 0f, sumOff = 0f, maxJump = 0f; float lastYaw = cam.transform.eulerAngles.y, lastStep = -1f, stepVar = 0f;
            var rnd = new System.Random(3);
            void Tick()
            {
                if (!Application.isPlaying || n >= 140) { EditorApplication.update -= Tick; donusRapor = Ozet(); return; }
                // gerçek fare gibi düzensiz: kare başına 4–9 piksel sağa, biraz yukarı-aşağı
                fc.Nudge((float)(4 + rnd.NextDouble() * 5) * 0.2f, (float)(rnd.NextDouble() - 0.5) * 0.4f);
                var vp = cam.WorldToViewportPoint(run.Player.transform.position + Vector3.up);
                float off = new Vector2(vp.x - 0.5f, vp.y - 0.5f).magnitude;
                maxOff = Mathf.Max(maxOff, off); sumOff += off;
                float y = cam.transform.eulerAngles.y, step = Mathf.Abs(Mathf.DeltaAngle(lastYaw, y));
                if (lastStep >= 0f) { stepVar += Mathf.Abs(step - lastStep); maxJump = Mathf.Max(maxJump, Mathf.Abs(step - lastStep)); }
                lastStep = step; lastYaw = y; n++;
            }
            string Ozet() => $"{n} kare | oyuncu merkezden sapma ort {sumOff / Mathf.Max(1, n):0.000} en çok {maxOff:0.000} (ekran oranı) | açı adımı değişimi ort {stepVar / Mathf.Max(1, n - 1):0.00}° en çok {maxJump:0.00}°";
            EditorApplication.update += Tick;
            return "başladı";
        }
        public static string KameraDonusRapor() => donusRapor;

        public static string KameraDurumu() => FollowCamera.Instance ? FollowCamera.Instance.Describe() : "Kamera yok.";
        /// <summary>Dağ halkasına sırtını dönüp alçak açıdan bakar: tepe araya girince kamera öne gelmeli.</summary>
        public static string KameraDagKenari()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            run.Player.Teleport(Zemin.Yere(new Vector3(0f, 0f, Zemin.OynanisYaricapi - 8f), 0.3f));
            return Kamera(180f, 15f, 34f);
        }

        /// <summary>Oyuncunun önüne 2 Kül Tazısı koyar (sıçrama menzilinin hemen dışına).</summary>

        public static string TaziGetir()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var p = run.Player.transform.position;
            for (int i = -1; i <= 1; i += 2) EnemyManager.Instance.Spawn(EnemyKind.Hound, p + new Vector3(i * 4f, 0f, 13f));
            return "2 kül tazısı";
        }

        public static string TaziDurumu()
        {
            var sb = new StringBuilder();
            var pp = RunManager.Instance.Player.transform.position;
            foreach (var e in EnemyManager.Instance.Active)
                if (e.kind == EnemyKind.Hound) sb.Append($"can {e.hp:0}/{e.maxHp:0} sıçrayış {e.charge:0.00} yükseklik {e.transform.position.y - Zemin.Yukseklik(e.transform.position.x, e.transform.position.z):0.0} uzaklık {Vector3.Distance(e.transform.position, pp):0.0} | ");
            return sb.Length == 0 ? "tazı yok" : $"oyuncu can {RunManager.Instance.PlayerHealth.Current:0} | " + sb;
        }


        /// <summary>Oyuncunun önüne 3 Kurt Şövalye koyar.</summary>
        public static string KurtGetir()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var p = run.Player.transform.position;
            for (int i = -1; i <= 1; i++) EnemyManager.Instance.Spawn(EnemyKind.Knight, p + new Vector3(i * 3f, 0f, 11f));
            return "3 kurt şövalye";
        }

        public static string KurtDurumu()
        {
            var sb = new StringBuilder();
            foreach (var e in EnemyManager.Instance.Active)
                if (e.kind == EnemyKind.Knight) sb.Append($"can {e.hp:0}/{e.maxHp:0} hücum {e.charge:0.00} uzaklık {Vector3.Distance(e.transform.position, RunManager.Instance.Player.transform.position):0.0} | ");
            return sb.Length == 0 ? "kurt yok" : sb.ToString();
        }

        public static string BuzDurumu()
        {
            int slowed = 0, total = 0;
            foreach (var e in EnemyManager.Instance.Active) { total++; if (e.slow > 0f) slowed++; }
            return $"yavaş {slowed}/{total}, can {RunManager.Instance.PlayerHealth.Current:0}/{RunManager.Instance.PlayerHealth.Max:0}, Alev hasarı {RunManager.Instance.DamageOf(SkillId.Alev):0}, Buz hasarı {RunManager.Instance.DamageOf(SkillId.Buz):0}";
        }

        // ---------- Oto Oyuncu (bot) ----------
        static string BotBaslat(RunMode mode, CharacterId hero, float hiz, float beceri = 1f)
        {
            if (!Application.isPlaying) return "Play modunda değil.";
            DemoKayit();
            EditorUtility.audioMasterMute = true;
            OtoOyuncu.Begin(hero, mode, hiz, beceri);
            return $"Bot başladı ({mode}, {hero}, x{hiz}, beceri {beceri}). Rapor: {OtoOyuncu.ReportPath}";
        }
        public static string BotBolum() => BotBaslat(RunMode.Bolum, CharacterId.Buyucu, 3f);
        public static string BotBolumSovalye() => BotBaslat(RunMode.Bolum, CharacterId.Sovalye, 3f);
        public static string BotBolumBarbar() => BotBaslat(RunMode.Bolum, CharacterId.Barbar, 3f);
        public static string BotSonsuz() => BotBaslat(RunMode.Sonsuz, CharacterId.Sovalye, 3f);
        public static string BotSonsuzBarbar() => BotBaslat(RunMode.Sonsuz, CharacterId.Barbar, 3f);
        public static string BotBolumOrta() => BotBaslat(RunMode.Bolum, CharacterId.Haydut, 3f, 0.55f);
        public static string BotSonsuzOrta() => BotBaslat(RunMode.Sonsuz, CharacterId.Barbar, 3f, 0.55f);
        public static string BotSonsuzHaydut() => BotBaslat(RunMode.Sonsuz, CharacterId.Haydut, 3f);
        public static string BotDurumu()
        {
            var b = OtoOyuncu.Instance;
            var run = RunManager.Instance;
            if (b == null) return "Bot yok.";
            if (b.Finished) return "BİTTİ | " + b.Summary.Replace('\n', ' ').Replace('\r', ' ');
            return run == null ? "koşu yok" : $"sürüyor {ModeRules.FormatTime(run.Elapsed)} · sv {run.Xp.Level} · can {run.PlayerHealth?.Current:0} · ölüm {run.Kills} · hız {Time.timeScale}";
        }

        /// <summary>Görsel kontrol: oyuncunun çevresine kemik çemberi ve önüne doğru gelen ateş duvarı koyar.</summary>
        public static string TehlikeGoster()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var p = run.Player.transform.position;
            DashHazards.SpawnRing(p, 1f);
            DashHazards.SpawnWall(p + new Vector3(0f, 0f, 9f), Vector3.back, 1f);
            return "çember ve duvar kondu";
        }

        /// <summary>Görsel kontrol: oyuncunun çevresine her özellikten birer elit koyar.</summary>
        public static string ElitOzellikleri()
        {
            var run = RunManager.Instance;
            var en = EnemyManager.Instance;
            if (run == null || en == null) return "Play modunda değil.";
            var p = run.Player.transform.position;
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + 0.4f;
                var e = en.Spawn(EnemyKind.Elite, p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 6f);
                en.ApplyAffix(e, (EliteAffix)(i + 1));
            }
            return "4 özellikli elit kondu";
        }

        /// <summary>Görsel kontrol: Kül Kasırgası 6. seviye ve Kül Öfkesi dolu.</summary>
        public static string KasirgaVeOfke()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var skills = (Dictionary<SkillId, int>)typeof(RunManager).GetField("skills", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
            skills[SkillId.Kasirga] = 6;
            if (KulOfkesi.Instance) KulOfkesi.Instance.DebugFill();
            return "kasırga 6, öfke dolu";
        }

        public static string Zincir()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var skills = (Dictionary<SkillId, int>)typeof(RunManager).GetField("skills", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
            skills[SkillId.Zincir] = 6;
            return "zincir 6";
        }

        public static string ZincirHasari() => RunManager.Instance == null ? "Play modunda değil." : $"zincir hasarı {RunManager.Instance.DamageOf(SkillId.Zincir):0}, kıvılcım {RunManager.Instance.DamageOf(SkillId.Kivilcim):0}";

        public static string KanAyiDurum() => KanAyi.Debug;
        /// <summary>Kan Ayı'nı uyarısız hemen başlatır.</summary>
        public static string KanAyiBaslat()
        {
            if (RunManager.Instance == null) return "Play modunda değil.";
            var f = BindingFlags.NonPublic | BindingFlags.Static;
            typeof(KanAyi).GetField("next", f).SetValue(null, RunManager.Instance.Elapsed);
            typeof(KanAyi).GetField("warned", f).SetValue(null, true);
            return "başlıyor";
        }
        public static string KanAyiCagir() { if (RunManager.Instance == null) return "Play modunda değil."; KanAyi.Soon(RunManager.Instance.Elapsed); return KanAyi.Debug; }
        public static string KanAyiDurumu() => KanAyi.Debug + $", yoğunluk {KanAyi.Intensity:0.00}";

        public static string BolgeOrman() => RegionDirector.Instance == null ? "Play modunda değil." : RegionDirector.Instance.DebugSetRegion(RegionId.KulluOrman);
        public static string BolgeMezarlik() => RegionDirector.Instance == null ? "Play modunda değil." : RegionDirector.Instance.DebugSetRegion(RegionId.DonmusMezarlik);
        public static string BolgeLav() => RegionDirector.Instance == null ? "Play modunda değil." : RegionDirector.Instance.DebugSetRegion(RegionId.LavSunagi);

        public static string OfkeDurumu()
        {
            var o = KulOfkesi.Instance; var run = RunManager.Instance;
            if (o == null || run == null) return "yok";
            return $"dolu %{o.Fraction * 100f:0} kullanım {o.Uses} seçimde={run.IsChoosing} kartVar={run.CanChoose} zaman={Time.timeScale}";
        }

        public static string AyazBaslat() => RegionDirector.Instance ? RegionDirector.Instance.DebugWind(true) : "yok";
        public static string AyazDurumu() => RegionDirector.Instance ? RegionDirector.Instance.DebugWind(false) : "yok";

        /// <summary>Oyuncuya en yakın sunakta meydan okumayı hemen başlatır.</summary>
        public static string SinavBaslat()
        {
            var run = RunManager.Instance;
            if (run == null) return "yok";
            Altar best = null; float bd = float.MaxValue;
            foreach (var x in Altar.All)
            {
                float d = (x.transform.position - run.Player.transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = x; }
            }
            if (best == null) return "sunak yok";
            best.DebugStartTrial();
            return $"başladı: {best.TrialRemaining} elit";
        }
        public static string SinavDurumu()
        {
            var t = Altar.ActiveTrial;
            int sinav = 0; foreach (var x in Altar.All) if (x.type == Altar.AltarType.Sinav) sinav++;
            return t == null ? $"meydan okuma yok (sınav sunağı: {sinav})" : $"{t.TrialRemaining} elit, {t.TrialTimeLeft:0.0} sn";
        }

        public static string RuhCagir() => RegionDirector.Instance ? RegionDirector.Instance.DebugSpirit(true) : "yok";
        /// <summary>Sahayı temizler, her sürü türünden birini kameranın önüne dizer ve zamanı durdurur (VAT görsel kontrolü).</summary>
        public static string VatVitrin()
        {
            var en = EnemyManager.Instance; var run = RunManager.Instance;
            if (en == null || run == null) return "Play modunda değil.";
            SahayiTemizle();
            Kamera(180f, 22f, 13f);
            var p = run.Player.transform.position;
            var fwd = Quaternion.Euler(0f, 180f, 0f) * Vector3.forward;
            var right = Vector3.Cross(Vector3.up, fwd);
            var kinds = new[] { EnemyKind.Minion, EnemyKind.Rogue, EnemyKind.Exploder, EnemyKind.ShieldBearer, EnemyKind.Archer, EnemyKind.Mage, EnemyKind.Elite,
                EnemyKind.Spider, EnemyKind.SpiderSmall, EnemyKind.Bug, EnemyKind.Scorpion, EnemyKind.Hound, EnemyKind.Knight };
            int n = 0;
            for (int i = 0; i < kinds.Length; i++)
            {
                var at = p - fwd * (4f + (i % 2) * 3f) + right * ((i - kinds.Length / 2) * 1.5f);
                if (en.Spawn(kinds[i], at) != null) n++;
            }
            Time.timeScale = 0f;
            return n + " düşman dizildi, zaman durdu";
        }
        /// <summary>Kalkanlı ve okçuyu yakından gösterir (silah tutuşu kontrolü); yaw ile yandan/önden bakılır.</summary>
        public static string SilahVitrin() => SilahVitrinYaw(180f);
        public static string SilahVitrinYan() => SilahVitrinYaw(90f);
        static string SilahVitrinYaw(float yaw)
        {
            var en = EnemyManager.Instance; var run = RunManager.Instance;
            if (en == null || run == null) return "Play modunda değil.";
            SahayiTemizle();
            Kamera(yaw, 12f, 8f);
            var p = run.Player.transform.position;
            var fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            var right = Vector3.Cross(Vector3.up, fwd);
            en.Spawn(EnemyKind.ShieldBearer, p - fwd * 3.5f - right * 1.6f);
            en.Spawn(EnemyKind.Archer, p - fwd * 3.5f + right * 1.6f);
            Time.timeScale = 0f;
            return "kalkanlı + okçu dizildi";
        }
        // ---- Silah tutuşu canlı önizleme: VAT'sız (Animator'lı) kalkanlı + okçu; açılar dosyadan okunur ----
        const string SilahAciDosyasi = "D:/OyunGelistirme/Proje/komut/silah_aci.txt";
        static readonly List<GameObject> silahOnizleme = new List<GameObject>();
        static readonly Dictionary<Transform, Vector3> silahIlkKonum = new Dictionary<Transform, Vector3>();

        /// <summary>Kameranın önüne iki dizi kurar: önden bakan ve yandan görünen kalkanlı/okçu (koşu animasyonu oynar).</summary>
        public static string SilahOnizle()
        {
            var run = RunManager.Instance; var cam = Camera.main;
            if (run == null || cam == null) return "Play modunda değil.";
            SahayiTemizle();
            foreach (var g in silahOnizleme) if (g) Object.Destroy(g);
            silahOnizleme.Clear(); silahIlkKonum.Clear();
            Kamera(180f, 10f, 9f);
            var f = cam.transform.forward; f.y = 0f; f.Normalize();
            var right = Vector3.Cross(Vector3.up, f);
            var c = run.Player.transform.position - f * 3.2f; // oyuncu ile kamera arasında, yakın
            var cfg = run.Config;
            Enemy.VatDevreDisi = true;
            try
            {
                int i = 0;
                foreach (var pf in new[] { cfg.shieldPrefab, cfg.archerPrefab })
                {
                    for (int yan = 0; yan < 2; yan++)
                    {
                        var at = c + right * ((i * 2 + yan) * 1.9f - 2.85f);
                        var rot = Quaternion.LookRotation(yan == 0 ? -f : -right);
                        var g = Object.Instantiate(pf, Zemin.Yere(at), rot);
                        g.GetComponent<Enemy>().enabled = false;
                        silahOnizleme.Add(g);
                    }
                    i++;
                }
            }
            finally { Enemy.VatDevreDisi = false; }
            foreach (var g in silahOnizleme)
                foreach (var t in g.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Silah_") && t.childCount > 0) silahIlkKonum[t.GetChild(0)] = t.GetChild(0).localPosition;
            return SilahAcisiUygula();
        }

        /// <summary>silah_aci.txt satırları: "kalkan ax ay az px py pz" / "ok ...". Açı (derece) tutucuya, konum (m) silaha uygulanır.</summary>
        public static string SilahAcisiUygula()
        {
            if (!System.IO.File.Exists(SilahAciDosyasi)) return "dosya yok";
            var sb = new System.Text.StringBuilder();
            foreach (var satir in System.IO.File.ReadAllLines(SilahAciDosyasi))
            {
                var p = satir.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (p.Length < 7) continue;
                var v = p.Skip(1).Take(6).Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                string ad = p[0] == "kalkan" ? "Silah_Skeleton_Shield_Large_A" : "Silah_Skeleton_Crossbow";
                foreach (var g in silahOnizleme)
                    foreach (var t in g.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name != ad || t.childCount == 0) continue;
                        t.localRotation = Quaternion.Euler(v[0], v[1], v[2]);
                        var ch = t.GetChild(0);
                        if (silahIlkKonum.TryGetValue(ch, out var ilk)) ch.localPosition = ilk + new Vector3(v[3], v[4], v[5]) / t.lossyScale.x;
                    }
                sb.Append(satir).Append(" | ");
            }
            return sb.ToString();
        }
        /// <summary>
        /// Önizlemedeki silahların karakter eksenlerine göre yönü (x sağ, y yukarı, z ileri).
        /// Kalkan: en ince eksen (yüz). Arbalet: en uzun eksen (gövde), işaret geniş ucu (yay kolları) gösterir.
        /// </summary>
        public static string SilahYonRaporu()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var g in silahOnizleme)
            {
                if (!g) continue;
                foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
                {
                    var h = mf.transform; while (h != null && !h.name.StartsWith("Silah_")) h = h.parent;
                    if (h == null || mf.sharedMesh == null) continue;
                    var b = mf.sharedMesh.bounds.size;
                    int ince = b.x <= b.y && b.x <= b.z ? 0 : (b.y <= b.z ? 1 : 2);
                    int uzun = b.x >= b.y && b.x >= b.z ? 0 : (b.y >= b.z ? 1 : 2);
                    Vector3 Eksen(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;
                    bool kalkan = h.name.Contains("Shield");
                    var yerel = Eksen(kalkan ? ince : uzun);
                    if (!kalkan)
                    {
                        // Geniş uç: uzun eksenin iki ucundaki köşelerin yayılımı
                        var v = mf.sharedMesh.vertices; float lo = float.MaxValue, hi = float.MinValue;
                        foreach (var p in v) { float t = Vector3.Dot(p, yerel); lo = Mathf.Min(lo, t); hi = Mathf.Max(hi, t); }
                        float wLo = 0f, wHi = 0f, esik = (hi - lo) * 0.2f;
                        foreach (var p in v)
                        {
                            float t = Vector3.Dot(p, yerel); float w = (p - yerel * t).magnitude;
                            if (t < lo + esik) wLo = Mathf.Max(wLo, w); else if (t > hi - esik) wHi = Mathf.Max(wHi, w);
                        }
                        if (wLo > wHi) yerel = -yerel;
                    }
                    var dunya = mf.transform.TransformDirection(yerel).normalized;
                    var kar = g.transform.InverseTransformDirection(dunya);
                    sb.Append($"{(kalkan ? "kalkan yüz" : "ok ön")}=({kar.x:0.00},{kar.y:0.00},{kar.z:0.00}) ");
                    break;
                }
            }
            return sb.ToString();
        }
        /// <summary>
        /// Önizlemedeki tutucuların açısını hesaplayıp uygular. Pozlar aynı karede dondurulur.
        /// Kalkan: ince eksen ileri, uzun eksen yukarı. Arbalet: uzun eksen (yay ucu) ileri, ince eksen yukarı.
        /// silah_ters.txt içinde "kalkan" / "ok" geçerse o silahın ileri yönü ters çevrilir.
        /// </summary>
        public static string SilahHizala()
        {
            string ters = System.IO.File.Exists("D:/OyunGelistirme/Proje/komut/silah_ters.txt")
                ? System.IO.File.ReadAllText("D:/OyunGelistirme/Proje/komut/silah_ters.txt") : "";
            var sb = new System.Text.StringBuilder();
            foreach (var g in silahOnizleme)
            {
                if (!g) continue;
                var an = g.GetComponentInChildren<Animator>();
                if (an) { an.speed = 1f; an.Play(an.GetCurrentAnimatorStateInfo(0).fullPathHash, 0, 0.25f); an.Update(0f); an.speed = 0f; }
                foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
                {
                    var h = mf.transform; while (h != null && !h.name.StartsWith("Silah_")) h = h.parent;
                    if (h == null || mf.sharedMesh == null) continue;
                    var b = mf.sharedMesh.bounds.size;
                    int ince = b.x <= b.y && b.x <= b.z ? 0 : (b.y <= b.z ? 1 : 2);
                    int uzun = b.x >= b.y && b.x >= b.z ? 0 : (b.y >= b.z ? 1 : 2);
                    Vector3 Eksen(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;
                    bool kalkan = h.name.Contains("Shield");
                    Vector3 ileri, yukari;
                    if (kalkan) { ileri = Eksen(ince); yukari = Eksen(uzun); }
                    else
                    {
                        ileri = Eksen(uzun); yukari = Eksen(ince);
                        var v = mf.sharedMesh.vertices; float lo = float.MaxValue, hi = float.MinValue;
                        foreach (var p in v) { float t = Vector3.Dot(p, ileri); lo = Mathf.Min(lo, t); hi = Mathf.Max(hi, t); }
                        float wLo = 0f, wHi = 0f, esik = (hi - lo) * 0.2f;
                        foreach (var p in v)
                        {
                            float t = Vector3.Dot(p, ileri); float w = (p - ileri * t).magnitude;
                            if (t < lo + esik) wLo = Mathf.Max(wLo, w); else if (t > hi - esik) wHi = Mathf.Max(wHi, w);
                        }
                        if (wLo > wHi) ileri = -ileri;
                    }
                    if (ters.Contains(kalkan ? "kalkan" : "ok")) ileri = -ileri;
                    var B = Quaternion.LookRotation(ileri, yukari);
                    var M = Quaternion.Inverse(h.rotation) * mf.transform.rotation;
                    var Q = Quaternion.Inverse(h.parent.rotation) * g.transform.rotation * Quaternion.Inverse(B) * Quaternion.Inverse(M);
                    h.localRotation = Q;
                    var e = Q.eulerAngles;
                    sb.Append($"{(kalkan ? "kalkan" : "ok")} {e.x:0} {e.y:0} {e.z:0} ; ");
                    break;
                }
            }
            return sb.ToString().Replace(',', '.');
        }
        public static string ZamaniAc() { Time.timeScale = 1f; return "zaman akıyor"; }
        public static string VatDurum() => KulSunagi.SuruCizici.Durum();
        public static string MinimapDurumu()
        {
            var d = Object.FindFirstObjectByType<KulSunagi.NoktaKatmani>();
            if (d == null) return "nokta katmanı yok";
            var cr = d.canvasRenderer; if (cr == null) return "CanvasRenderer yok";
            return $"etkin {d.isActiveAndEnabled} canvas {(d.canvas ? d.canvas.name : "yok")} cull {cr.cull} alpha {cr.GetAlpha()} rect {d.rectTransform.rect} dunya {d.rectTransform.position} katman {d.gameObject.layer} doku {(d.mainTexture ? d.mainTexture.name : "yok")} ebeveyn {d.transform.parent.name}/{d.transform.parent.parent.name}";
        }

        /// <summary>Her VAT malzemesinin kaynak malzemesiyle karşılaştırması (doku/renk kaybı teşhisi).</summary>
        public static string VatMalzemeDurumu()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Data/Prefabs" }))
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
                var en = pf.GetComponent<Enemy>();
                if (en == null || en.vat == null) continue;
                sb.Append(pf.name).Append(": ");
                foreach (var m in en.vat.malzemeler)
                    sb.Append($"[{m.name} base={(m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "YOK")} col={m.GetColor("_BaseColor")} ] ");
                sb.Append("| kaynak: ");
                foreach (var r in pf.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                        if (m) sb.Append($"[{m.name} {m.shader.name} base={(m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : (m.HasProperty("_MainTex") && m.GetTexture("_MainTex") ? "MainTex:" + m.GetTexture("_MainTex").name : "YOK"))}] ");
                sb.Append(" ;; ");
            }
            return sb.ToString();
        }
        public static string RuhDurumu() => RegionDirector.Instance ? RegionDirector.Instance.DebugSpirit(false) : "yok";
        /// <summary>Oyuncuyu ruhun yanına ışınlar (yakalama denemesi).</summary>
        public static string RuhaGit()
        {
            var rd = RegionDirector.Instance;
            if (rd == null || !rd.Spirit.Active) return "ruh yok";
            Isinla(rd.Spirit.Position);
            return "ruha gidildi";
        }

        public static string OfkePatlat() { if (KulOfkesi.Instance) KulOfkesi.Instance.BotTrigger = true; return "patlatıldı"; }

        /// <summary>Play: ruh yazısı ve hemen ardından sürü uyarısı gönderir (sıra denetimi).</summary>
        public static string BantDene()
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            if (ui == null) return "arayüz yok";
            var m = typeof(GameUI).GetMethod("Banner", BindingFlags.NonPublic | BindingFlags.Instance);
            m.Invoke(ui, new object[] { "HIZ LÜTFU: 30 SN BOYUNCA %25 DAHA HIZLI KOŞARSIN", new Color(0.5f, 1f, 0.9f), 1.6f, false, false });
            m.Invoke(ui, new object[] { SwarmSchedule.Uyari, new Color(1f, 0.42f, 0.3f), 2.2f, true, false });
            return "iki yazı sırada";
        }

        /// <summary>Ana kameranın gördüğü karenin ortalama parlaklığı (sRGB 0-1) ve çok karanlık piksel oranı. Işık ayarını ölçmek için.</summary>
        public static string EkranParlakligi()
        {
            var cam = Camera.main;
            if (cam == null) return "kamera yok";
            const int W = 480, H = 270;
            var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var eski = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = eski;
            var onceki = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            RenderTexture.active = onceki;
            RenderTexture.ReleaseTemporary(rt);
            double top = 0; int karanlik = 0;
            var px = tex.GetPixels32();
            foreach (var c in px)
            {
                float l = (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) / 255f;
                top += l;
                if (l < 0.08f) karanlik++;
            }
            Object.DestroyImmediate(tex);
            return $"ortalama parlaklık {top / px.Length:0.000} · çok karanlık %{100f * karanlik / px.Length:0.0}";
        }

        /// <summary>Harita kökündeki havada duran nesneler: görünür tabanı, altındaki en alçak zeminden 0.25 m'den yüksekte olanlar (edit ya da play).</summary>
        public static string HavadaNesnelerOrman() => HavadaNesneler(RegionId.KulluOrman);
        public static string HavadaNesnelerMezarlik() => HavadaNesneler(RegionId.DonmusMezarlik);
        public static string HavadaNesnelerLav() => HavadaNesneler(RegionId.LavSunagi);

        public static string HavadaOrnekOrman()
        {
            var l = new System.Collections.Generic.List<(Transform kok, float bosluk)>();
            HavadaListesi(RegionId.KulluOrman, l);
            var sb = new StringBuilder();
            int ic = 0;
            foreach (var (t, g) in l)
            {
                var p = t.position;
                float r = new Vector2(p.x, p.z).magnitude;
                if (r < 300f) ic++;
            }
            sb.Append($"r<300: {ic}/{l.Count} | ");
            foreach (var (t, g) in l.OrderByDescending(x => x.bosluk).Take(6))
            {
                var p = t.position;
                var rr = t.GetComponentInChildren<MeshRenderer>();
                sb.Append($"{t.name} par={(t.parent ? t.parent.name : "-")} r={new Vector2(p.x, p.z).magnitude:0} y={p.y:0.0} zemin={Zemin.Yukseklik(p.x, p.z):0.0} min={rr.bounds.min.y:0.0} boy={rr.bounds.size.y:0.0} g={g:0.0}; ");
            }
            return sb.ToString();
        }

        /// <summary>
        /// Havada duran dekoru görünen zemine indirir (gömmez: en alt noktası zemine değer). Sunak kristalleri gibi bilerek
        /// havada duran parçalar atlanır. Sahneyi kaydeder. Dünya yenilenince de çalışır (SahneKurucu.HaritalariYenile).
        /// </summary>
        public static string ZemineOturt()
        {
            if (EditorApplication.isPlaying) return "Play modu açık; önce 'dur'.";
            var rapor = new System.Collections.Generic.List<string>();
            foreach (RegionId r in System.Enum.GetValues(typeof(RegionId))) rapor.Add(BolgeyiZemineOturt(r));
            var sahne = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sahne);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sahne);
            return string.Join(" | ", rapor);
        }

        public static string BolgeyiZemineOturt(RegionId bolge)
        {
            var l = new System.Collections.Generic.List<(Transform kok, float bosluk)>();
            HavadaListesi(bolge, l);
            int indi = 0;
            foreach (var (t, g) in l)
            {
                if (t.GetComponentInParent<Altar>(true) != null) continue;
                t.position -= Vector3.up * g;
                indi++;
            }
            return $"{bolge}: {indi} nesne zemine indi";
        }

        static string HavadaNesneler(RegionId bolge) => HavadaListesi(bolge, null);

        /// <summary>Her nesne (prefab kökü) için: parçalarının en alttakinin altındaki zemine boşluğu. Liste verilirse kökler ve boşlukları yazılır.</summary>
        public static string HavadaListesi(RegionId bolge, System.Collections.Generic.List<(Transform kok, float bosluk)> liste)
        {
            var kok = HaritaKoku.Hepsi.FirstOrDefault(k => k != null && k.bolge == bolge);
            if (kok == null) return "kök yok";
            var eski = Zemin.Harita;
            Zemin.Harita = HaritaVerisi.For(bolge);
            var bosluklar = new System.Collections.Generic.Dictionary<Transform, float>();
            // Görünen zemin: haritanın Terrain'i (yoksa Zemin formülü)
            var ter = kok.GetComponentInChildren<Terrain>(true);
            float Yer(Vector3 q) => ter != null ? ter.SampleHeight(q) + ter.transform.position.y : Zemin.Yukseklik(q.x, q.z);
            try
            {
                foreach (var r in kok.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r.GetComponent<Terrain>() != null) continue;
                    var b = r.bounds;
                    if (b.size.y < 0.05f) continue;
                    var go = PrefabUtility.GetOutermostPrefabInstanceRoot(r.gameObject);
                    var t = go != null ? go.transform : r.transform;
                    // Zemin, nesnenin dayandığı yerde: pivot (ağaç gövdesi, taban) ve görünür merkezin altı; taç genişliği yamaçta yanıltır
                    var pv = r.transform.position;
                    float enAlcak = Mathf.Min(Yer(pv), Yer(b.center));
                    float g = b.min.y - enAlcak;
                    bosluklar[t] = bosluklar.TryGetValue(t, out float o) ? Mathf.Min(o, g) : g;
                }
            }
            finally { Zemin.Harita = eski; }
            var sayac = new System.Collections.Generic.Dictionary<string, int>();
            var ornek = new System.Collections.Generic.Dictionary<string, string>();
            int havada = 0;
            foreach (var kv in bosluklar)
            {
                if (kv.Value < 0.25f) continue;
                havada++;
                liste?.Add((kv.Key, kv.Value));
                string ad = System.Text.RegularExpressions.Regex.Replace(kv.Key.name, @"[\s_]*[\(\d\)]+$", "");
                sayac[ad] = (sayac.TryGetValue(ad, out int n) ? n : 0) + 1;
                var p = kv.Key.position;
                if (!ornek.ContainsKey(ad)) ornek[ad] = $"({p.x:0},{p.z:0}) +{kv.Value:0.0}m";
            }
            return $"{bolge}: {bosluklar.Count} nesne, {havada} havada | " + string.Join(" · ", sayac.OrderByDescending(kv => kv.Value).Take(20).Select(kv => $"{kv.Key} {kv.Value} örn {ornek[kv.Key]}"));
        }

        /// <summary>Şerit denemesi: kart açmadan silah seviyesi, evrim ve pasif ekler (şerit kendiliğinden yenilenmeli).</summary>
        public static string SeritDene()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var sk = (System.Collections.Generic.Dictionary<SkillId, int>)typeof(RunManager).GetField("skills", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
            foreach (var id in new[] { SkillId.Bicak, SkillId.Yildirim, SkillId.Halka, SkillId.Meteor, SkillId.Balta, SkillId.Buz })
            {
                sk[id] = sk.TryGetValue(id, out int l) ? Mathf.Min(6, l + 2) : 3;
                (typeof(RunManager).GetField("SkillLeveled", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(run) as System.Action<SkillId, int>)?.Invoke(id, sk[id]);
            }
            run.Stats.Evolve(SkillId.Yildirim);
            (typeof(RunManager).GetField("SkillEvolved", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(run) as System.Action<SkillId>)?.Invoke(SkillId.Yildirim);
            foreach (var p in new[] { PassiveId.Guc, PassiveId.Zirh, PassiveId.SeriEl, PassiveId.Miknatis }) run.Stats.Apply(p, 1f);
            return string.Join(", ", sk.Select(kv => kv.Key + " " + kv.Value)) + " | pasif " + string.Join(", ", run.Stats.Levels.Select(kv => kv.Key + " " + kv.Value));
        }

        /// <summary>Play modunda: lav bölgesinin bütün mob türlerini oyuncunun önüne dizer ve oyunu dondurur (parlaklık kıyası).</summary>
        public static string LavDizisi()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var p = run.Player.transform.position;
            var fwd = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, fwd);
            var turler = new[] { EnemyKind.MagmaSlime, EnemyKind.Scorpion, EnemyKind.Exploder, EnemyKind.EmberSpirit, EnemyKind.Hound,
                EnemyKind.ObsidianGolem, EnemyKind.KorAkrebi, EnemyKind.BlightQueen, EnemyKind.MagmaGiant };
            for (int i = 0; i < turler.Length; i++)
            {
                int sira = i < 5 ? 0 : 1, k = sira == 0 ? i - 2 : i - 7;
                EnemyManager.Instance.Spawn(turler[i], p + fwd * (5f + sira * 7f) + right * (k * (sira == 0 ? 3.2f : 5.5f)));
            }
            Time.timeScale = 0f;
            return string.Join(", ", turler) + " dizildi, oyun durdu.";
        }

        public static string ZamanDevam() { Time.timeScale = 1f; return "devam"; }

        static float gecisEnUzun, gecisToplam; static int gecisKare; static double gecisBitis;
        static System.Collections.Generic.List<float> gecisKareler = new System.Collections.Generic.List<float>();

        /// <summary>Play modunda: harita geçişinin adımlarını ve sonraki 4 sn'deki kare sürelerini ölçer (GecisSonucu ile okunur).</summary>
        public static string GecisOlc(int bolge)
        {
            var rd = RegionDirector.Instance;
            if (rd == null) return "Play modunda değil.";
            var r = (RegionId)bolge;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            HaritaKoku.Etkinlestir(r);
            long kok = sw.ElapsedMilliseconds; sw.Restart();
            rd.DebugSetRegion(r);
            long kalan = sw.ElapsedMilliseconds;
            gecisEnUzun = 0f; gecisToplam = 0f; gecisKare = 0; gecisKareler.Clear();
            gecisBitis = EditorApplication.timeSinceStartup + 4.0;
            EditorApplication.update -= GecisKareSay;
            EditorApplication.update += GecisKareSay;
            return $"kok={kok}ms ayar={kalan}ms";
        }
        public static string GecisOlcOrman() => GecisOlc(0);
        public static string GecisOlcMezarlik() => GecisOlc(1);
        public static string GecisOlcLav() => GecisOlc(2);

        static int sonKare = -1;
        static void GecisKareSay()
        {
            if (Time.frameCount != sonKare)
            {
                sonKare = Time.frameCount;
                float dt = Time.unscaledDeltaTime * 1000f;
                gecisKare++; gecisToplam += dt; gecisEnUzun = Mathf.Max(gecisEnUzun, dt);
                if (gecisKareler.Count < 12) gecisKareler.Add(dt);
            }
            if (EditorApplication.timeSinceStartup > gecisBitis) EditorApplication.update -= GecisKareSay;
        }
        public static string GecisSonucu() => $"kare={gecisKare} enUzun={gecisEnUzun:0}ms toplam={gecisToplam:0}ms ilkKareler=[{string.Join(" ", gecisKareler.Select(k => k.ToString("0")))}] engelYaz={EnemyManager.SonEngelMs:0}ms";

        /// <summary>Play modunda: Alev İzi'ni 6. seviyeye çıkarır (evrimli=true ise evrimleştirir) ve yanan düşman sayısını döndürür.</summary>
        public static string AlevDene(bool evrimli)
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var sk = (Dictionary<SkillId, int>)typeof(RunManager).GetField("skills", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
            sk[SkillId.Alev] = 6;
            if (evrimli && !run.Stats.IsEvolved(SkillId.Alev)) run.Stats.Evolve(SkillId.Alev);
            return SilahDurumu().Split('|')[1];
        }
        public static string AlevDeneEvrimsiz() => AlevDene(false);
        public static string AlevDeneEvrimli() => AlevDene(true);

        public static string AlevTeshis()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var f = run.GetComponent<FlameTrailSkill>();
            var ps = (ParticleSystem)typeof(FlameTrailSkill).GetField("flames", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(f);
            var l = new List<Enemy>();
            int lv = run.LevelOf(SkillId.Alev);
            EnemyManager.Instance.FindNearest(run.Player.transform.position, 10, FlameStats.Menzil(Mathf.Max(1, lv), run.Stats.AreaMul), l);
            return $"seviye={lv} enabled={f.enabled} parcacik={ps.particleCount} yakin={l.Count} timeScale={Time.timeScale} paused={run.IsPaused}";
        }

        /// <summary>Play modunda: oyuncunun çevresine 3-5 m'ye 8 iskelet koyar (yakın silah denemesi).</summary>
        public static string YakinaDusman()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var p = run.Player.transform.position;
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f, r = 3f + (i % 5);
                EnemyManager.Instance.Spawn(EnemyKind.Minion, p + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
            }
            return "16 iskelet";
        }

        /// <summary>Play modunda: verilen türden bir eliti oyuncunun 7 m önüne koyar ve hemen öldürür (ölüm görüntüsü teşhisi).</summary>
        static string EliteOldur(EnemyKind k)
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var p = run.Player.transform.position + new Vector3(0f, 0f, 7f);
            var e = EnemyManager.Instance.Spawn(k, p);
            EnemyManager.Instance.Damage(e, e.hp + 1f, Vector3.zero);
            return k + " öldü";
        }
        public static string OlEl() => EliteOldur(EnemyKind.Elite);
        public static string OlTrol() => EliteOldur(EnemyKind.ForestTroll);
        public static string OlMantar() => EliteOldur(EnemyKind.MushroomGiant);
        public static string OlTazi() => EliteOldur(EnemyKind.Hound);

        /// <summary>Play modunda: bu turda modeli değişen prefabların VAT'ını pişirir (orman görünüşleri ve Magma Hound'lu Kül Tazısı).
        /// Tam pişirme (VatPisirici.Pisir) VAT'ı hiç olmayan elitelere de VAT bağlar: onu kullanma.</summary>
        public static string OrmanVat() => string.Concat(new[] { "AgacAdam", "OrmanMantari", "Kuzgun", "Skawg", "AgacGolemi", "OrmanBekcisi", "KulTazisi", "Kaplumbaga" }.Select(VatPisirici.PisirTek));

        /// <summary>Play modunda: oyuncunun önüne orman görünüşlü sıradanlardan bir halka koyar (ormanda).</summary>
        public static string ElementalVat() => string.Concat(new[] { "BuzElementali", "AtesElementali" }.Select(VatPisirici.PisirTek));

        /// <summary>Oyuncunun yakınına bir Ateş Elementali doğurur.</summary>
        public static string AtesElementali()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            EnemyManager.Instance.Spawn(EnemyKind.FireElemental, run.Player.transform.position + new Vector3(7f, 0f, 3f));
            return "Ateş Elementali geldi";
        }

        static readonly EnemyKind[] OrmanTurleri = { EnemyKind.Minion, EnemyKind.Archer, EnemyKind.Bug, EnemyKind.Rogue, EnemyKind.Knight, EnemyKind.Mage, EnemyKind.ShieldBearer };

        /// <summary>Spor kesesi denemesi: oyuncunun 8 m sağından oyuncuya üç kese atar (görsel kontrol).</summary>
        public static string SporAt()
        {
            var run = RunManager.Instance;
            if (run == null || EnemyProjectiles.Instance == null) return "Play modunda değil.";
            run.StartCoroutine(SporAtGecikmeli(run));
            return "1 sn sonra 3 spor kesesi atılacak";
        }

        static System.Collections.IEnumerator SporAtGecikmeli(RunManager run)
        {
            yield return new WaitForSeconds(1f);
            var p = run.Player.transform.position;
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f;
                var c = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 8f + Vector3.up * 1.2f;
                EnemyProjectiles.Instance.FireSpore(c, p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2.5f, 1f);
            }
        }

        public static string OrmanSurusu()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var p = run.Player.transform.position;
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                var tur = OrmanTurleri[i % OrmanTurleri.Length];
                EnemyManager.Instance.Spawn(tur, p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (6f + i % 3));
            }
            return "12 sıradan: " + string.Join(", ", OrmanTurleri);
        }

        public static string SesiKapat() { EditorUtility.audioMasterMute = true; return "Editör sesi kapalı."; }

        /// <summary>Açık sahneleri ve varlıkları kaydeder, sonra editörü kapatır (oynatma sırasında çalışmaz).</summary>
        public static string KaydetVeKapat()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "Oynatma açık; kapatılmadı.";
            int kirli = 0;
            for (int i = 0; i < UnityEditor.SceneManagement.EditorSceneManager.sceneCount; i++)
                if (UnityEditor.SceneManagement.EditorSceneManager.GetSceneAt(i).isDirty) kirli++;
            bool ok = UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            if (!ok) return "Sahne kaydedilemedi; kapatılmadı.";
            EditorApplication.delayCall += () => EditorApplication.Exit(0);
            return $"Kaydedildi (kirli sahne: {kirli}); editör kapanıyor.";
        }
        public static string SesiAc() { EditorUtility.audioMasterMute = false; return "Editör sesi açık."; }

        /// <summary>Edit modunda oyun sahnesini açar (testlerden sonra boş sahne kalırsa).</summary>
        public static string OyunSahnesiniAc()
        {
            if (EditorApplication.isPlaying) return "Play modunda.";
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Game/Scenes/Oyun.unity");
            return "Oyun sahnesi açıldı.";
        }

        /// <summary>Oyuncunun 4 m önüne sıradaki bölgenin portalını açar.</summary>
        public static string PortalAc()
        {
            var run = RunManager.Instance;
            if (run == null || RegionDirector.Instance == null) return "Play modunda değil.";
            var fwd = -Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
            RegionDirector.Instance.DebugOpenPortal(run.Player.transform.position + fwd * 4f);
            return "Portal açıldı → " + RegionInfo.Name(RegionDirector.Instance.NextRegion);
        }

        /// <summary>Oyuncuyu açık portalın içine ışınlar (geçişi başlatır).</summary>
        public static string PortalaGir()
        {
            var rd = RegionDirector.Instance;
            if (rd == null || !rd.PortalOpen) return "Portal yok.";
            RunManager.Instance.Player.Teleport(rd.PortalPosition);
            return "Portala girildi.";
        }

        public static string BolgeDurumu()
        {
            var rd = RegionDirector.Instance;
            if (rd == null) return "Play modunda değil.";
            return $"bölge={rd.Current} portal={rd.PortalOpen} geçiş={rd.Transitioning} alınan={rd.PortalsTaken} timeScale={Time.timeScale} düşman={EnemyManager.Instance.Active.Count}";
        }

        /// <summary>Geçmiş penceresini denemek için: gerçek geçmişi editör kaydına yedekler, yerine örnek koşular koyar.</summary>
        public static string GecmisOrnekKoy()
        {
            if (!EditorPrefs.HasKey("Teshis.GecmisYedek")) EditorPrefs.SetString("Teshis.GecmisYedek", PlayerPrefs.GetString(KosuGecmisi.Anahtar, ""));
            var l = new List<GecmisKaydi>();
            var now = System.DateTime.Now;
            KosuGecmisi.Ekle(l, new GecmisKaydi { zaman = now.AddDays(-2).Ticks, kahraman = CharacterId.Haydut, mod = RunMode.Bolum, zorluk = Zorluk.Normal, kazandi = true, sure = 1200f, seviye = 31, oldurme = 3900, kul = 540 });
            KosuGecmisi.Ekle(l, new GecmisKaydi { zaman = now.AddDays(-1).AddHours(-3).Ticks, kahraman = CharacterId.Barbar, mod = RunMode.Bolum, zorluk = Zorluk.Zor, kazandi = true, sure = 1200f, seviye = 37, oldurme = 4400, kul = 910 });
            KosuGecmisi.Ekle(l, new GecmisKaydi { zaman = now.AddDays(-1).Ticks, kahraman = CharacterId.Sovalye, mod = RunMode.Sonsuz, zorluk = Zorluk.Normal, kazandi = false, sure = 1745f, seviye = 33, oldurme = 5200, kul = 600 });
            KosuGecmisi.Ekle(l, new GecmisKaydi { zaman = now.AddHours(-2).Ticks, kahraman = CharacterId.Buyucu, mod = RunMode.Bolum, zorluk = Zorluk.Normal, kazandi = false, sure = 872f, seviye = 26, oldurme = 2100, kul = 230 });
            PlayerPrefs.SetString(KosuGecmisi.Anahtar, KosuGecmisi.Yaz(l));
            return $"örnek {l.Count} koşu";
        }

        /// <summary>GecmisOrnekKoy öncesindeki gerçek geçmişi geri yükler.</summary>
        public static string GecmisGeriYukle()
        {
            if (!EditorPrefs.HasKey("Teshis.GecmisYedek")) return "yedek yok";
            PlayerPrefs.SetString(KosuGecmisi.Anahtar, EditorPrefs.GetString("Teshis.GecmisYedek"));
            PlayerPrefs.Save();
            EditorPrefs.DeleteKey("Teshis.GecmisYedek");
            return $"geri yüklendi: {KosuGecmisi.Yukle().Count} koşu";
        }

        /// <summary>Ana menüdeki Geçmiş sayfasını açar ya da kapatır.</summary>
        public static string GecmisAc()
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            var p = (GecmisPaneli)typeof(GameUI).GetField("gecmis", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);
            if (p.IsOpen) { p.Close(); return "kapandı"; }
            p.Open();
            return "açık";
        }

        /// <summary>Koşuyu ölümle bitirir (bitiş ekranı ve hasar tablosu için).</summary>
        public static string KosuyuBitir()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            typeof(RunManager).GetMethod("End", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(run, new object[] { false });
            return "Koşu bitti.";
        }

        /// <summary>Play modunda deneme için: tüm skiller 3. seviye, süre boss uyarısının hemen öncesi.</summary>
        /// <summary>Alev İzi'ni 5. seviyeye çıkarır (görsel kontrol).</summary>
        public static string AlevVer()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var skills = (Dictionary<SkillId, int>)typeof(RunManager).GetField("skills", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
            skills[SkillId.Alev] = 5;
            return "Alev 5";
        }

        /// <summary>Alev izi önizlemesi: koşu yoksa başlatır, girişi atlar, ölümsüz + Alev 5, sahayı temizler ve oyuncuyu 14 sn sekiz çizerek yürütür.</summary>
        public static string AlevOnizleme()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            if (!run.Started) run.StartRun(CharacterId.Buyucu, RunMode.Bolum, Zorluk.Normal);
            GameObject.Find("KahramanSecimi")?.SetActive(false);
            var g = Giris();
            g?.GetType().GetMethod("Finish", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(g, null);
            Olumsuz();
            AlevVer();
            SahayiTemizle();
            onizMerkez = run.Player.transform.position;
            onizBas = Time.time;
            EditorApplication.update -= OnizTick;
            EditorApplication.update += OnizTick;
            return "alev önizlemesi başladı";
        }

        static Vector3 onizMerkez;
        static float onizBas, onizTemiz;

        static void OnizTick()
        {
            var run = RunManager.Instance;
            float t = Time.time - onizBas;
            if (!Application.isPlaying || run == null || t > 14f) { EditorApplication.update -= OnizTick; return; }
            float a = t * 0.55f;
            var p = onizMerkez + new Vector3(Mathf.Sin(a) * 9f, 0f, Mathf.Sin(2f * a) * 4.5f);
            p.y = Zemin.Yukseklik(p.x, p.z);
            var cc = run.Player.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            run.Player.transform.position = p;
            if (cc) cc.enabled = true;
            if (Time.time > onizTemiz) { onizTemiz = Time.time + 0.5f; SahayiTemizle(); }
        }

        static object Secim()
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            return ui == null ? null : typeof(GameUI).GetField("select", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);
        }
        /// <summary>Ana menüde Oyna'yı seçer (mod sayfasına geçer).</summary>
        public static string SecimOyna() { var s = Secim(); s.GetType().GetMethod("ShowModesFromMenu", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(s, null); return "oyna"; }

        static object Ayarlar()
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            return typeof(GameUI).GetField("settings", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);
        }
        /// <summary>Ayarlar panelinde Kontroller sayfasına geçer.</summary>
        public static string AyarlarKontroller()
        {
            var p = (SettingsPanel)Ayarlar();
            if (!p.IsOpen) p.Open();
            var t = typeof(SettingsPanel);
            var page = t.GetField("tuslar", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(p);
            t.GetMethod("ShowPage", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(p, new[] { page });
            return "kontroller sayfası";
        }
        /// <summary>Ayarlar panelinde "Oyunu sıfırla" onay penceresini açar (sıfırlamaz).</summary>
        public static string SifirlaOnayiAc()
        {
            var p = (SettingsPanel)Ayarlar();
            if (!p.IsOpen) p.Open();
            typeof(SettingsPanel).GetMethod("OnayAc", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(p, null);
            return "onay açık";
        }
        /// <summary>Ayarlar panelini kapatır.</summary>
        public static string AyarlarKapat() { ((SettingsPanel)Ayarlar()).Close(); return "ayarlar kapalı"; }

        /// <summary>Seçim ekranında Bölüm modunu seçer (zorluk sayfasına geçer).</summary>
        public static string SecimMod() { var s = Secim(); s.GetType().GetMethod("PickMode", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(s, new object[] { RunMode.Bolum }); return "mod seçildi"; }
        /// <summary>Zorluk sayfasında Normal'i seçer (kahraman sayfasına geçer).</summary>
        public static string SecimZorluk() { var s = Secim(); s.GetType().GetMethod("PickDiff", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(s, new object[] { Zorluk.Normal }); return "zorluk seçildi"; }
        /// <summary>Kahraman sayfasında Büyücü'yü seçer (koşu başlar, giriş oynar).</summary>
        public static string SecimKahraman() { var s = Secim(); s.GetType().GetMethod("Pick", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(s, new object[] { CharacterId.Buyucu }); return "kahraman seçildi"; }

        /// <summary>komut/skill.txt'deki tek silahı (ad + seviye) bırakır, çevreye düşman dizer. Efekt görüntüsü almak için.</summary>
        public static string SkillVitrin()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var satir = System.IO.File.ReadAllText("D:/OyunGelistirme/Proje/komut/skill.txt").Trim().Split(' ');
            var id = (SkillId)System.Enum.Parse(typeof(SkillId), satir[0]);
            int lv = satir.Length > 1 ? int.Parse(satir[1]) : 5;
            var skills = (Dictionary<SkillId, int>)typeof(RunManager).GetField("skills", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
            skills.Clear();
            skills[id] = lv;
            var p = run.Player.transform.position;
            for (int i = 0; i < 30; i++)
            {
                float ang = i / 30f * Mathf.PI * 2f;
                EnemyManager.Instance.Spawn(EnemyKind.Minion, p + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * (5f + (i % 3) * 2.5f));
            }
            return $"{id} {lv}";
        }

        /// <summary>Uyarı izlerini göstermek için: silahları kapatır, oyuncu çevresine farklı renk/boyutta uyarılar ve uyarı yapan düşmanlar koyar.</summary>
        public static string UyariVitrin()
        {
            var run = RunManager.Instance;
            if (run == null || Effects.Instance == null) return "Play modunda değil.";
            var skills = (Dictionary<SkillId, int>)typeof(RunManager).GetField("skills", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
            skills.Clear();
            var p = run.Player.transform.position;
            var fx = Effects.Instance;
            fx.Warn(p + new Vector3(-6f, 0f, 3f), 3.5f, new Color(1f, 0.25f, 0.1f), 3f);
            fx.Warn(p + new Vector3(5f, 0f, 3f), 2.5f, new Color(1f, 0.5f, 0.12f), 2f);
            fx.Warn(p + new Vector3(0f, 0f, -5f), 4.5f, new Color(0.45f, 0.85f, 1f), 4f);
            fx.Warn(p + new Vector3(6f, 0f, -3f), 1.2f, new Color(0.75f, 0.45f, 1f), 1.5f);
            for (int i = 0; i < 4; i++) EnemyManager.Instance.Spawn(EnemyKind.Exploder, p + new Vector3(-9f + i * 6f, 0f, 8f));
            for (int i = 0; i < 2; i++) EnemyManager.Instance.Spawn(EnemyKind.Scorpion, p + new Vector3(-4f + i * 8f, 0f, -8f));
            return "uyarılar dizildi";
        }

        /// <summary>Koşuyu pes ederek bitirir (ölüm ekranını görmek için).</summary>
        public static string PesEt() { var r = RunManager.Instance; if (r == null) return "Play modunda değil."; typeof(RunManager).GetMethod("End", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(r, new object[] { false }); return "bitti=" + r.IsOver; }

        public static string Duraklat() { if (RunManager.Instance == null) return "Play modunda değil."; RunManager.Instance.SetPaused(true); return "duraklatıldı"; }

        /// <summary>komut/buton.txt'deki addaki görünür butona tıklar.</summary>
        public static string ButonaTikla()
        {
            var ad = System.IO.File.ReadAllText("D:/OyunGelistirme/Proje/komut/buton.txt").Trim();
            foreach (var b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
                if (b.name == ad && b.gameObject.activeInHierarchy) { b.onClick.Invoke(); return "tıklandı: " + ad; }
            return "bulunamadı: " + ad;
        }

        /// <summary>Seçim ekranında hangi sayfa açık: ana menü mü, mod seçimi mi?</summary>
        public static string SecimSayfasi()
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            if (ui == null) return "GameUI yok";
            var sel = typeof(GameUI).GetField("select", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);
            if (sel == null) return "seçim yok";
            var t = sel.GetType();
            bool menu = (bool)t.GetField("menuStage", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(sel);
            bool mod = (bool)t.GetField("modeStage", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(sel);
            return $"açık={((CharacterSelectUI)sel).IsOpen} anaMenü={menu} modSeçimi={mod}";
        }

        public static string TumSkillerVeBoss()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var skills = (Dictionary<SkillId, int>)typeof(RunManager).GetField("skills", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
            foreach (SkillId id in System.Enum.GetValues(typeof(SkillId))) skills[id] = 3;
            typeof(RunManager).GetProperty("Elapsed").SetValue(run, BossDirector.Instance.NextBossTime - BossDirector.WarningTime - 1f);
            return "Skiller 3. seviye, süre " + run.Elapsed;
        }

        /// <summary>Prefab kurulumunu adım adım dener: controller nerede kayboluyor?</summary>
        public static string PrefabAdimlari()
        {
            var sb = new StringBuilder();
            var ac = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Game/Data/Animators/Iskelet.controller");
            sb.AppendLine($"controller yuklendi={(ac != null)} tip={(ac ? ac.GetType().Name : "-")}");
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Characters/Skeleton_Minion.fbx");
            var root = new GameObject("TeshisKok");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.SetParent(root.transform, false);
            var anim = model.GetComponent<Animator>();
            sb.AppendLine($"modelde Animator={(anim != null)} once ctrl={(anim && anim.runtimeAnimatorController ? anim.runtimeAnimatorController.name : "YOK")}");
            anim.runtimeAnimatorController = ac;
            sb.AppendLine($"atamadan sonra ctrl={(anim.runtimeAnimatorController ? anim.runtimeAnimatorController.name : "YOK")}");
            var so = new SerializedObject(anim);
            sb.AppendLine($"serialized m_Controller={so.FindProperty("m_Controller").objectReferenceValue}");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/_Game/Data/Prefabs/_Teshis.prefab");
            var pa = prefab.GetComponentInChildren<Animator>();
            sb.AppendLine($"prefab ctrl={(pa.runtimeAnimatorController ? pa.runtimeAnimatorController.name : "YOK")} serialized={new SerializedObject(pa).FindProperty("m_Controller").objectReferenceValue}");
            Object.DestroyImmediate(root);
            AssetDatabase.DeleteAsset("Assets/_Game/Data/Prefabs/_Teshis.prefab");
            return sb.ToString();
        }

        /// <summary>Animator Controller dosyalarındaki durumlar ve bağlı klipler.</summary>
        public static string Kontroller()
        {
            var sb = new StringBuilder();
            foreach (var path in new[] { "Iskelet", "IskeletSavasci", "Oyuncu" })
            {
                var ac = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>($"Assets/_Game/Data/Animators/{path}.controller");
                sb.AppendLine($"== {path}: katman={ac.layers.Length}");
                foreach (var layer in ac.layers)
                    foreach (var s in layer.stateMachine.states)
                    {
                        var m = s.state.motion;
                        string info = m == null ? "MOTION YOK" : m is AnimationClip c ? $"{c.name} egri={AnimationUtility.GetCurveBindings(c).Length} yol={AssetDatabase.GetAssetPath(c)}" : m.name + " (blend)";
                        sb.AppendLine($"  [{layer.name}] {s.state.name}: {info} varsayilan={(layer.stateMachine.defaultState == s.state)}");
                    }
            }
            var inst = Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).FirstOrDefault(e => e.gameObject.activeInHierarchy);
            if (inst != null)
            {
                var a = inst.GetComponentInChildren<Animator>();
                var st = a.GetCurrentAnimatorStateInfo(0);
                sb.AppendLine($"canli: ctrl={(a.runtimeAnimatorController ? a.runtimeAnimatorController.name : "YOK")} avatar={(a.avatar ? a.avatar.name : "YOK")} kosHash={(st.shortNameHash == Animator.StringToHash("Kos"))} enabled={a.enabled} hasBoundPlayables={a.hasBoundPlayables} layer0len={st.length}");
            }
            return sb.ToString();
        }

        /// <summary>Play modunda: ekranda görünen bütün düşmanların animasyon durumu (T-pozu tespiti).</summary>
        public static string TumDusmanlar()
        {
            var cam = Camera.main;
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            int total = 0, visible = 0, notInit = 0, tpose = 0, culled = 0;
            var states = new Dictionary<string, int>();
            foreach (var e in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                if (!e.gameObject.activeInHierarchy || e.index < 0) continue;
                total++;
                var a = e.GetComponentInChildren<Animator>();
                var smr = e.GetComponentInChildren<SkinnedMeshRenderer>();
                if (a == null || smr == null) continue; // balçık/yarasa: kodla animasyon
                bool vis = GeometryUtility.TestPlanesAABB(planes, smr.bounds);
                if (!vis) continue;
                visible++;
                if (!smr.isVisible) culled++;
                if (!a.isInitialized) { notInit++; continue; }
                var arm = a.GetComponentsInChildren<Transform>().First(t => t.name == "upperarm.l");
                var eul = arm.localRotation.eulerAngles;
                if (Mathf.Abs(Mathf.DeltaAngle(eul.x, 270f)) < 3f && Mathf.Abs(Mathf.DeltaAngle(eul.y, 87f)) < 5f) tpose++;
                var clip = a.GetCurrentAnimatorClipInfo(0).Select(c => c.clip.name).FirstOrDefault() ?? "-";
                states[clip] = states.TryGetValue(clip, out var n) ? n + 1 : 1;
            }
            return $"aktif={total} kamerada={visible} renderer-gorunmez={culled} baslamamis={notInit} T-pozu={tpose} klipler=[{string.Join(", ", states.Select(kv => kv.Key + ":" + kv.Value))}]";
        }

        /// <summary>Play modunda: oyuncu ve bir iskeletin animasyon durumu ile bir kemiğin anlık dönüşü.</summary>
        public static string Calisan()
        {
            var sb = new StringBuilder();
            var player = Object.FindAnyObjectByType<PlayerController>();
            var enemy = Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None).Where(e => e.gameObject.activeInHierarchy)
                .OrderBy(e => player ? Vector3.Distance(e.transform.position, player.transform.position) : 0f).FirstOrDefault();
            foreach (var go in new[] { player ? player.gameObject : null, enemy ? enemy.gameObject : null })
            {
                if (go == null) continue;
                var a = go.GetComponentInChildren<Animator>();
                var st = a.GetCurrentAnimatorStateInfo(0);
                var arm = a.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "upperarm.l");
                var clips = a.GetCurrentAnimatorClipInfo(0).Select(c => c.clip.name + ":" + c.weight.ToString("0.00"));
                sb.AppendLine($"{go.name}: etkin={a.isActiveAndEnabled} hash={st.shortNameHash} t={st.normalizedTime:0.00} klipler=[{string.Join(",", clips)}] kemik={(arm ? arm.name + " " + arm.localRotation.eulerAngles.ToString("0") : "-")}");
            }
            return sb.ToString();
        }

        public static string Animasyon()
        {
            var sb = new StringBuilder();
            foreach (var fbx in new[] { "Assets/_Game/Art/Characters/Mage.fbx", "Assets/_Game/Art/Characters/Skeleton_Minion.fbx" })
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
                sb.AppendLine($"== {fbx}: type={imp.animationType} avatarSetup={imp.avatarSetup} importAnim={imp.importAnimation}");
                var assets = AssetDatabase.LoadAllAssetsAtPath(fbx);
                var avatar = assets.OfType<Avatar>().FirstOrDefault();
                sb.AppendLine($"avatar={(avatar ? avatar.name + " valid=" + avatar.isValid + " human=" + avatar.isHuman : "YOK")}");
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                sb.AppendLine($"modelde Animator={(go.GetComponent<Animator>() != null)}");
                var clip = assets.OfType<AnimationClip>().First(c => c.name.StartsWith("Running"));
                var bindings = AnimationUtility.GetCurveBindings(clip);
                sb.AppendLine($"klip {clip.name}: egri={bindings.Length} legacy={clip.legacy}");
                foreach (var b in bindings.Take(4))
                {
                    var t = go.transform.Find(b.path);
                    sb.AppendLine($"  yol '{b.path}' {b.propertyName} -> modelde {(t != null || b.path == "" ? "VAR" : "YOK")}");
                }
            }
            var player = Object.FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                var pa = player.GetComponentInChildren<Animator>();
                sb.AppendLine($"oyuncu Animator: controller={(pa.runtimeAnimatorController ? pa.runtimeAnimatorController.name : "YOK")} avatar={(pa.avatar ? pa.avatar.name : "YOK")}");
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Data/Prefabs/Iskelet.prefab");
            var anim = prefab.GetComponentInChildren<Animator>();
            sb.AppendLine($"prefab Animator: controller={(anim.runtimeAnimatorController ? anim.runtimeAnimatorController.name : "YOK")} avatar={(anim.avatar ? anim.avatar.name : "YOK")} obj={anim.gameObject.name}");
            return sb.ToString();
        }
        // ---------- Evrim Tüccarı ----------

        /// <summary>Tüccar modelini kurar: Legacy animasyon, döngülü Idle, URP Lit malzeme ve RunConfig alanları.</summary>
        public static string TuccarKur()
        {
            const string fbx = "Assets/_Game/Art/Characters/Tuccar_Pug.fbx";
            const string tex = "Assets/_Game/Art/Characters/pug_texture.png";
            const string matPath = "Assets/_Game/Data/Materials/Canavar/Tuccar_Pug.mat";
            var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
            if (imp == null) return "FBX yok: " + fbx;
            imp.animationType = ModelImporterAnimationType.Legacy;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.SaveAndReimport();
            var clips = imp.defaultClipAnimations;
            foreach (var c in clips)
            {
                bool loop = c.name.EndsWith("Idle") || c.name.Contains("Idle_2") || c.name.EndsWith("Walk") || c.name.EndsWith("Run");
                c.loopTime = loop;
                c.wrapMode = loop ? WrapMode.Loop : WrapMode.Once;
            }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(tex);
            mat.SetTexture("_BaseMap", t);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);

            var cfg = AssetDatabase.LoadAssetAtPath<RunConfig>("Assets/_Game/Data/KosuAyarlari.asset");
            if (cfg == null) return "KosuAyarlari.asset yok";
            cfg.tuccarModel = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            cfg.tuccarMaterial = mat;
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            var names = string.Join(", ", clips.Select(c => c.name));
            return $"Tüccar kuruldu. Klipler: {names}. Doku: {(t ? t.name : "YOK")}";
        }

        /// <summary>Oyuncuyu başlangıca en yakın çamın 3 m arkasına koyar, kamerayı ağacın öbür yanından baktırır.</summary>
        public static string GorusDene()
        {
            var run = RunManager.Instance;
            if (run == null || run.Player == null) return "Play modunda değil.";
            var dunya = HaritaKoku.Etkin != null ? HaritaKoku.Etkin.gameObject : GameObject.Find("Dunya");
            if (dunya == null) return "Dunya yok.";
            Transform en = null; float enD = float.MaxValue;
            var b = Zemin.BaslangicNoktasi;
            foreach (Transform t in dunya.transform)
            {
                if (!t.name.StartsWith("Q_Pine")) continue;
                float d = (t.position - b).sqrMagnitude;
                if (d < enD) { enD = d; en = t; }
            }
            if (en == null) return "Çam yok.";
            run.Player.Teleport(Zemin.Yere(en.position + new Vector3(0f, 0f, 3.5f)));
            if (FollowCamera.Instance) FollowCamera.Instance.SetView(0f, 28f, 16f);
            return $"Çam {en.position}";
        }

        static Enemy donmus;
        /// <summary>Oyuncudan 20 m'den uzak bir mobun hızını sıfırlar (takılmış gibi); 3 sn sonra yeri değişmeli.</summary>
        public static string TakilmaDene()
        {
            var em = EnemyManager.Instance; var run = RunManager.Instance;
            if (em == null || run == null) return "Play modunda değil.";
            var pp = run.Player.transform.position;
            foreach (var e in em.Active)
            {
                if (e.kind == EnemyKind.Bug || EnemyRules.IsBoss(e.kind)) continue;
                var d = e.pos - pp; d.y = 0f;
                if (d.magnitude < 22f) continue;
                e.speed = 0f; donmus = e;
                return $"donan mob {e.kind} {e.pos} uzaklık {d.magnitude:0}";
            }
            return "uzak mob yok";
        }

        public static string TakilmaDurumu()
        {
            var em = EnemyManager.Instance;
            return $"kurtarılan {EnemyManager.KurtarilanSayisi}, etkin mob {(em != null ? em.Active.Count : 0)}" + (donmus != null ? $", donan mob {donmus.pos}" : "");
        }

        public static string GorusDurumu()
        {
            var g = Object.FindFirstObjectByType<GorusAcici>();
            return g == null ? "GorusAcici yok." : $"eşleşme {g.EslesmeSayisi}, hedef {g.HedefSayisi}, saydam {g.SolukSayisi}";
        }

        /// <summary>Tüccarı oyuncunun önüne çağırır.</summary>
        public static string TuccarCagir()
        {
            if (EvrimTuccari.Instance == null) return "Play modunda değil.";
            EvrimTuccari.Instance.Cagir();
            var anim = Object.FindFirstObjectByType<EvrimTuccari>() != null ? GameObject.Find("EvrimTuccari")?.GetComponentInChildren<Animation>() : null;
            return $"Tüccar geldi, {EvrimTuccari.Instance.Kalan:0} sn kalacak. Animasyon: {(anim != null ? (anim.isPlaying ? "oynuyor" : "durgun") : "yok")}";
        }

        /// <summary>Sıradaki evrim hakkına yetecek kadar öldürme ekler: 1 evrim hakkı.</summary>
        public static string EvrimHakkiVer()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var f = typeof(RunManager).GetField("<Kills>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);
            f.SetValue(run, run.Kills + EvrimKurallari.SonrakineKalan(run.Kills) - 1);
            run.AddKill();
            return $"Evrim hakkı: {run.EvrimHakki}";
        }

        /// <summary>Tüccar penceresini açar (yakında olmasa da).</summary>
        public static string TuccarPenceresi()
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            if (ui == null || RunManager.Instance == null) return "Play modunda değil.";
            var p = (TuccarPaneli)typeof(GameUI).GetField("tuccar", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);
            p.Open();
            RunManager.Instance.SetPaused(true);
            return "Tüccar penceresi açık.";
        }

        /// <summary>Açık tüccar penceresindeki ilk Evrimleştir düğmesine basar.</summary>
        public static string TuccarIlkKart()
        {
            var b = Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None).FirstOrDefault(x => x.name == "Evrimlestir" && x.gameObject.activeInHierarchy);
            if (b == null) return "Evrimleştir düğmesi yok.";
            b.onClick.Invoke();
            var run = RunManager.Instance;
            return $"Basıldı. Hak: {run.EvrimHakki}, evrimleşen silah: {run.Stats.EvolvedCount}, pasif: {run.Stats.EvolvedPassiveCount}";
        }

        /// <summary>Başlangıç silahını ve Güç pasifini en üst seviyeye çıkarır (tüccarda evrime hazır olsunlar).</summary>
        public static string EvrimHazirlaTuccar()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var skills = (Dictionary<SkillId, int>)typeof(RunManager).GetField("skills", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
            var id = CharacterInfo.StartSkill(run.Character);
            skills[id] = SkillInfo.MaxLevel;
            while (!run.Stats.Levels.TryGetValue(PassiveId.Guc, out var lv) || lv < PlayerStats.PassiveMaxLevel) run.Stats.Apply(PassiveId.Guc);
            return $"{SkillInfo.Title(id)} ve Güç en üst seviyede.";
        }
    }
}
