using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>
    /// Donmuş Mezarlık ve Lav Sunağı yerleşimi (onaylı taslaktaki gibi). Küllü Orman'ın kurulumuyla aynı yerleştirme
    /// kurallarını kullanır: başlangıç meydanı, rampa koridorları ve dere/lav yatağı boş kalır, dekor uçurum kenarına konmaz.
    /// </summary>
    public static partial class DunyaKurucu
    {
        // ---------- malzeme değiştirme ----------

        static readonly Dictionary<string, Material> malzemeOnbellek = new Dictionary<string, Material>();

        static Material M(string ad)
        {
            if (!malzemeOnbellek.TryGetValue(ad, out var m) || m == null)
                malzemeOnbellek[ad] = m = AssetDatabase.LoadAssetAtPath<Material>($"{Data}/Materials/{ad}.mat");
            if (m == null) throw new System.Exception("malzeme yok: " + ad);
            return m;
        }

        /// <summary>Nesnenin malzemelerini ada göre değiştirir (paket modellerinin karlı ya da kömür hâli).</summary>
        static void Boya(GameObject go, params (string eski, string yeni)[] es)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                bool degisti = false;
                for (int i = 0; i < mats.Length; i++)
                    foreach (var (eski, yeni) in es)
                        if (mats[i] != null && mats[i].name == eski) { mats[i] = M(yeni); degisti = true; }
                if (degisti) r.sharedMaterials = mats;
            }
        }

        static readonly (string, string)[] Karli = { ("Q_YaprakCam", "Q_YaprakCamKarli"), ("Q_Kabuk", "Q_KabukKarli"), ("Q_KabukYanik", "Q_KabukKarli"), ("Q_KayaYosun", "Q_KayaKarli") };
        static readonly (string, string)[] Komur = { ("Q_KabukYanik", "Q_KabukKomur"), ("Q_Kabuk", "Q_KabukKomur"), ("Q_KayaYosun", "Q_KayaBazalt"), ("Q_KayaKul", "Q_KayaBazalt") };

        static readonly string[] MezarTaslari = { "DM_MezarTasi_1", "DM_MezarTasi_2", "DM_MezarTasi_3" };
        static readonly string[] Kriptalar = { "DM_Kripta_1", "DM_Kripta_2", "DM_Kripta_3" };
        static readonly string[] Kristaller = { "DM_BuzKristal_1", "DM_BuzKristal_2" };
        static readonly string[] KarYiginlari = { "DM_KarYigini_1", "DM_KarYigini_2" };
        static readonly string[] Dikenler = { "LS_Diken_1", "LS_Diken_2" };

        static readonly Color BuzIsigi = new Color(0.45f, 0.8f, 1f), FenerRengi = new Color(1f, 0.72f, 0.4f), LavIsigi = new Color(1f, 0.42f, 0.12f);

        /// <summary>Işığı dünya konumuna koyar (modelin kök dönüşünden ve ölçeğinden bağımsız).</summary>
        static void DunyaIsik(Transform parent, Vector3 dunya, Color c, float range, float intensity, bool titrek = true)
        {
            var t = new GameObject("IsikKoku").transform;
            t.SetParent(parent, false);
            t.position = dunya;
            t.rotation = Quaternion.identity;
            Isik(t, Vector3.zero, c, range, intensity, titrek);
        }

        /// <summary>Nesneyi dünya X ve Z boyunda istenen ölçüye getirir (kök dönüşü hangi yerel ekseni nereye çevirirse).</summary>
        static void DunyaBoyu(GameObject go, float x, float z)
        {
            var b = go.GetComponentInChildren<Renderer>().bounds;
            var ls = go.transform.localScale;
            int Eksen(Vector3 dunyaYon)
            {
                var l = go.transform.InverseTransformDirection(dunyaYon);
                l = new Vector3(Mathf.Abs(l.x), Mathf.Abs(l.y), Mathf.Abs(l.z));
                return l.x >= l.y && l.x >= l.z ? 0 : l.y >= l.z ? 1 : 2;
            }
            ls[Eksen(Vector3.right)] *= x / Mathf.Max(b.size.x, 1e-3f);
            ls[Eksen(Vector3.forward)] *= z / Mathf.Max(b.size.z, 1e-3f);
            go.transform.localScale = ls;
        }

        // ---------- simge yapılar ----------

        static void YeniSimge(Transform world, HaritaVerisi.Simge s)
        {
            switch (s.tur)
            {
                case HaritaVerisi.SimgeTuru.Sapel: Sapel(world, s); break;
                case HaritaVerisi.SimgeTuru.DonmusGol: Gol(world, s); break;
                case HaritaVerisi.SimgeTuru.Kriptalar: KriptaOgesi(world, s); break;
                case HaritaVerisi.SimgeTuru.MezarSirasi: MezarSiralari(world, s); break;
                case HaritaVerisi.SimgeTuru.BuzKristal: BuzKristali(world, s); break;
                case HaritaVerisi.SimgeTuru.AtesTapinagi: Tapinak(world, s); break;
                case HaritaVerisi.SimgeTuru.ObsidyenDiken: DikenOgesi(world, s); break;
                case HaritaVerisi.SimgeTuru.Baca: Baca(world, s); break;
            }
        }

        /// <summary>Şapel başlangıca bakar; kapısına giden yolda fenerler, iki yanında donmuş heykeller.</summary>
        static void Sapel(Transform world, HaritaVerisi.Simge s)
        {
            var bas = Zemin.Harita.baslangic;
            var go = Koy(world, "DM_Sapel", s.Merkez, 1f, 0f, collider: true, force: true, zeminKontrol: false, yaw: YuzunuCevir(s.Merkez, bas));
            go.name = "Sapel";
            var yon = (bas - s.Merkez).normalized;
            var dik = Vector2.Perpendicular(yon);
            for (int i = 0; i < 3; i++)
                foreach (float k in new[] { -1f, 1f })
                    Fener(world, s.Merkez + yon * (12f + i * 7f) + dik * k * 4.5f, i < 2);
            foreach (float k in new[] { -1f, 1f })
            {
                var p = s.Merkez + yon * 9f + dik * k * 9f;
                var h = Koy(world, "DM_Heykel", p, 1.1f, 0f, collider: true, force: true, zeminKontrol: false, yaw: YuzunuCevir(p, bas));
                h.name = "Heykel";
            }
            for (int i = 0; i < 8; i++) Kucuk(world, Sec(KarYiginlari), s.Merkez + Daire(s.r + 3f), RR(0.6f, 1f), zorla: true);
        }

        /// <summary>Buzla kaplı göl: düz elips (kaymaz), kıyısında kar yığınları ve kırık mezar taşları.</summary>
        static void Gol(Transform world, HaritaVerisi.Simge s)
        {
            var go = Koy(world, "DM_Gol", s.Merkez, 1f, 0f, force: true, zeminKontrol: false, yaw: 0f);
            go.transform.rotation = Model("DM_Gol").transform.localRotation;
            DunyaBoyu(go, s.rx * 2f, s.rz * 2f);
            go.transform.position = new Vector3(s.x, Zemin.Yukseklik(s.x, s.z) + 0.04f, s.z);
            go.name = "DonmusGol";
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < 26; i++)
            {
                float a = R01() * Mathf.PI * 2f;
                var p = s.Merkez + new Vector2(Mathf.Cos(a) * (s.rx + RR(2f, 6f)), Mathf.Sin(a) * (s.rz + RR(2f, 6f)));
                if (R01() < 0.7f) Kucuk(world, Sec(KarYiginlari), p, RR(0.7f, 1.3f), zorla: true);
                else Koy(world, "DM_MezarTasi_3", p, RR(0.9f, 1.2f), 0f, force: true, zeminKontrol: false);
            }
        }

        /// <summary>Kripta öbeği: altı anıt mezar ortaya bakar, aralarında fenerler ve demir çitler.</summary>
        static void KriptaOgesi(Transform world, HaritaVerisi.Simge s)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f + 0.3f;
                var p = s.Merkez + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s.r * 0.62f;
                var go = Koy(world, Sec(Kriptalar), p, RR(1.1f, 1.3f), 0f, collider: true, force: true, zeminKontrol: false, yaw: YuzunuCevir(p, s.Merkez));
                go.name = "Kripta";
                float b = a + Mathf.PI / 6f;
                var f = s.Merkez + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * s.r * 0.66f;
                if (i % 2 == 0) Fener(world, f, true);
                else Koy(world, "DM_Cit", f, 1.2f, 0f, force: true, zeminKontrol: false, yaw: -b * Mathf.Rad2Deg);
            }
            for (int i = 0; i < 10; i++) Koy(world, Sec(MezarTaslari), s.Merkez + Daire(s.r - 6f) * 1f, RR(0.9f, 1.2f), 1.5f, force: false, zeminKontrol: false, yaw: RR(-20f, 20f));
        }

        /// <summary>Mezar sıraları: 9 m aralıklı sıralar, her 4 taşta bir 8 m'lik geçit; ortası sunak için boş.</summary>
        static void MezarSiralari(Transform world, HaritaVerisi.Simge s)
        {
            int sira = 0;
            for (float z = -s.rz + 5f; z <= s.rz - 4f; z += 9f, sira++)
            {
                float x = -s.rx + 4f;
                int k = 0;
                while (x <= s.rx - 4f)
                {
                    var p = s.Merkez + new Vector2(x, z);
                    if ((p - s.Merkez).magnitude > 9f)
                        Koy(world, Sec(MezarTaslari), p + new Vector2(RR(-0.3f, 0.3f), RR(-0.3f, 0.3f)), RR(0.95f, 1.2f), 0f, force: true, zeminKontrol: false, yaw: 180f + RR(-8f, 8f));
                    k++;
                    x += k % 4 == 0 ? 8f : 3f;
                }
            }
            // Kenarlarda çit ve köşelerde fener
            for (float x = -s.rx; x <= s.rx; x += 3.1f)
                foreach (float z in new[] { -s.rz - 2f, s.rz + 2f })
                    if (Mathf.Abs(x) > 6f) Koy(world, "DM_Cit", s.Merkez + new Vector2(x, z), 1f, 0f, force: true, zeminKontrol: false, yaw: 0f);
            foreach (var c in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
                Fener(world, s.Merkez + new Vector2(c.x * (s.rx + 3f), c.y * (s.rz + 3f)), true);
        }

        /// <summary>Buz kristali öbeği: sunağın çevresinde beş parlayan küme, mavi ışık.</summary>
        static void BuzKristali(Transform world, HaritaVerisi.Simge s)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f + 0.5f;
                var p = s.Merkez + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s.r * 0.75f;
                var go = Koy(world, Sec(Kristaller), p, RR(1.1f, 1.6f), 0f, collider: true, force: true, zeminKontrol: false);
                go.name = "BuzKristali";
                if (i % 2 == 0) DunyaIsik(go.transform, go.transform.position + Vector3.up * 2.5f, BuzIsigi, 11f, 2.6f, false);
            }
        }

        static void Fener(Transform world, Vector2 p, bool isik)
        {
            if (p.magnitude > RunConfig.ArenaRadius - 2f) return;
            var go = Koy(world, "DM_Fener", p, 1.15f, 0.8f, force: true, zeminKontrol: false);
            go.name = "Fener";
            if (isik) DunyaIsik(go.transform, go.transform.position + Vector3.up * 3.2f, FenerRengi, 9f, 2.4f);
        }

        /// <summary>Ateş tapınağı: sütunlarda ve ateş kâsesinde çarpıştırıcı; içinden yürünür.</summary>
        static void Tapinak(Transform world, HaritaVerisi.Simge s)
        {
            var go = Koy(world, "LS_Tapinak", s.Merkez, 1f, 0f, force: true, zeminKontrol: false, yaw: 0f);
            go.transform.position = new Vector3(s.x, Zemin.Yukseklik(s.x, s.z) - 0.05f, s.z);
            go.name = "Tapinak";
            // Kaide 1,8 m yükseliyor: basamak gibi çıkılsın diye çarpıştırıcı yok, yalnız sütunlar ve kâse engel
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.PI / 8f + i * Mathf.PI / 4f;
                var t = new GameObject("Sutun").transform;
                t.SetParent(go.transform, false);
                t.position = go.transform.position + new Vector3(Mathf.Cos(a) * 11f, 0f, Mathf.Sin(a) * 11f);
                t.rotation = Quaternion.identity;
                t.localScale = Vector3.one / Mathf.Max(go.transform.lossyScale.x, 1e-4f);
                var c = t.gameObject.AddComponent<CapsuleCollider>();
                c.radius = 1.1f; c.height = 9f; c.center = new Vector3(0f, 4.5f, 0f);
                t.gameObject.AddComponent<EngelKaydi>();
            }
            var k = new GameObject("Kase").transform;
            k.SetParent(go.transform, false);
            k.position = go.transform.position;
            k.rotation = Quaternion.identity;
            k.localScale = Vector3.one / Mathf.Max(go.transform.lossyScale.x, 1e-4f);
            var kc = k.gameObject.AddComponent<CapsuleCollider>();
            kc.radius = 3.6f; kc.height = 3f; kc.center = new Vector3(0f, 1.5f, 0f);
            k.gameObject.AddComponent<EngelKaydi>();
            DunyaIsik(go.transform, go.transform.position + Vector3.up * 4f, LavIsigi, 22f, 3.2f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                DunyaIsik(go.transform, go.transform.position + new Vector3(Mathf.Cos(a) * 11f, 8.5f, Mathf.Sin(a) * 11f), LavIsigi, 10f, 1.6f);
            }
        }

        static void DikenOgesi(Transform world, HaritaVerisi.Simge s)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f + 0.2f;
                var p = s.Merkez + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s.r * 0.78f;
                var go = Koy(world, Sec(Dikenler), p, RR(0.9f, 1.3f), 0f, collider: true, force: true, zeminKontrol: false);
                go.name = "ObsidyenDiken";
            }
            var l = new GameObject("Isik").transform;
            l.SetParent(world, false);
            l.position = Zemin.Yere(new Vector3(s.x, 0f, s.z), 1.5f);
            Isik(l, Vector3.zero, LavIsigi, 14f, 1.4f, true);
        }

        static void Baca(Transform world, HaritaVerisi.Simge s)
        {
            var go = Koy(world, "LS_Baca", s.Merkez, RR(1f, 1.3f), 0f, collider: true, force: true, zeminKontrol: false);
            go.name = "Baca";
            DunyaIsik(go.transform, go.transform.position + Vector3.up * 3.5f, LavIsigi, 12f, 3f);
        }

        // ---------- Donmuş Mezarlık ----------

        static bool KarliAgac(Transform world, Vector2 p, float clearance)
        {
            if (p.magnitude > RunConfig.ArenaRadius - 2f || !dolu.Bos(p, 1.4f)) return false;
            bool cam = R01() < 0.78f;
            var go = Koy(world, cam ? Sec(Camlar) : Sec(OluAgaclar), p, cam ? RR(0.9f, 1.45f) : RR(0.5f, 0.75f), clearance, force: true);
            if (go == null) return false;
            Boya(go, Karli);
            Govde(go, cam ? 0.42f : 0.7f, 6f);
            return true;
        }

        static void KarliKaya(Transform world, Vector2 p, float s)
        {
            if (p.magnitude > RunConfig.ArenaRadius - 2f) return;
            Boya(Koy(world, Sec(Kayalar), p, s, 1.6f * s, collider: true), Karli);
        }

        static void KurMezarlik(Transform world, float R)
        {
            // Sınır: kayalık halka ve karlı dağ ormanı
            int cliffs = Mathf.CeilToInt(2f * Mathf.PI * (R + 4f) / 16f);
            for (int i = 0; i < cliffs; i++)
            {
                float a = i * Mathf.PI * 2f / cliffs + RR(-0.03f, 0.03f);
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (R + RR(3f, 9f));
                Koy(world, "Kayalik", p, RR(1.2f, 2.0f), 0f, force: true, yaw: -a * Mathf.Rad2Deg + 90f + RR(-25f, 25f));
            }
            for (int i = 0; i < 1000; i++)
            {
                float a = R01() * Mathf.PI * 2f, d = RR(R + 5f, R + 48f);
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                var go = R01() < 0.8f ? Koy(world, Sec(Camlar), p, RR(1.1f, 1.8f), 0f, force: true) : Koy(world, Sec(OluAgaclar), p, RR(0.7f, 1.0f), 0f, force: true);
                Boya(go, Karli);
            }
            // Kenar bandı: sık karlı çam ve kaya
            for (int i = 0; i < 1400; i++)
            {
                float a = R01() * Mathf.PI * 2f, d = Mathf.Lerp(R - 3f, R - 42f, Mathf.Pow(R01(), 1.6f));
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                if (R01() < 0.82f) KarliAgac(world, p, 3.2f); else KarliKaya(world, p, RR(1.2f, 2.6f));
            }
            float inner = R - 40f;
            // Büyük kaya kütleleri
            for (int i = 0; i < 14; i++)
            {
                var p = Rastgele(inner, 12f);
                var go = Koy(world, Sec(Kayalar), p, 1f, 10f, collider: true);
                if (go == null) continue;
                var rb = go.GetComponentInChildren<Renderer>().bounds;
                go.transform.localScale = Vector3.one * (RR(6f, 12f) / Mathf.Max(rb.size.x, rb.size.z, 0.01f));
                go.name = "KayaKutlesi";
                Boya(go, Karli);
            }
            // Karlı çam koruları, dibinde kar yığınları ve eski mezarlar
            int koru = 0;
            for (int deneme = 0; deneme < 1400 && koru < 120; deneme++)
            {
                var c = Daire(inner);
                if (!dolu.Bos(c, 14f) || !DekorKonur(c, 4f)) continue;
                int n = rng.Next(3, 7);
                for (int i = 0; i < n; i++) KarliAgac(world, c + Daire(6f), 1.6f);
                for (int i = 0; i < 2; i++) Kucuk(world, Sec(KarYiginlari), c + Daire(6.5f), RR(0.5f, 0.9f));
                if (R01() < 0.45f) Koy(world, Sec(MezarTaslari), c + Daire(6f), RR(0.9f, 1.15f), 1.2f, yaw: RR(150f, 210f));
                dolu.Ekle(c, 7f);
                koru++;
            }
            // Dağınık: yalnız ağaçlar, kayalar, mezar taşları, fenerler, heykeller, kar yığınları
            for (int i = 0; i < 200; i++) KarliAgac(world, Rastgele(inner, 3f), 3f);
            for (int i = 0; i < 90; i++) KarliKaya(world, Rastgele(inner, 2.5f), RR(0.5f, 1.4f));
            for (int i = 0; i < 160; i++) Koy(world, Sec(MezarTaslari), Rastgele(inner, 1.5f), RR(0.9f, 1.2f), 1.2f, yaw: RR(150f, 210f));
            int fenerIsik = 0;
            for (int i = 0; i < 26; i++)
            {
                var p = Rastgele(inner, 4f);
                if (DekorKonur(p, 1f)) { Fener(world, p, fenerIsik < 14); fenerIsik++; dolu.Ekle(p, 4f); }
            }
            for (int i = 0; i < 12; i++)
            {
                var p = Rastgele(inner, 4f);
                var go = Koy(world, "DM_Heykel", p, RR(1f, 1.2f), 3f, collider: true);
                if (go != null) go.name = "Heykel";
            }
            for (int i = 0; i < 160; i++) Kucuk(world, Sec(KarYiginlari), Rastgele(inner, 1f), RR(0.4f, 1.1f));
            for (int i = 0; i < 18; i++)
            {
                var p = Rastgele(inner, 3f);
                var go = Koy(world, Sec(Kristaller), p, RR(0.5f, 0.8f), 2.5f, collider: true);
                if (go != null) go.name = "BuzKristali";
            }
        }

        /// <summary>Mezarlık otları: seyrek, kırağı tutmuş.</summary>
        public static InstancedScatter.Kind[] KiragiOtlari() => new[]
        {
            new InstancedScatter.Kind { mesh = MeshOf("Q_Grass_Wispy_Short"), materials = new[] { M("Q_OtKiragi") }, count = 14000, minScale = 0.45f, maxScale = 0.85f },
        };

        // ---------- Lav Sunağı ----------

        static bool KomurAgac(Transform world, Vector2 p, float clearance)
        {
            if (p.magnitude > RunConfig.ArenaRadius - 2f || !dolu.Bos(p, 1.4f)) return false;
            var go = Koy(world, Sec(OluAgaclar), p, RR(0.55f, 0.95f), clearance, force: true);
            if (go == null) return false;
            Boya(go, Komur);
            Govde(go, 0.7f, 6f);
            return true;
        }

        static void Bazalt(Transform world, Vector2 p, string model, float s, bool collider)
        {
            if (p.magnitude > RunConfig.ArenaRadius - 2f) return;
            Koy(world, model, p, s, 1.4f * s, collider: collider, yaw: RR(0f, 60f));
        }

        static void KurLav(Transform world, float R)
        {
            var H = Zemin.Harita;
            // Sınır: kayalık halka, dağda kömür ağaçlar ve bazalt
            int cliffs = Mathf.CeilToInt(2f * Mathf.PI * (R + 4f) / 16f);
            for (int i = 0; i < cliffs; i++)
            {
                float a = i * Mathf.PI * 2f / cliffs + RR(-0.03f, 0.03f);
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (R + RR(3f, 9f));
                Koy(world, "Kayalik", p, RR(1.2f, 2.0f), 0f, force: true, yaw: -a * Mathf.Rad2Deg + 90f + RR(-25f, 25f));
            }
            for (int i = 0; i < 700; i++)
            {
                float a = R01() * Mathf.PI * 2f, d = RR(R + 5f, R + 48f);
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                if (R01() < 0.6f) Boya(Koy(world, Sec(OluAgaclar), p, RR(0.7f, 1.1f), 0f, force: true), Komur);
                else Koy(world, "LS_Bazalt_1", p, RR(1.2f, 2.2f), 0f, force: true, yaw: RR(0f, 60f));
            }
            // Kenar bandı
            for (int i = 0; i < 1100; i++)
            {
                float a = R01() * Mathf.PI * 2f, d = Mathf.Lerp(R - 3f, R - 42f, Mathf.Pow(R01(), 1.6f));
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                float k = R01();
                if (k < 0.5f) KomurAgac(world, p, 3.2f);
                else if (k < 0.8f) Bazalt(world, p, R01() < 0.5f ? "LS_Bazalt_1" : "LS_Bazalt_2", RR(0.9f, 1.5f), true);
                else Boya(Koy(world, Sec(Kayalar), p, RR(1.2f, 2.4f), 3f, collider: true), Komur);
            }
            float inner = R - 40f;
            // Platoların uçurumunda altıgen bazalt sütunlar (rampa koridorları boş)
            for (int i = 0; i < H.platolar.Length; i++)
            {
                var t = H.platolar[i];
                float ust = Zemin.PlatoUstu(i);
                int n = Mathf.CeilToInt(2f * Mathf.PI * t.r / 2.6f);
                for (int k = 0; k < n; k++)
                {
                    float a = k * Mathf.PI * 2f / n;
                    float kr = Zemin.KenarYaricapi(i, a);
                    var p = t.Merkez + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (kr + RR(0.4f, 1.6f));
                    if (!dolu.Bos(p, 1.2f)) continue;
                    var go = Koy(world, R01() < 0.5f ? "LS_Bazalt_1" : "LS_Bazalt_2", p, 1f, 0f, force: true, zeminKontrol: false, yaw: RR(0f, 60f));
                    float taban = Zemin.Taban(p.x, p.y);
                    var b = go.GetComponentInChildren<Renderer>().bounds;
                    float hedef = ust - taban + RR(-1.2f, 0.4f);
                    float olcek = Mathf.Max(0.5f, hedef / Mathf.Max(b.size.y, 0.1f));
                    go.transform.localScale = new Vector3(go.transform.localScale.x * RR(1.1f, 1.5f), go.transform.localScale.y * olcek, go.transform.localScale.z * RR(1.1f, 1.5f));
                    go.transform.position = new Vector3(p.x, taban - 0.3f, p.y);
                    go.name = "BazaltSutun";
                }
            }
            // Büyük bazalt kütleleri (engel)
            for (int i = 0; i < 16; i++)
            {
                var p = Rastgele(inner, 10f);
                var go = Koy(world, "LS_Bazalt_1", p, RR(1.6f, 2.4f), 9f, collider: true, yaw: RR(0f, 60f));
                if (go != null) go.name = "BazaltKutle";
            }
            // Kömürleşmiş koruluklar, dibinde kemik yığınları ve kor çatlakları
            int koru = 0;
            for (int deneme = 0; deneme < 1400 && koru < 90; deneme++)
            {
                var c = Daire(inner);
                if (!dolu.Bos(c, 14f) || !DekorKonur(c, 4f)) continue;
                int n = rng.Next(3, 6);
                for (int i = 0; i < n; i++) KomurAgac(world, c + Daire(6f), 1.6f);
                if (R01() < 0.5f) Koy(world, "Kemik_Yigini", c + Daire(5f), RR(0.8f, 1.2f), 1.2f);
                if (R01() < 0.4f) KorCatlak(world, c + Daire(6f), RR(0.8f, 1.2f), false);
                dolu.Ekle(c, 7f);
                koru++;
            }
            for (int i = 0; i < 160; i++) KomurAgac(world, Rastgele(inner, 3f), 3f);
            for (int i = 0; i < 90; i++) Bazalt(world, Rastgele(inner, 2.5f), R01() < 0.5f ? "LS_Bazalt_2" : "LS_Bazalt_3", RR(0.8f, 1.4f), true);
            for (int i = 0; i < 60; i++) Boya(Koy(world, Sec(Kayalar), Rastgele(inner, 2.5f), RR(0.5f, 1.3f), 2f, collider: true), Komur);
            for (int i = 0; i < 50; i++) Koy(world, "Kemik_Yigini", Rastgele(inner, 1.5f), RR(0.7f, 1.2f), 1.2f);
            int isikli = 0;
            for (int i = 0; i < 70; i++)
                if (KorCatlak(world, Rastgele(inner, 3f), RR(0.9f, 1.5f), isikli < 16)) isikli++;
            for (int i = 0; i < 10; i++)
            {
                var p = Rastgele(inner, 4f);
                var go = Koy(world, Sec(Dikenler), p, RR(0.6f, 0.9f), 3f, collider: true);
                if (go != null) go.name = "ObsidyenDiken";
            }
            LavNehirleri(world);
            // Uzakta yanardağ (oynanış alanının dışında, kuzeyde)
            var y = (GameObject)PrefabUtility.InstantiatePrefab(Model("LS_Yanardag"));
            y.transform.SetParent(world, false);
            YanardagYerlestir(y.transform);
        }

        /// <summary>
        /// Lav yüzeyi: arazinin yanma derinliğinde (Zemin.LavdaMi sınırı); görünen lav ile yakan bölge aynı yer olur.
        /// Kıyıda arazinin altında kalır.
        /// </summary>
        static float LavYuzeyi(float x, float z) => Zemin.Taban(x, z) - Zemin.Harita.dereDerinlik * 0.45f - 0.05f;

        static Material LavAkisMalzemesi()
        {
            string yol = $"{Data}/Materials/LavAkis.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
            if (m == null)
            {
                m = new Material(Resources.Load<Shader>("LavAkisi")) { name = "LavAkis" };
                AssetDatabase.CreateAsset(m, yol);
            }
            m.SetFloat("_Genislik", Zemin.Harita.dereGen / 8f);
            return m;
        }

        /// <summary>
        /// Yanardağ: kuzey kenarda, iki lav nehrinin doğduğu yerde, haritanın içine taşan büyük bir simge.
        /// (Eskiden 430 m uzaktaydı; aşağı bakan oyun kamerası, uzak kırpma ve sis yüzünden hiç görünmüyordu.)
        /// </summary>
        static void YanardagYerlestir(Transform y)
        {
            y.localScale = Vector3.one;
            y.rotation = Quaternion.identity;
            var b = new Bounds(); bool ilk = true;
            foreach (var r in y.GetComponentsInChildren<Renderer>())
                if (r is MeshRenderer) { if (ilk) { b = r.bounds; ilk = false; } else b.Encapsulate(r.bounds); }
            float olcek = 160f / Mathf.Max(1f, Mathf.Max(b.size.x, b.size.z));
            y.localScale = new Vector3(olcek, olcek * 1.5f, olcek);
            var p = new Vector2(15f, RunConfig.ArenaRadius + 30f);
            y.position = new Vector3(p.x, Zemin.Taban(p.x, p.y) - 3f, p.y);
            y.name = "Yanardag";
            foreach (var c in y.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            KutuCarpistirici(y.gameObject);
            if (y.GetComponent<EngelKaydi>() == null) y.gameObject.AddComponent<EngelKaydi>();
        }

        /// <summary>Açık sahnedeki Lav Sunağı'nın lav nehirlerini ve yanardağını yeniden kurar (bütün haritayı baştan kurmadan).</summary>
        public static string LavNehirleriniYenile()
        {
            var world = GameObject.Find(SahneKurucu.KokAdi(RegionId.LavSunagi));
            if (world == null)
            {
                foreach (var k in Object.FindObjectsByType<HaritaKoku>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (k.bolge == RegionId.LavSunagi) world = k.gameObject;
            }
            if (world == null) return "Lav Sunağı kökü bulunamadı (oyun sahnesi açık mı?)";
            var eski = Zemin.Harita;
            Zemin.Harita = HaritaVerisi.LavSunagi;
            try
            {
                int silinen = 0;
                for (int i = world.transform.childCount - 1; i >= 0; i--)
                {
                    var c = world.transform.GetChild(i);
                    if (c.name == "LavNehri") { Object.DestroyImmediate(c.gameObject); silinen++; }
                    else if (c.name == "Yanardag") YanardagYerlestir(c);
                }
                LavNehirleri(world.transform);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(world.scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(world.scene);
                AssetDatabase.SaveAssets();
                return $"lav nehirleri yenilendi (silinen {silinen}), yanardağ taşındı, sahne kaydedildi";
            }
            finally { Zemin.Harita = eski; }
        }

        /// <summary>Lav nehirleri: dere yatağını dolduran parlayan şerit (kıyıda arazinin altında kalır), aralıklı ışıklar.</summary>
        static void LavNehirleri(Transform world)
        {
            var H = Zemin.Harita;
            for (int d = 0; d < H.dereler.Length; d++)
            {
                var yol = H.dereler[d];
                var orta = new List<Vector2>();
                for (int i = 1; i < yol.Length; i++)
                {
                    float boy = Vector2.Distance(yol[i - 1], yol[i]);
                    int n = Mathf.CeilToInt(boy / 2f);
                    for (int k = i == 1 ? 0 : 1; k <= n; k++) orta.Add(Vector2.Lerp(yol[i - 1], yol[i], k / (float)n));
                }
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
                float yari = H.dereGen * 0.5f, u = 0f;
                const int En = 7;   // enine köşe sayısı: eğimli yerde lav her noktada yatağı izler (yoksa kıyı lavın üstüne çıkıyordu)
                for (int i = 0; i < orta.Count; i++)
                {
                    var t = (orta[Mathf.Min(i + 1, orta.Count - 1)] - orta[Mathf.Max(i - 1, 0)]).normalized;
                    var n = new Vector2(-t.y, t.x);
                    if (i > 0) u += Vector2.Distance(orta[i - 1], orta[i]);
                    for (int k = 0; k < En; k++)
                    {
                        float f = k / (float)(En - 1);
                        var q = orta[i] + n * Mathf.Lerp(-yari, yari, f);
                        v.Add(new Vector3(q.x, LavYuzeyi(q.x, q.y), q.y));
                        uv.Add(new Vector2(f * H.dereGen / 8f, u / 8f));
                    }
                    if (i > 0)
                    {
                        int o = (i - 1) * En;
                        for (int k = 0; k < En - 1; k++)
                            tri.AddRange(new[] { o + k, o + k + 1, o + En + k, o + k + 1, o + En + k + 1, o + En + k });   // üstten bakınca saat yönü (ön yüz yukarı)
                    }
                }
                var mesh = new Mesh { name = $"LavNehri_{d}" };
                mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                string path = $"{Data}/Meshes/LavNehri_{d}.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                var go = new GameObject("LavNehri");
                go.transform.SetParent(world, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = LavAkisMalzemesi();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                // Işıklar: yaklaşık 70 m'de bir, oynanış alanında
                float son = -1e9f; float yol2 = 0f;
                for (int i = 0; i < orta.Count; i++)
                {
                    if (i > 0) yol2 += Vector2.Distance(orta[i - 1], orta[i]);
                    if (yol2 - son < 70f || orta[i].magnitude > RunConfig.ArenaRadius - 10f) continue;
                    son = yol2;
                    var l = new GameObject("Isik").transform;
                    l.SetParent(go.transform, false);
                    l.position = new Vector3(orta[i].x, Zemin.Taban(orta[i].x, orta[i].y) + 1.5f, orta[i].y);
                    Isik(l, Vector3.zero, LavIsigi, 22f, 2.4f, true);
                }
            }
        }
    }
}
