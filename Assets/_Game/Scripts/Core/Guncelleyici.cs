using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>
    /// GitHub sürümünden güncelleme (Harun 2026-12-06). Oyun açılınca açık depodaki son sürüme bakar; yeni sürüm
    /// varsa ana menüde GÜNCELLE çıkar. Tıklanınca önce yama denenir: sürümün dosya listesi (yama.json) oyunun kendi
    /// dosyalarıyla karşılaştırılır, yalnız değişen dosyalar indirilir; oyun kapanınca küçük bir betik onları yerine
    /// koyup oyunu yeniden açar. Yama olmazsa (liste yok, klasöre yazılamıyor, değişen çok büyük) tam installer
    /// indirilip sessiz kurulur. Depo açık olduğundan anahtar gerekmez; Resources/GuncellemeAnahtari.txt varsa kullanılır.
    /// Editörde (Deneme dışında) hiçbir şey yapmaz.
    /// </summary>
    public static class Guncelleyici
    {
        public const string Depo = "harun-mutlu/KulSunagi";
        public enum Hal { Bos, Hazir, Iniyor, Indi, Hata }

        public static Hal Durum { get; private set; }
        /// <summary>İndirme ilerlemesi 0-1.</summary>
        public static float Ilerleme { get; private set; }
        public static string YeniSurum { get; private set; }
        /// <summary>Son güncellemenin yolu ve indirilen bayt (teşhis).</summary>
        public static string Yol { get; private set; }
        public static long InenBayt { get; private set; }
        /// <summary>İndirilecek toplam bayt (yama ya da installer); hesaplanana kadar 0.</summary>
        public static long ToplamBayt { get; private set; }

        static string anahtar;
        static long kurulumId, kurulumBoyu, manifestId;
        static bool basladi;

        /// <summary>Teşhis için: editörde de denetler, indirdiğini çalıştırmaz ve oyunu kapatmaz.</summary>
        public static bool Deneme;
        /// <summary>Denemede yamanın uygulanacağı klasör (oyunun kurulu klasörü yerine).</summary>
        public static string DenemeKlasoru;

        static string Klasor => Path.Combine(Application.temporaryCachePath, "Guncelleme");

        /// <summary>Açılışta bir kez çağrılır.</summary>
        public static void Baslat()
        {
            if (basladi || (Application.isEditor && !Deneme)) return;
            basladi = true;
            var ta = Resources.Load<TextAsset>("GuncellemeAnahtari");
            anahtar = ta != null ? ta.text.Trim() : null;
            try { if (Directory.Exists(Klasor)) Directory.Delete(Klasor, true); } catch { /* eski installer hâlâ açıksa kalsın */ }
            _ = Kontrol(Deneme ? "0.0.0" : Application.version);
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
            if (!string.IsNullOrEmpty(anahtar)) r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", anahtar);
            r.Headers.Accept.ParseAdd(kabul);
            r.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
            return r;
        }

        static async Task<string> ApiMetni(string yol)
        {
            using var c = Istemci(true);
            c.Timeout = TimeSpan.FromSeconds(20);
            using var cevap = await c.SendAsync(Istek("https://api.github.com/repos/" + Depo + yol, "application/vnd.github+json")).ConfigureAwait(false);
            if (!cevap.IsSuccessStatusCode) return null;
            return await cevap.Content.ReadAsStringAsync().ConfigureAwait(false);
        }

        static async Task Kontrol(string mevcut)
        {
            try
            {
                var surum = SurumKurallari.Coz(await ApiMetni("/releases/latest"));
                if (surum == null || !SurumKurallari.DahaYeni(surum.tag_name, mevcut)) return;
                var v = SurumKurallari.Kurulum(surum);
                if (v == null) return;
                kurulumId = v.id;
                kurulumBoyu = v.size;
                manifestId = SurumKurallari.AdliVarlik(surum, SurumKurallari.ManifestAdi)?.id ?? 0;
                YeniSurum = SurumKurallari.Sade(surum.tag_name);
                Durum = Hal.Hazir;
            }
            catch (Exception e) { UnityEngine.Debug.Log("Güncelleme denetlenemedi: " + e.Message); }
        }

        /// <summary>GÜNCELLE'ye basılınca: yama ya da installer indirilir, sonra uygulanır ve oyun kapanır.</summary>
        public static void Guncelle()
        {
            if (Durum != Hal.Hazir && Durum != Hal.Hata) return;
            Durum = Hal.Iniyor;
            Ilerleme = 0f;
            InenBayt = 0;
            ToplamBayt = 0;
            // Unity'ye ait değerler ana iş parçacığında alınır; indirme tamamen arka planda yürür
            var is_ = new Is
            {
                klasor = Klasor,
                oyunKlasoru = Deneme && DenemeKlasoru != null ? DenemeKlasoru : Path.GetDirectoryName(Application.dataPath),
                exe = Path.GetFileName(Deneme ? "KulSunagi.exe" : Process.GetCurrentProcess().MainModule.FileName),
                pid = Deneme ? -1 : Process.GetCurrentProcess().Id,
                surum = YeniSurum,
            };
            Task.Run(() => Arkada(is_));
        }

        sealed class Is { public string klasor, oyunKlasoru, exe, surum; public int pid; }

        static string calistir, argumanlar;

        /// <summary>
        /// İndirme bitince paneldeki YENİDEN BAŞLAT: yama betiğini ya da installer'ı başlatır ve oyunu kapatır. Betik oyunun
        /// kapanmasını bekler, dosyaları yerine koyar ve oyunu yeniden açar (installer da kurulum sonunda açar).
        /// </summary>
        public static void YenidenBaslat()
        {
            if (Durum != Hal.Indi || string.IsNullOrEmpty(calistir) || Deneme) return;
            try
            {
                Process.Start(new ProcessStartInfo(calistir, argumanlar) { UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden });
                Application.Quit();
            }
            catch (Exception e) { UnityEngine.Debug.Log("Güncelleme başlatılamadı: " + e.Message); Durum = Hal.Hata; }
        }

        static async Task Arkada(Is j)
        {
            try
            {
                if (manifestId != 0 && Yazilabilir(j.oyunKlasoru))
                {
                    try
                    {
                        if (await Yama(j).ConfigureAwait(false)) return;
                    }
                    catch (Exception e) { UnityEngine.Debug.Log("Yama olmadı, tam kuruluma geçiliyor: " + e.Message); }
                }
                await Kurulum(j).ConfigureAwait(false);
            }
            catch (Exception e)
            {
                UnityEngine.Debug.Log("Güncelleme indirilemedi: " + e.Message);
                Durum = Hal.Hata;
            }
        }

        static bool Yazilabilir(string klasor)
        {
            try
            {
                string f = Path.Combine(klasor, ".yazma_denemesi");
                File.WriteAllText(f, "1");
                File.Delete(f);
                return true;
            }
            catch { return false; }
        }

        /// <summary>GitHub varlığının imzalı indirme adresi (anahtar o adrese gitmesin diye yönlendirme elle izlenir).</summary>
        static async Task<Uri> VarlikAdresi(long id)
        {
            using var c = Istemci(false);
            using var cevap = await c.SendAsync(Istek($"https://api.github.com/repos/{Depo}/releases/assets/{id}", "application/octet-stream")).ConfigureAwait(false);
            if ((int)cevap.StatusCode / 100 != 3 || cevap.Headers.Location == null) throw new Exception("indirme adresi alınamadı: " + (int)cevap.StatusCode);
            return cevap.Headers.Location;
        }

        /// <summary>Varlığı indirir; gz ise açarak yazar. İndirilen (sıkışık) baytlar ilerlemeye eklenir.</summary>
        static async Task VarlikIndir(long id, string yol, bool gz, long toplam)
        {
            var adres = await VarlikAdresi(id).ConfigureAwait(false);
            using var c = Istemci(true);
            c.Timeout = System.Threading.Timeout.InfiniteTimeSpan;
            using var cevap = await c.GetAsync(adres, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
            cevap.EnsureSuccessStatusCode();
            Directory.CreateDirectory(Path.GetDirectoryName(yol));
            using var ham = await cevap.Content.ReadAsStreamAsync().ConfigureAwait(false);
            using var sayac = new SayacAkisi(ham, n => { InenBayt += n; if (toplam > 0) Ilerleme = Mathf.Clamp01((float)InenBayt / toplam); });
            using var giris = gz ? (Stream)new GZipStream(sayac, CompressionMode.Decompress) : sayac;
            using var cikis = File.Create(yol);
            await giris.CopyToAsync(cikis, 1 << 20).ConfigureAwait(false);
        }

        static async Task<bool> Yama(Is j)
        {
            Yol = "yama";
            string manifestYolu = Path.Combine(j.klasor, SurumKurallari.ManifestAdi);
            await VarlikIndir(manifestId, manifestYolu, false, 0).ConfigureAwait(false);
            InenBayt = 0;
            var m = SurumKurallari.ManifestCoz(File.ReadAllText(manifestYolu));
            if (m?.dosyalar == null || m.dosyalar.Length == 0) return false;

            // Değişen dosyalar: boyu ya da imzası tutmayanlar
            var gereken = new List<SurumKurallari.Dosya>();
            foreach (var d in m.dosyalar)
            {
                string yerel = Path.Combine(j.oyunKlasoru, d.yol);
                if (!File.Exists(yerel) || new FileInfo(yerel).Length != d.boy || Imza(yerel) != d.sha) gereken.Add(d);
            }

            // Dosyalar hangi sürüme yüklendiyse oradadır: bütün sürümlerin varlıkları ada göre toplanır
            var varliklar = new Dictionary<string, SurumKurallari.Varlik>();
            for (int sayfa = 1; sayfa < 20; sayfa++)
            {
                var liste = SurumKurallari.ListeCoz(await ApiMetni($"/releases?per_page=100&page={sayfa}").ConfigureAwait(false));
                if (liste == null || liste.Length == 0) break;
                foreach (var s in liste)
                    if (s?.assets != null && !s.draft)
                        foreach (var v in s.assets) if (v?.name != null && !varliklar.ContainsKey(v.name)) varliklar[v.name] = v;
                if (liste.Length < 100) break;
            }
            long toplam = 0;
            var plan = new List<(SurumKurallari.Dosya d, SurumKurallari.Varlik v)>();
            foreach (var d in gereken)
            {
                if (!varliklar.TryGetValue(SurumKurallari.YamaAdi(d.sha), out var v)) return false;
                plan.Add((d, v));
                toplam += v.size;
            }
            if (!SurumKurallari.YamaDeger(toplam, kurulumBoyu)) return false;
            ToplamBayt = toplam;

            string yeni = Path.Combine(j.klasor, "yeni");
            if (Directory.Exists(yeni)) Directory.Delete(yeni, true);
            Directory.CreateDirectory(yeni);
            foreach (var (d, v) in plan)
            {
                string hedef = Path.Combine(yeni, d.yol);
                await VarlikIndir(v.id, hedef, true, toplam).ConfigureAwait(false);
                if (Imza(hedef) != d.sha) throw new Exception("imza tutmadı: " + d.yol);
            }

            string betik = Path.Combine(j.klasor, "uygula.ps1");
            File.WriteAllText(betik, SurumKurallari.UygulamaBetigi(j.pid, yeni, j.oyunKlasoru, j.exe, j.surum, !Deneme), new UTF8Encoding(true));
            calistir = "powershell.exe";
            argumanlar = $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{betik}\"";
            UnityEngine.Debug.Log($"Güncelleme yaması hazır: {plan.Count} dosya, {toplam} bayt ({betik})");
            Ilerleme = 1f;
            Durum = Hal.Indi;
            return true;
        }

        static async Task Kurulum(Is j)
        {
            Yol = "kurulum";
            InenBayt = 0;
            ToplamBayt = kurulumBoyu;
            string yol = Path.Combine(j.klasor, $"KulSunagi_Kurulum_{j.surum}.exe");
            await VarlikIndir(kurulumId, yol, false, kurulumBoyu).ConfigureAwait(false);
            if (kurulumBoyu > 0 && new FileInfo(yol).Length != kurulumBoyu) throw new Exception("indirme yarım kaldı");
            calistir = yol;
            argumanlar = SurumKurallari.SessizKurulum;
            if (Deneme) UnityEngine.Debug.Log($"Güncelleme deneme: {yol} indi ({new FileInfo(yol).Length} bayt)");
            Ilerleme = 1f;
            Durum = Hal.Indi;
        }

        public static string Imza(string yol)
        {
            using var sha = SHA256.Create();
            using var f = File.OpenRead(yol);
            var h = sha.ComputeHash(f);
            var sb = new StringBuilder(64);
            foreach (var b in h) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        /// <summary>Okunan baytları sayan ince akış (sıkışık indirme ilerlemesi için).</summary>
        sealed class SayacAkisi : Stream
        {
            readonly Stream ic; readonly Action<int> say;
            public SayacAkisi(Stream ic, Action<int> say) { this.ic = ic; this.say = say; }
            public override int Read(byte[] b, int o, int n) { int r = ic.Read(b, o, n); if (r > 0) say(r); return r; }
            public override async Task<int> ReadAsync(byte[] b, int o, int n, System.Threading.CancellationToken t)
            { int r = await ic.ReadAsync(b, o, n, t).ConfigureAwait(false); if (r > 0) say(r); return r; }
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long o, SeekOrigin s) => throw new NotSupportedException();
            public override void SetLength(long v) => throw new NotSupportedException();
            public override void Write(byte[] b, int o, int n) => throw new NotSupportedException();
            protected override void Dispose(bool d) { if (d) ic.Dispose(); base.Dispose(d); }
        }
    }

    /// <summary>Sürüm karşılaştırma, GitHub cevabı, yama listesi ve uygulama betiği (test edilebilir kısım).</summary>
    public static class SurumKurallari
    {
        /// <summary>Inno Setup: ilerleme penceresi görünür, soru sorulmaz; kurulum bitince oyunu açan satır çalışır.</summary>
        public const string SessizKurulum = "/SILENT /SP- /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS";
        public const string KurulumOneki = "KulSunagi_Kurulum_";
        public const string ManifestAdi = "yama.json";
        /// <summary>Installer'ın Windows'taki kaldırma kaydı (sürüm yazısı yamadan sonra güncellenir).</summary>
        public const string KayitAnahtari = @"HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{6B0F3C1E-9A47-4C2B-8E55-4B1D2F7A9C30}_is1";
        /// <summary>Değişen dosyalar installer'ın bu oranından büyükse yama yerine tam kurulum.</summary>
        public const float YamaSiniri = 0.7f;

        [Serializable] public class Varlik { public long id; public string name; public long size; }
        [Serializable] public class Surum { public string tag_name; public bool draft; public bool prerelease; public Varlik[] assets; }
        [Serializable] class Liste { public Surum[] items; }
        [Serializable] public class Dosya { public string yol; public string sha; public long boy; }
        [Serializable] public class Manifest { public string surum; public Dosya[] dosyalar; }

        public static Surum Coz(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<Surum>(json); } catch { return null; }
        }

        /// <summary>GitHub sürüm listesi kök dizi döner; JsonUtility için sarılır.</summary>
        public static Surum[] ListeCoz(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<Liste>("{\"items\":" + json + "}")?.items; } catch { return null; }
        }

        public static Manifest ManifestCoz(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<Manifest>(json); } catch { return null; }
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

        public static Varlik AdliVarlik(Surum s, string ad)
        {
            if (s?.assets == null) return null;
            foreach (var v in s.assets) if (v != null && v.name == ad) return v;
            return null;
        }

        public static Varlik Kurulum(Surum s)
        {
            if (s?.assets == null || s.draft) return null;
            foreach (var v in s.assets)
                if (v != null && v.name != null && v.name.StartsWith(KurulumOneki) && v.name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    return v;
            return null;
        }

        /// <summary>Yama dosyasının GitHub'daki adı: içeriğin imzasından (aynı dosya bir kez yüklenir).</summary>
        public static string YamaAdi(string sha) => "d_" + sha.Substring(0, 32) + ".gz";

        public static bool YamaDeger(long yamaBoyu, long kurulumBoyu) => kurulumBoyu <= 0 || yamaBoyu <= kurulumBoyu * YamaSiniri;

        static string Tirnak(string s) => "'" + s.Replace("'", "''") + "'";

        /// <summary>
        /// Oyun kapanınca çalışan PowerShell betiği: oyunun çıkmasını bekler, yeni dosyaları yerine kopyalar (kilitliyse
        /// birkaç kez dener), kaldırma kaydındaki sürümü yazar ve istenirse oyunu yeniden açar.
        /// </summary>
        public static string UygulamaBetigi(int pid, string yeni, string oyunKlasoru, string exe, string surum, bool yenidenAc)
        {
            var sb = new StringBuilder();
            sb.AppendLine("$ErrorActionPreference = 'Stop'");
            sb.AppendLine($"$kaynak = {Tirnak(yeni.TrimEnd('\\', '/'))}");
            sb.AppendLine($"$hedef = {Tirnak(oyunKlasoru.TrimEnd('\\', '/'))}");
            if (pid > 0) sb.AppendLine($"try {{ Wait-Process -Id {pid} -Timeout 60 }} catch {{ }}");
            sb.AppendLine("Start-Sleep -Milliseconds 400");
            sb.AppendLine("foreach ($f in Get-ChildItem -LiteralPath $kaynak -Recurse -File) {");
            sb.AppendLine("  $t = Join-Path $hedef $f.FullName.Substring($kaynak.Length + 1)");
            sb.AppendLine("  New-Item -ItemType Directory -Force -Path (Split-Path -Parent $t) | Out-Null");
            sb.AppendLine("  for ($i = 0; $i -lt 30; $i++) { try { Copy-Item -LiteralPath $f.FullName -Destination $t -Force; break } catch { Start-Sleep -Milliseconds 500 } }");
            sb.AppendLine("}");
            sb.AppendLine($"try {{ if (Test-Path {Tirnak(KayitAnahtari)}) {{ Set-ItemProperty -Path {Tirnak(KayitAnahtari)} -Name DisplayVersion -Value {Tirnak(surum)} }} }} catch {{ }}");
            sb.AppendLine("Remove-Item -LiteralPath $kaynak -Recurse -Force -ErrorAction SilentlyContinue");
            if (yenidenAc) sb.AppendLine($"Start-Process -FilePath (Join-Path $hedef {Tirnak(exe)}) -WorkingDirectory $hedef");
            return sb.ToString();
        }
    }
}
