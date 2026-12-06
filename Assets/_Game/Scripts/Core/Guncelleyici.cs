using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// GitHub sürümünden güncelleme (Harun 2026-12-06). Oyun açılınca gizli depodaki son sürüme bakar; yeni sürüm
    /// varsa ana menüde GÜNCELLE çıkar. Tıklanınca installer indirilir, sessiz kurulur, oyun kapanır ve kurulum
    /// bitince yeniden açılır. Anahtar Resources/GuncellemeAnahtari.txt'de (git dışında, yalnız okuma yetkili).
    /// Anahtar yoksa ya da editördeysek hiçbir şey yapmaz.
    /// </summary>
    public static class Guncelleyici
    {
        public const string Depo = "harun-mutlu/KulSunagi";
        public enum Hal { Bos, Hazir, Iniyor, Kuruluyor, Hata }

        public static Hal Durum { get; private set; }
        /// <summary>İndirme ilerlemesi 0-1.</summary>
        public static float Ilerleme { get; private set; }
        public static string YeniSurum { get; private set; }

        static string anahtar;
        static long varlikId;
        static long varlikBoyu;
        static bool basladi;

        /// <summary>Teşhis için: editörde de denetler, indirdiğini çalıştırmaz ve oyunu kapatmaz.</summary>
        public static bool Deneme;

        static string Klasor => Path.Combine(Application.temporaryCachePath, "Guncelleme");

        /// <summary>Açılışta bir kez çağrılır.</summary>
        public static void Baslat()
        {
            if (basladi || (Application.isEditor && !Deneme)) return;
            basladi = true;
            var ta = Resources.Load<TextAsset>("GuncellemeAnahtari");
            anahtar = ta != null ? ta.text.Trim() : null;
            if (string.IsNullOrEmpty(anahtar)) return;
            try { if (Directory.Exists(Klasor)) Directory.Delete(Klasor, true); } catch { /* eski installer hâlâ açıksa kalsın */ }
            _ = Kontrol();
        }

        static HttpClient Istemci(bool yonlendir)
        {
            var c = new HttpClient(new HttpClientHandler { AllowAutoRedirect = yonlendir });
            c.DefaultRequestHeaders.UserAgent.ParseAdd("KulSunagi-Guncelleyici");
            return c;
        }

        static HttpRequestMessage Istek(string url, string kabul)
        {
            var r = new HttpRequestMessage(HttpMethod.Get, url);
            r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", anahtar);
            r.Headers.Accept.ParseAdd(kabul);
            r.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
            return r;
        }

        static async Task Kontrol()
        {
            try
            {
                using var c = Istemci(true);
                c.Timeout = TimeSpan.FromSeconds(15);
                using var cevap = await c.SendAsync(Istek($"https://api.github.com/repos/{Depo}/releases/latest", "application/vnd.github+json"));
                if (!cevap.IsSuccessStatusCode) return;
                var surum = SurumKurallari.Coz(await cevap.Content.ReadAsStringAsync());
                if (surum == null || !SurumKurallari.DahaYeni(surum.tag_name, Deneme ? "0.0.0" : Application.version)) return;
                var v = SurumKurallari.Kurulum(surum);
                if (v == null) return;
                varlikId = v.id;
                varlikBoyu = v.size;
                YeniSurum = SurumKurallari.Sade(surum.tag_name);
                Durum = Hal.Hazir;
            }
            catch (Exception e) { UnityEngine.Debug.Log("Güncelleme denetlenemedi: " + e.Message); }
        }

        /// <summary>GÜNCELLE'ye basılınca: indir, kur, oyunu kapat.</summary>
        public static void Guncelle()
        {
            if (Durum != Hal.Hazir && Durum != Hal.Hata) return;
            Durum = Hal.Iniyor;
            Ilerleme = 0f;
            string yol = Path.Combine(Klasor, $"KulSunagi_Kurulum_{YeniSurum}.exe");
            if (!Deneme && kosucu == null)
            {
                var go = new GameObject("Guncelleyici");
                UnityEngine.Object.DontDestroyOnLoad(go);
                kosucu = go.AddComponent<Kosucu>();
            }
            // İndirme tamamen arka planda: parçalar ana iş parçacığına dönmez, hız kare hızına bağlı kalmaz
            Task.Run(() => Indir(yol));
        }

        static Kosucu kosucu;
        static string inen;

        /// <summary>Kurulum ana iş parçacığında başlatılır, ardından oyun kapanır (menüde ya da koşuda olsa da).</summary>
        sealed class Kosucu : MonoBehaviour
        {
            bool basladi;
            void Update()
            {
                if (basladi || Durum != Hal.Kuruluyor) return;
                basladi = true;
                try
                {
                    Process.Start(new ProcessStartInfo(inen, SurumKurallari.SessizKurulum) { UseShellExecute = true });
                    Application.Quit();
                }
                catch (Exception e) { UnityEngine.Debug.Log("Kurulum başlatılamadı: " + e.Message); Durum = Hal.Hata; basladi = false; }
            }
        }

        static async Task Indir(string yol)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(yol));
                // GitHub varlığı imzalı bir indirme adresine yönlendirir; anahtar o adrese gitmesin diye yönlendirme elle izlenir
                Uri adres;
                using (var c = Istemci(false))
                using (var cevap = await c.SendAsync(Istek($"https://api.github.com/repos/{Depo}/releases/assets/{varlikId}", "application/octet-stream")))
                {
                    if ((int)cevap.StatusCode / 100 != 3 || cevap.Headers.Location == null) throw new Exception("indirme adresi alınamadı: " + (int)cevap.StatusCode);
                    adres = cevap.Headers.Location;
                }
                using (var c = Istemci(true))
                {
                    c.Timeout = System.Threading.Timeout.InfiniteTimeSpan;
                    using var cevap = await c.GetAsync(adres, HttpCompletionOption.ResponseHeadersRead);
                    cevap.EnsureSuccessStatusCode();
                    long toplam = cevap.Content.Headers.ContentLength ?? varlikBoyu;
                    using var giris = await cevap.Content.ReadAsStreamAsync();
                    using var cikis = File.Create(yol);
                    var tampon = new byte[1 << 20];
                    long okunan = 0;
                    int n;
                    while ((n = await giris.ReadAsync(tampon, 0, tampon.Length)) > 0)
                    {
                        await cikis.WriteAsync(tampon, 0, n);
                        okunan += n;
                        if (toplam > 0) Ilerleme = Mathf.Clamp01((float)okunan / toplam);
                    }
                    if (toplam > 0 && okunan != toplam) throw new Exception("indirme yarım kaldı");
                }
                inen = yol;
                Durum = Hal.Kuruluyor;
                if (Deneme) UnityEngine.Debug.Log($"Güncelleme deneme: {yol} indi ({new FileInfo(yol).Length} bayt)");
            }
            catch (Exception e)
            {
                UnityEngine.Debug.Log("Güncelleme indirilemedi: " + e.Message);
                Durum = Hal.Hata;
            }
        }
    }

    /// <summary>Sürüm karşılaştırma ve GitHub cevabını çözme (test edilebilir kısım).</summary>
    public static class SurumKurallari
    {
        /// <summary>Inno Setup: ilerleme penceresi görünür, soru sorulmaz; kurulum bitince oyunu açan satır çalışır.</summary>
        public const string SessizKurulum = "/SILENT /SP- /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS";
        public const string KurulumOneki = "KulSunagi_Kurulum_";

        [Serializable] public class Varlik { public long id; public string name; public long size; }
        [Serializable] public class Surum { public string tag_name; public bool draft; public bool prerelease; public Varlik[] assets; }

        public static Surum Coz(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<Surum>(json); } catch { return null; }
        }

        public static string Sade(string etiket) => string.IsNullOrEmpty(etiket) ? "" : etiket.Trim().TrimStart('v', 'V');

        public static bool DahaYeni(string etiket, string mevcut)
        {
            if (!Version.TryParse(Normal(Sade(etiket)), out var yeni)) return false;
            if (!Version.TryParse(Normal(Sade(mevcut)), out var eski)) return true;
            return yeni > eski;
        }

        /// <summary>"1" ya da "1.2" gibi kısa yazımları System.Version'ın okuyacağı hâle getirir.</summary>
        static string Normal(string s) => string.IsNullOrEmpty(s) ? s : s.Contains(".") ? s : s + ".0";

        public static Varlik Kurulum(Surum s)
        {
            if (s?.assets == null || s.draft) return null;
            foreach (var v in s.assets)
                if (v != null && v.name != null && v.name.StartsWith(KurulumOneki) && v.name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    return v;
            return null;
        }
    }
}
