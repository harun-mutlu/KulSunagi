using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>
    /// Sürü düşmanlarının animasyonunu dokuya pişirir (play modunda çalışır: Animator orada doğru poz verir).
    /// Her tür için birleştirilmiş mesh + VatLit malzemeleri + konum/normal/teğet dokuları üretir,
    /// Data/Meshes/Vat_&lt;prefab&gt;.asset olarak kaydeder ve prefabın Enemy.vat alanına atar.
    /// </summary>
    public static class VatPisirici
    {
        const float Fps = 15f;
        /// <summary>Ölen sürü düşmanı en geç ~2,6 sn'de kaldırılıyor; ölüm klibinin ötesi pişirilmez.</summary>
        const float OlumSiniri = 2.7f;
        const string Klasor = "Assets/_Game/Data/Meshes";
        static readonly string[] Durumlar = { "Kos", "Saldiri", "Olum", "Dogus" };

        public static string Pisir() => PisirHepsi(null);

        public static string PisirTek(string ad) => PisirHepsi(ad);

        /// <summary>VatLit derleme hataları/uyarıları.</summary>
        public static string ShaderDurum()
        {
            var sh = Shader.Find("KulSunagi/VatLit");
            if (sh == null) return "VatLit bulunamadı";
            var msgs = ShaderUtil.GetShaderMessages(sh);
            if (msgs.Length == 0) return $"VatLit temiz, desteklenir={sh.isSupported}, geçiş={sh.passCount}";
            return string.Join("\n", msgs.Take(12).Select(m => $"{m.severity} {m.message} ({m.file}:{m.line}) {m.platform}"));
        }

        /// <summary>Tüm prefablardan VAT atamasını kaldırır (Animator yoluna geri dönüş).</summary>
        public static string Kaldir()
        {
            int n = 0;
            foreach (var go in Prefablar())
            {
                var so = new SerializedObject(go.GetComponent<Enemy>());
                var p = so.FindProperty("vat");
                if (p.objectReferenceValue == null) continue;
                p.objectReferenceValue = null;
                so.ApplyModifiedPropertiesWithoutUndo();
                n++;
            }
            AssetDatabase.SaveAssets();
            return $"{n} prefabdan kaldırıldı";
        }

        static IEnumerable<GameObject> Prefablar()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Data/Prefabs" }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (go != null && go.GetComponent<Enemy>() != null) yield return go;
            }
        }

        static string PisirHepsi(string tek)
        {
            if (!Application.isPlaying) return "play modunda çalıştır";
            var shader = Resources.Load<Shader>("VatLit") ?? Shader.Find("KulSunagi/VatLit");
            if (shader == null) return "VatLit gölgelendiricisi yok";
            var sb = new StringBuilder();
            Enemy.VatDevreDisi = true;
            try
            {
                foreach (var prefab in Prefablar())
                {
                    if (tek != null && prefab.name != tek) continue;
                    var e = prefab.GetComponent<Enemy>();
                    if (EnemyRules.IsBoss(e.kind)) continue;
                    var an = prefab.GetComponentInChildren<Animator>(true);
                    if (an == null || !(an.runtimeAnimatorController is AnimatorController)) continue;
                    if (Enemy.VatKokuBul(prefab) == null) { sb.Append($"{prefab.name}: kodla bükülüyor, atlandı\n"); continue; }
                    try { sb.Append(Tur(prefab, shader)).Append('\n'); }
                    catch (System.Exception ex) { sb.Append($"{prefab.name}: HATA {ex.Message}\n"); }
                }
            }
            finally { Enemy.VatDevreDisi = false; }
            AssetDatabase.SaveAssets();
            return sb.ToString();
        }

        struct Kaynak
        {
            public Renderer r;
            public Mesh mesh;
            public bool skinned;
            public int bas;
            public bool olcekli; // BakeMesh çıktısı ölçeği içeriyor mu
        }

        static string Tur(GameObject prefab, Shader shader)
        {
            var inst = Object.Instantiate(prefab, new Vector3(0f, -500f, 0f), Quaternion.identity);
            try
            {
                var anim = inst.GetComponentInChildren<Animator>(true);
                anim.enabled = true;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var kok = Enemy.VatKokuBul(inst);
                var ac = (AnimatorController)anim.runtimeAnimatorController;
                var layer = ac.layers[0].stateMachine;

                // Kaynak rendererlar
                var kaynaklar = new List<Kaynak>();
                int kose = 0;
                foreach (var r in inst.GetComponentsInChildren<Renderer>(false))
                {
                    Mesh m = r is SkinnedMeshRenderer s ? s.sharedMesh : r is MeshRenderer ? r.GetComponent<MeshFilter>()?.sharedMesh : null;
                    if (m == null) continue;
                    kaynaklar.Add(new Kaynak { r = r, mesh = m, skinned = r is SkinnedMeshRenderer, bas = kose });
                    kose += m.vertexCount;
                }
                if (kaynaklar.Count == 0) return $"{prefab.name}: renderer yok";

                // Klipler ve kare listesi
                var klipler = new VatKlip[4];
                var ornekler = new List<(int hash, float normT)>();
                for (int i = 0; i < Durumlar.Length; i++)
                {
                    var st = layer.states.Select(c => c.state).FirstOrDefault(s => s.name == Durumlar[i]);
                    var clip = st?.motion as AnimationClip;
                    if (clip == null) continue;
                    float spd = Mathf.Abs(st.speed) < 0.01f ? 1f : Mathf.Abs(st.speed);
                    bool dongu = i == VatVeri.Kos;
                    float sure = clip.length / spd;
                    float kesim = 1f; // tek seferlik klibin pişirilen kısmı (normalize)
                    if (i == VatVeri.Olum && sure > OlumSiniri) { kesim = OlumSiniri / sure; sure = OlumSiniri; }
                    int n = dongu ? Mathf.Max(2, Mathf.RoundToInt(sure * Fps)) : Mathf.Max(2, Mathf.CeilToInt(sure * Fps) + 1);
                    float cikis = -1f;
                    if (i == VatVeri.Saldiri || i == VatVeri.Dogus)
                    {
                        var tr = st.transitions.FirstOrDefault(t => t.destinationState != null && t.destinationState.name == "Kos");
                        cikis = tr != null && tr.hasExitTime ? Mathf.Clamp(tr.exitTime, 0.1f, 1f) : 0.95f;
                    }
                    klipler[i] = new VatKlip { bas = ornekler.Count, kare = n, sure = sure, dongu = dongu, cikis = cikis };
                    int hash = Animator.StringToHash(Durumlar[i]);
                    for (int f = 0; f < n; f++)
                        ornekler.Add((hash, dongu ? f / (float)n : Mathf.Min(0.999f, kesim * f / (float)(n - 1))));
                }
                if (!klipler[VatVeri.Kos].Var) return $"{prefab.name}: Kos durumu yok";

                int F = ornekler.Count;
                var yer = VatKurallari.Yerlesim(kose);
                int W = yer.x, rows = yer.y, H = F * rows;
                if (H > 16384) return $"{prefab.name}: doku çok uzun ({H})";

                bool normalMap = kaynaklar.Any(k => k.r.sharedMaterials.Any(m => m && m.IsKeywordEnabled("_NORMALMAP")));
                var pos = new Color[W * H];
                var nrm = new Color32[W * H];
                var tan = normalMap ? new Color32[W * H] : null;
                var tmp = new Mesh();
                var vs = new List<Vector3>(); var ns = new List<Vector3>(); var ts = new List<Vector4>();
                Vector3[] ilkPoz = new Vector3[kose], ilkNrm = new Vector3[kose];
                Vector4[] ilkTan = new Vector4[kose];
                var bmin = Vector3.one * float.MaxValue; var bmax = Vector3.one * float.MinValue;

                for (int f = 0; f < F; f++)
                {
                    anim.Play(ornekler[f].hash, 0, ornekler[f].normT);
                    anim.Update(0f);
                    var w2k = kok.worldToLocalMatrix;
                    for (int ki = 0; ki < kaynaklar.Count; ki++)
                    {
                        var k = kaynaklar[ki];
                        Matrix4x4 M;
                        if (k.skinned)
                        {
                            var smr = (SkinnedMeshRenderer)k.r;
                            smr.BakeMesh(tmp, false);
                            if (f == 0) { k.olcekli = OlcekliMi(smr, tmp); kaynaklar[ki] = k; }
                            var t = smr.transform;
                            M = w2k * (k.olcekli ? Matrix4x4.TRS(t.position, t.rotation, Vector3.one) : t.localToWorldMatrix);
                            tmp.GetVertices(vs); tmp.GetNormals(ns); tmp.GetTangents(ts);
                        }
                        else
                        {
                            M = w2k * k.r.transform.localToWorldMatrix;
                            k.mesh.GetVertices(vs); k.mesh.GetNormals(ns); k.mesh.GetTangents(ts);
                        }
                        var MN = M.inverse.transpose;
                        float sgn = M.determinant < 0f ? -1f : 1f;
                        for (int v = 0; v < vs.Count; v++)
                        {
                            int vid = k.bas + v;
                            var p = M.MultiplyPoint3x4(vs[v]);
                            var n = v < ns.Count ? MN.MultiplyVector(ns[v]).normalized : Vector3.up;
                            var tg = v < ts.Count ? ts[v] : new Vector4(1, 0, 0, 1);
                            var t3 = M.MultiplyVector(new Vector3(tg.x, tg.y, tg.z)).normalized;
                            float tw = (tg.w < 0f ? -1f : 1f) * sgn;
                            var tx = VatKurallari.Texel(vid, f, W, rows);
                            int idx = tx.y * W + tx.x;
                            pos[idx] = new Color(p.x, p.y, p.z, 1f);
                            nrm[idx] = Kodla(n, 1f);
                            if (tan != null) tan[idx] = Kodla(t3, tw);
                            bmin = Vector3.Min(bmin, p); bmax = Vector3.Max(bmax, p);
                            if (f == 0) { ilkPoz[vid] = p; ilkNrm[vid] = n; ilkTan[vid] = new Vector4(t3.x, t3.y, t3.z, tw); }
                        }
                    }
                }
                Object.DestroyImmediate(tmp);

                // Birleştirilmiş mesh: alt meshler malzemeye göre gruplanır
                var mesh = new Mesh { name = "Vat_" + prefab.name, indexFormat = kose > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.SetVertices(ilkPoz); mesh.SetNormals(ilkNrm); mesh.SetTangents(ilkTan);
                var uv = new Vector2[kose];
                var gruplar = new List<(Material mat, List<int> idx)>();
                var uvTmp = new List<Vector2>();
                foreach (var k in kaynaklar)
                {
                    k.mesh.GetUVs(0, uvTmp);
                    for (int v = 0; v < uvTmp.Count; v++) uv[k.bas + v] = uvTmp[v];
                    var mats = k.r.sharedMaterials;
                    for (int s = 0; s < k.mesh.subMeshCount; s++)
                    {
                        var mat = mats[Mathf.Min(s, mats.Length - 1)];
                        int g = gruplar.FindIndex(x => x.mat == mat);
                        if (g < 0) { gruplar.Add((mat, new List<int>())); g = gruplar.Count - 1; }
                        var list = gruplar[g].idx;
                        foreach (var i in k.mesh.GetTriangles(s)) list.Add(i + k.bas);
                    }
                }
                mesh.SetUVs(0, uv);
                mesh.subMeshCount = gruplar.Count;
                for (int g = 0; g < gruplar.Count; g++) mesh.SetTriangles(gruplar[g].idx, g, false);
                var merkez = (bmin + bmax) * 0.5f;
                mesh.bounds = new Bounds(merkez, bmax - bmin);

                // LOD: köşe sırası korunmalı (doku köşe numarasıyla okunuyor)
                int lod = 1;
                try
                {
                    MeshLodUtility.GenerateMeshLods(mesh, 4);
                    var after = mesh.vertices;
                    bool ayni = after.Length == kose;
                    for (int v = 0; ayni && v < kose; v += 97) ayni = (after[v] - ilkPoz[v]).sqrMagnitude < 1e-8f;
                    if (ayni) lod = mesh.lodCount;
                    else return $"{prefab.name}: LOD köşe sırasını bozdu";
                }
                catch (System.Exception ex) { Debug.LogWarning($"VAT LOD {prefab.name}: {ex.Message}"); }
                mesh.bounds = new Bounds(merkez, bmax - bmin);

                string kokYol = $"{Klasor}/Vat_{prefab.name}";
                var posTex = DokuYaz(kokYol + "_Poz.exr", W, H, t => { t.SetPixels(pos); }, TextureFormat.RGBAHalf);
                var nrmTex = DokuYaz(kokYol + "_Nrm.png", W, H, t => { t.SetPixels32(nrm); }, TextureFormat.RGBA32);
                Texture2D tanTex = tan != null ? DokuYaz(kokYol + "_Teg.png", W, H, t => { t.SetPixels32(tan); }, TextureFormat.RGBA32) : null;

                var mats2 = new Material[gruplar.Count];
                for (int g = 0; g < gruplar.Count; g++)
                {
                    var src = gruplar[g].mat;
                    var m = src != null ? new Material(src) : new Material(shader);
                    int queue = src != null ? src.renderQueue : -1;
                    m.shader = shader;
                    m.renderQueue = queue;
                    m.name = "Vat_" + (src != null ? src.name : "malzeme");
                    m.enableInstancing = true;
                    m.SetTexture("_VatPos", posTex);
                    m.SetTexture("_VatNrm", nrmTex);
                    if (tanTex != null) m.SetTexture("_VatTan", tanTex);
                    m.SetVector("_VatInfo", new Vector4(W, rows, 0f, 0f));
                    mats2[g] = m;
                }

                var veri = ScriptableObject.CreateInstance<VatVeri>();
                veri.mesh = mesh;
                veri.malzemeler = mats2;
                veri.klipler = klipler;
                veri.merkez = merkez;
                veri.yaricap = (bmax - bmin).magnitude * 0.5f;

                string path = $"{Klasor}/Vat_{prefab.name}.asset";
                if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(veri, path);
                AssetDatabase.AddObjectToAsset(mesh, veri);
                foreach (var m in mats2) AssetDatabase.AddObjectToAsset(m, veri);
                AssetDatabase.SaveAssets();

                var so = new SerializedObject(prefab.GetComponent<Enemy>());
                so.FindProperty("vat").objectReferenceValue = veri;
                so.ApplyModifiedPropertiesWithoutUndo();

                string kl = string.Join(" ", Enumerable.Range(0, 4).Where(i => klipler[i].Var).Select(i => $"{Durumlar[i]}:{klipler[i].kare}k/{klipler[i].sure:0.00}s"));
                string olc = string.Join("", kaynaklar.Where(k => k.skinned).Select(k => k.olcekli ? "Ö" : "y"));
                return $"{prefab.name}: {kose} köşe, {F} kare, doku {W}x{H}, {gruplar.Count} malzeme, LOD {lod}, normal={normalMap}, ölçek[{olc}] | {kl}";
            }
            finally { Object.DestroyImmediate(inst); }
        }

        /// <summary>
        /// BakeMesh çıktısının SMR ölçeğini içerip içermediğini bulur: bir köşeyi kemik ağırlıklarıyla elle
        /// deriye bağlar, iki yorumdan hangisi o dünya konumunu verirse onu seçer.
        /// </summary>
        static bool OlcekliMi(SkinnedMeshRenderer smr, Mesh baked)
        {
            var t = smr.transform;
            if (Mathf.Abs(t.lossyScale.x - 1f) < 0.001f) return false;
            var src = smr.sharedMesh;
            var bones = smr.bones;
            var bind = src.bindposes;
            var bw = src.boneWeights;
            var sv = src.vertices;
            var bv = baked.vertices;
            float dA = 0f, dB = 0f;
            var mA = Matrix4x4.TRS(t.position, t.rotation, Vector3.one);
            var mB = t.localToWorldMatrix;
            int adim = Mathf.Max(1, sv.Length / 16), say = 0;
            for (int v = 0; v < sv.Length && v < bw.Length; v += adim)
            {
                var w = bw[v];
                Vector3 p = Vector3.zero;
                float top = 0f;
                void Ekle(int b, float a)
                {
                    if (a <= 0f || b >= bones.Length || bones[b] == null) return;
                    p += (bones[b].localToWorldMatrix * bind[b]).MultiplyPoint3x4(sv[v]) * a;
                    top += a;
                }
                Ekle(w.boneIndex0, w.weight0); Ekle(w.boneIndex1, w.weight1); Ekle(w.boneIndex2, w.weight2); Ekle(w.boneIndex3, w.weight3);
                if (top <= 0f) continue;
                p /= top;
                dA += (mA.MultiplyPoint3x4(bv[v]) - p).sqrMagnitude;
                dB += (mB.MultiplyPoint3x4(bv[v]) - p).sqrMagnitude;
                say++;
            }
            return say > 0 && dA < dB;
        }

        /// <summary>
        /// Dokuyu sıkıştırılmış dosya olarak yazar (EXR yarım duyarlık / PNG) ve kayıpsız, nokta süzgeçli,
        /// mipsiz, doğrusal olarak içe aktarır. Metin (YAML) alt varlık olsaydı dosyalar yüz MB'larca olurdu.
        /// </summary>
        static Texture2D DokuYaz(string yol, int w, int h, System.Action<Texture2D> doldur, TextureFormat fmt)
        {
            var t = new Texture2D(w, h, fmt, false, true);
            doldur(t);
            t.Apply(false, false);
            byte[] bytes = fmt == TextureFormat.RGBAHalf ? t.EncodeToEXR(Texture2D.EXRFlags.CompressZIP) : t.EncodeToPNG();
            Object.DestroyImmediate(t);
            System.IO.File.WriteAllBytes(yol, bytes);
            AssetDatabase.ImportAsset(yol, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(yol);
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = false;
            imp.mipmapEnabled = false;
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency = false;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.filterMode = FilterMode.Point;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = 16384;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            var ps = imp.GetPlatformTextureSettings("Standalone");
            ps.overridden = true;
            ps.format = fmt == TextureFormat.RGBAHalf ? TextureImporterFormat.RGBAHalf : TextureImporterFormat.RGBA32;
            ps.textureCompression = TextureImporterCompression.Uncompressed;
            ps.maxTextureSize = 16384;
            imp.SetPlatformTextureSettings(ps);
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
        }

        static Color32 Kodla(Vector3 v, float w) => new Color32(
            (byte)Mathf.Clamp(Mathf.RoundToInt((v.x * 0.5f + 0.5f) * 255f), 0, 255),
            (byte)Mathf.Clamp(Mathf.RoundToInt((v.y * 0.5f + 0.5f) * 255f), 0, 255),
            (byte)Mathf.Clamp(Mathf.RoundToInt((v.z * 0.5f + 0.5f) * 255f), 0, 255),
            (byte)(w > 0f ? 255 : 0));
    }
}
