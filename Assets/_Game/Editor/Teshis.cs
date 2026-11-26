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
        /// <summary>Play modunda mod seçim ekranında Bölüm/Sonsuz kartını seçer.</summary>
        public static string ModBolum() => ModSec(RunMode.Bolum);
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

        public static string KartSec1() { RunManager.Instance.Choose(0); return "1. kart seçildi."; }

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
        public static string KorAkrebi() => AraBoss(RegionId.LavSunagi);
        public static string AraBossDurumu()
        {
            var sb = new StringBuilder();
            foreach (var e in EnemyManager.Instance.Active)
                if (e.champion) sb.Append($"{e.kind} can={e.hp:0}/{e.maxHp:0} hasar={e.damage:0} r={e.radius:0.0} | ");
            int small = 0;
            foreach (var e in EnemyManager.Instance.Active) if (e.kind == EnemyKind.SpiderSmall) small++;
            return sb + $"yavru={small} oyuncuCan={RunManager.Instance.PlayerHealth.Current:0}";
        }

        public static string JenerikAc()
        {
            var ui = Object.FindFirstObjectByType<GameUI>();
            var c = (CreditsPanel)typeof(GameUI).GetField("credits", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(ui);
            c.Open();
            return "jenerik açık";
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

        /// <summary>Play modunda: sıradaki boss ejderha olsun ve uyarının hemen öncesine sar.</summary>
        public static string EjderhayaIsinla()
        {
            var run = RunManager.Instance;
            var bd = BossDirector.Instance;
            if (run == null || bd == null) return "Play modunda değil.";
            if (bd.CurrentKind != BossKind.KulEjderhasi)
                typeof(BossDirector).GetField("bossIndex", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(bd, 1);
            typeof(RunManager).GetProperty("Elapsed").SetValue(run, ModeRules.BossTime(run.Mode, 1) - BossDirector.WarningTime - 1f);
            // Işınlanınca geride kalan elit sayacı her karede elit doğurmasın
            typeof(EnemyManager).GetField("nextElite", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(EnemyManager.Instance, run.Elapsed + 60f);
            return $"sıradaki: {bd.CurrentName}, süre {run.Elapsed}";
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

        /// <summary>Başlangıç silahını en üst seviyeye ve eşi pasifi 1'e çıkarıp kart ekranını açar: ilk kart evrim olmalı.</summary>
        public static string EvrimHazirla()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var skills = (Dictionary<SkillId, int>)typeof(RunManager).GetField("skills", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(run);
            var id = CharacterInfo.StartSkill(run.Character);
            skills[id] = SkillInfo.MaxLevel;
            var partner = EvolutionInfo.Partner(id);
            if (run.Stats.LevelOf(partner) == 0) run.Stats.Apply(partner);
            run.AddXp(run.Xp.XpToNext - run.Xp.Xp);
            return $"{SkillInfo.Title(id)} 6. seviye, {partner} verildi, seviye atlatıldı.";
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

        public static string SilahDurumu()
        {
            var run = RunManager.Instance;
            if (run == null) return "Play modunda değil.";
            var sb = new StringBuilder();
            sb.Append($"timeScale {Time.timeScale}, duraklama {run.IsPaused}, oyuncu {run.Player.transform.position} | ");
            var flame = run.GetComponent<FlameTrailSkill>();
            var live = (System.Collections.IList)typeof(FlameTrailSkill).GetField("live", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(flame);
            sb.Append($"alev lekesi {live.Count} | ");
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
            typeof(EnemyManager).GetField("nextElite", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(EnemyManager.Instance, run.Elapsed + 600f);
            return $"mod {run.Mode}, süre {run.Elapsed:0}, can {st.MaxHealth:0}, zırh {st.Armor:0.00}, hasar x{st.DamageMul:0.00}";
        }

        public static string KurtKur() => SahneKurucu.KurtKur();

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

        public static string SesiKapat() { EditorUtility.audioMasterMute = true; return "Editör sesi kapalı."; }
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
    }
}
