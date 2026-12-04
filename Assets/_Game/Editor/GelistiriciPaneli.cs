using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>
    /// Harun'un test paneli (Kül Sunağı > Geliştirici). Sadece editörde var, oyun derlemesine girmez.
    /// Koşu başlatma, dakikaya sarma, bölge, boss çağırma, silah/pasif seviyesi, ölümsüzlük ve kartları otomatik geçme.
    /// </summary>
    public sealed class GelistiriciPaneli : EditorWindow
    {
        const BindingFlags Ozel = BindingFlags.NonPublic | BindingFlags.Instance;

        CharacterId kahraman = CharacterId.Buyucu;
        RunMode mod = RunMode.Bolum;
        Zorluk zorluk = Zorluk.Normal;
        float dakika = 5f;
        bool olumsuz, otoKart, bekleyenBaslat;
        Vector2 kaydirma;
        string durum = "";

        [MenuItem("Kül Sunağı/Geliştirici")]
        static void Ac() => GetWindow<GelistiriciPaneli>("Geliştirici").Show();

        public static string Goster() { Ac(); return "panel açıldı"; }

        void OnEnable() => EditorApplication.update += Tik;
        void OnDisable() => EditorApplication.update -= Tik;

        static RunManager Run => RunManager.Instance;
        static bool Kosuyor => EditorApplication.isPlaying && Run != null && Run.Started;

        void Tik()
        {
            if (!EditorApplication.isPlaying) return;
            if (bekleyenBaslat && Run != null) { bekleyenBaslat = false; Baslat(); }
            if (!Kosuyor) return;
            if (olumsuz && Run.PlayerHealth.Current < 50000f) Teshis.Olumsuz();
            if (otoKart && Run.CanChoose) Run.Choose(0);
            if (Time.frameCount % 15 == 0) Repaint();
        }

        void OnGUI()
        {
            kaydirma = EditorGUILayout.BeginScrollView(kaydirma);
            Baslik("Koşu");
            kahraman = (CharacterId)EditorGUILayout.EnumPopup("Kahraman", kahraman);
            mod = (RunMode)EditorGUILayout.EnumPopup("Mod", mod);
            zorluk = (Zorluk)EditorGUILayout.EnumPopup("Zorluk", zorluk);
            if (GUILayout.Button(EditorApplication.isPlaying ? "Yeni koşu başlat" : "Play + koşu başlat", GUILayout.Height(28)))
            {
                if (EditorApplication.isPlaying) Baslat();
                else { bekleyenBaslat = true; EditorApplication.isPlaying = true; }
            }

            using (new EditorGUI.DisabledScope(!Kosuyor))
            {
                if (Kosuyor) EditorGUILayout.LabelField($"Süre {Run.Elapsed / 60f:0.0} dk   Öldürme {Run.Kills}   Bölge {(RegionDirector.Instance ? RegionDirector.Instance.Current.ToString() : "-")}");

                Baslik("Zaman");
                EditorGUILayout.BeginHorizontal();
                dakika = EditorGUILayout.Slider("Dakika", dakika, 0f, 30f);
                if (GUILayout.Button("Git", GUILayout.Width(50))) { Teshis.Sar(Mathf.Round(dakika * 60f)); durum = $"{dakika:0.#}. dakikaya geçildi"; }
                EditorGUILayout.EndHorizontal();

                Baslik("Bölge");
                EditorGUILayout.BeginHorizontal();
                foreach (RegionId r in System.Enum.GetValues(typeof(RegionId)))
                    if (GUILayout.Button(RegionAdi(r))) durum = RegionDirector.Instance.DebugSetRegion(r);
                EditorGUILayout.EndHorizontal();

                Baslik("Boss");
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Ara boss")) durum = Teshis.AraBossGetir();
                for (int n = 0; n < 2; n++)
                {
                    var tur = ModeRules.BossKindAt(Run ? Run.Mode : mod, n, RegionDirector.Instance ? RegionDirector.Instance.Current : RegionId.KulluOrman);
                    if (GUILayout.Button(ModeRules.BossTitle(tur))) durum = BuyukBoss(n);
                }
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Bossun yanına ışınlan")) durum = Teshis.BossaIsinla();
                if (GUILayout.Button("Bossu öldür")) durum = Teshis.BossuOldur();
                EditorGUILayout.EndHorizontal();

                Baslik("Oyuncu");
                EditorGUILayout.BeginHorizontal();
                olumsuz = GUILayout.Toggle(olumsuz, "Ölümsüz", "Button");
                otoKart = GUILayout.Toggle(otoKart, "Kartları otomatik seç", "Button");
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Sahayı temizle")) durum = Teshis.SahayiTemizle();
                if (GUILayout.Button("Evrim hakkı +1")) durum = EvrimHakki();
                EditorGUILayout.EndHorizontal();

                Baslik("Silahlar (0 = yok)");
                foreach (SkillId s in System.Enum.GetValues(typeof(SkillId))) SilahSatiri(s);

                Baslik("Pasifler");
                foreach (PassiveId p in System.Enum.GetValues(typeof(PassiveId))) PasifSatiri(p);
            }

            if (!string.IsNullOrEmpty(durum)) EditorGUILayout.HelpBox(durum, MessageType.None);
            EditorGUILayout.EndScrollView();
        }

        static void Baslik(string t)
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField(t, EditorStyles.boldLabel);
        }

        static string RegionAdi(RegionId r) => r switch
        {
            RegionId.KulluOrman => "Küllü Orman",
            RegionId.DonmusMezarlik => "Donmuş Mezarlık",
            _ => "Lav Sunağı",
        };

        void Baslat()
        {
            Run.StartRun(kahraman, mod, zorluk);
            GameObject.Find("KahramanSecimi")?.SetActive(false);
            var g = Teshis.Giris();
            g?.GetType().GetMethod("Finish", Ozel)?.Invoke(g, null);
            durum = $"{kahraman} / {mod} / {zorluk} başladı";
        }

        /// <summary>n'inci büyük bossu uyarının hemen öncesine getirir.</summary>
        static string BuyukBoss(int n)
        {
            var run = Run; var bd = BossDirector.Instance;
            if (bd == null) return "boss yöneticisi yok";
            typeof(BossDirector).GetField("bossIndex", Ozel).SetValue(bd, n);
            float at = ModeRules.BossTime(run.Mode, n);
            if (float.IsInfinity(at)) at = run.Elapsed + BossDirector.WarningTime + 1f;
            typeof(RunManager).GetProperty("Elapsed").SetValue(run, at - BossDirector.WarningTime - 1f);
            var f = Ozel;
            int k = BossSirasi.Sira(run.Mode, n, true);
            if (k >= 0)
            {
                typeof(BossDirector).GetField("encounter", f).SetValue(bd, k);
                typeof(BossDirector).GetField("nextAt", f).SetValue(bd, at);
                typeof(BossDirector).GetProperty("Mini").SetValue(bd, null);
            }
            typeof(EnemyManager).GetField("nextElite", f)?.SetValue(EnemyManager.Instance, run.Elapsed + 60f);
            return $"geliyor: {bd.CurrentName}";
        }

        static string EvrimHakki()
        {
            var fi = typeof(RunManager).GetField("evrimKullanilan", Ozel);
            fi.SetValue(Run, (int)fi.GetValue(Run) - 1);
            return $"evrim hakkı: {Run.EvrimHakki}";
        }

        void SilahSatiri(SkillId s)
        {
            int lv = Run ? Run.LevelOf(s) : 0;
            bool evrim = Run && Run.Stats.IsEvolved(s);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(SkillInfo.Title(s) + (evrim ? " ★" : ""), GUILayout.Width(110));
            for (int i = 0; i <= SkillInfo.MaxLevel; i++)
            {
                var eski = GUI.backgroundColor;
                if (i == lv) GUI.backgroundColor = new Color(1f, 0.75f, 0.3f);
                if (GUILayout.Button(i.ToString(), GUILayout.Width(26))) SilahSeviyesi(s, i);
                GUI.backgroundColor = eski;
            }
            using (new EditorGUI.DisabledScope(evrim || lv == 0))
                if (GUILayout.Button("Evrim", GUILayout.Width(52))) Evrimlestir(s);
            EditorGUILayout.EndHorizontal();
        }

        void SilahSeviyesi(SkillId s, int lv)
        {
            var skills = (Dictionary<SkillId, int>)typeof(RunManager).GetField("skills", Ozel).GetValue(Run);
            if (lv == 0) skills.Remove(s); else skills[s] = lv;
            Olay("SkillLeveled", s, lv);
            durum = $"{SkillInfo.Title(s)}: {lv}";
        }

        void Evrimlestir(SkillId s)
        {
            Run.Stats.Evolve(s);
            Olay("SkillEvolved", s);
            durum = $"{SkillInfo.Title(s)} evrimleşti";
        }

        void PasifSatiri(PassiveId p)
        {
            int lv = Run ? Run.Stats.LevelOf(p) : 0;
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(UpgradeOption.PassiveTitle(p), GUILayout.Width(110));
            EditorGUILayout.LabelField($"{lv}/{PlayerStats.PassiveMaxLevel}", GUILayout.Width(40));
            using (new EditorGUI.DisabledScope(lv >= PlayerStats.PassiveMaxLevel))
                if (GUILayout.Button("+1", GUILayout.Width(36)))
                {
                    Run.Stats.Apply(p, 1f);
                    if (p == PassiveId.Dayaniklilik) Run.PlayerHealth.SetMax(Run.Stats.MaxHealth, fill: true);
                    durum = $"{UpgradeOption.PassiveTitle(p)}: {Run.Stats.LevelOf(p)}";
                }
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>RunManager olayını tetikler (arayüz ve silah sistemi yeni seviyeyi görsün).</summary>
        static void Olay(string ad, params object[] args)
        {
            var fi = typeof(RunManager).GetField(ad, Ozel);
            (fi?.GetValue(Run) as System.Delegate)?.DynamicInvoke(args);
        }
    }
}
