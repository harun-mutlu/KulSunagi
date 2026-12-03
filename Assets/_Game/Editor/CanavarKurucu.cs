using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace KulSunagi.Editor
{
    /// <summary>İndirilip Blender'da hazırlanan animasyonlu canavarları (Art/Monsters/*.fbx) oyun prefabına çevirir.</summary>
    public static partial class SahneKurucu
    {
        const string Monsters = Root + "/Art/Monsters";

        /// <summary>FBX take adları "Nesne|walk" biçiminde olabilir; "walk" ile eşleştir (büyük/küçük harf duyarsız).</summary>
        static bool KlipAdiUyar(string clipName, string wanted)
        {
            if (string.Equals(clipName, wanted, System.StringComparison.OrdinalIgnoreCase)) return true;
            int bar = clipName.LastIndexOf('|');
            return bar >= 0 && string.Equals(clipName.Substring(bar + 1), wanted, System.StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>FBX'i Generic iskeletle içe aktarır, gömülü malzemeleri dışarı çıkarıp vuruş parlaması için emisyonu açar.</summary>
        static void CanavarAyarla(string fbx, string[] loops, bool generic = true, string texRoot = null, int texSize = 0)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
            if (generic)
            {
                imp.animationType = ModelImporterAnimationType.Generic;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            }
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
            imp.SaveAndReimport();

            if (generic)
            {
                var clips = imp.defaultClipAnimations;
                foreach (var c in clips) c.loopTime = loops.Any(l => KlipAdiUyar(c.name, l));
                imp.clipAnimations = clips;
            }

            // Gömülü malzemeleri düzenlenebilir dosyalara çıkar
            var dir = $"{Data}/Materials/Canavar";
            Directory.CreateDirectory(dir);
            string baseName = Path.GetFileNameWithoutExtension(fbx);
            foreach (var mat in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Material>().ToArray())
            {
                var path = $"{dir}/{baseName}_{mat.name.Replace('|', '_').Replace(':', '_')}.mat";
                if (!File.Exists(path)) AssetDatabase.ExtractAsset(mat, path);
                var ext = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (ext != null) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mat.name), ext);
            }
            imp.SaveAndReimport();

            // Dokular: GLB'den çıkarılan dosyalar (Art/Monsters/Dokular/<Model>/malzemeler.tsv)
            var texDir = $"{texRoot ?? Monsters + "/Dokular"}/{baseName}";
            var rows = File.Exists(texDir + "/malzemeler.tsv")
                ? File.ReadAllLines(texDir + "/malzemeler.tsv").Select(l => l.Split('\t')).Where(c => c.Length >= 10).ToArray()
                : new string[0][];
            int maxSize = texSize > 0 ? texSize : baseName == "RuhAyisi" || baseName == "KulEjderhasi" ? 2048 : 1024;

            foreach (var mat in Directory.GetFiles(dir, baseName + "_*.mat").Select(p => AssetDatabase.LoadAssetAtPath<Material>(p.Replace('\\', '/'))))
            {
                if (mat == null) continue;
                mat.shader = Shader.Find("Universal Render Pipeline/Lit");
                var row = rows.FirstOrDefault(r => Normalize(r[0]) == Normalize(mat.name.Substring(baseName.Length + 1)) || Normalize(r[0]) == Normalize(mat.name));
                if (row != null) MalzemeyiDoldur(mat, row, texDir, maxSize);
                else
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", Color.black);
                }
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
            }
        }

        static string Normalize(string s) => new string(s.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();

        static Color ParseColor(string csv)
        {
            var v = csv.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            return new Color(v[0], v[1], v[2], v.Length > 3 ? v[3] : 1f);
        }

        /// <summary>glTF malzeme satırını URP Lit malzemesine çevirir.</summary>
        static void MalzemeyiDoldur(Material mat, string[] r, string texDir, int maxSize)
        {
            Texture2D Doku(string file, bool normal = false, bool linear = false)
            {
                if (file == "-") return null;
                var path = $"{texDir}/{file}";
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                if (imp == null) return null;
                imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                imp.sRGBTexture = !linear && !normal;
                imp.maxTextureSize = maxSize;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }

            var baseColor = ParseColor(r[5]);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetTexture("_BaseMap", Doku(r[1]));

            var normalTex = Doku(r[2], normal: true);
            mat.SetTexture("_BumpMap", normalTex);
            if (normalTex) mat.EnableKeyword("_NORMALMAP"); else mat.DisableKeyword("_NORMALMAP");

            // Metal/pürüzlülük: glTF (G=pürüzlülük, B=metal) -> URP (R=metal, A=pürüzsüzlük)
            var metal = MetalDokusu(texDir, r[4], maxSize);
            mat.SetTexture("_MetallicGlossMap", metal);
            if (metal) { mat.EnableKeyword("_METALLICSPECGLOSSMAP"); mat.SetFloat("_Smoothness", 1f); mat.SetFloat("_Metallic", 1f); }
            else { mat.DisableKeyword("_METALLICSPECGLOSSMAP"); mat.SetFloat("_Smoothness", 0.35f); mat.SetFloat("_Metallic", 0f); }

            // Emisyon: sadece gerçekten varsa; yoksa siyah (vuruş parlaması için anahtar açık kalır)
            var emisColor = ParseColor(r[8] + ",1");
            var emisTex = Doku(r[3]);
            mat.EnableKeyword("_EMISSION");
            bool hasEmission = emisTex != null && emisColor.maxColorComponent > 0.01f;
            mat.SetTexture("_EmissionMap", hasEmission ? emisTex : null);
            // Tam siyah verilince Unity emisyon anahtarını kapatıyor; vuruş parlaması için çok küçük bir değer bırak.
            mat.SetColor("_EmissionColor", hasEmission ? emisColor : new Color(0.003f, 0.003f, 0.003f));

            // Saydamlık: tamamen saydam küçük parçalar (kanat) şeffaf, gövdeler alfa kesmeli
            string alpha = r[6];
            bool textured = r[1] != "-";
            if (alpha == "BLEND" && !textured)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                mat.SetFloat("_Surface", 0f);
                mat.SetFloat("_ZWrite", 1f);
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = -1;
                bool clip = alpha == "MASK" || alpha == "BLEND";
                mat.SetFloat("_AlphaClip", clip ? 1f : 0f);
                mat.SetFloat("_Cutoff", clip ? float.Parse(r[7], System.Globalization.CultureInfo.InvariantCulture) : 0.5f);
                if (clip) mat.EnableKeyword("_ALPHATEST_ON"); else mat.DisableKeyword("_ALPHATEST_ON");
            }
            bool doubleSided = r[9] == "True";
            mat.SetFloat("_Cull", doubleSided ? 0f : 2f);
        }

        static Texture2D MetalDokusu(string texDir, string mrFile, int maxSize)
        {
            if (mrFile == "-") return null;
            var outPath = $"{texDir}/{Path.GetFileNameWithoutExtension(mrFile)}_urp.png";
            if (!File.Exists(outPath))
            {
                var src = new Texture2D(2, 2);
                src.LoadImage(File.ReadAllBytes($"{texDir}/{mrFile}"));
                int w = src.width, h = src.height, step = Mathf.Max(1, Mathf.Max(w, h) / maxSize);
                int ow = w / step, oh = h / step;
                var dst = new Texture2D(ow, oh, TextureFormat.RGBA32, false);
                var px = src.GetPixels32();
                var outPx = new Color32[ow * oh];
                for (int y = 0; y < oh; y++)
                    for (int x = 0; x < ow; x++)
                    {
                        var c = px[(y * step) * w + x * step];
                        outPx[y * ow + x] = new Color32(c.b, c.b, c.b, (byte)(255 - c.g));
                    }
                dst.SetPixels32(outPx);
                File.WriteAllBytes(outPath, dst.EncodeToPNG());
                Object.DestroyImmediate(src);
                Object.DestroyImmediate(dst);
                AssetDatabase.ImportAsset(outPath);
            }
            var imp = (TextureImporter)AssetImporter.GetAtPath(outPath);
            imp.sRGBTexture = false;
            imp.maxTextureSize = maxSize;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        /// <summary>
        /// Koşu klibi hız çarpanı: klibin doğal adım hızı oyundaki hızdan çok düşükse hayvan kayıyor görünür (DusmanOlcum.AdimHizi).
        /// Ruh Ayısı: yürüyüş ~0,7 m/sn, oyunda 2,7 m/sn.
        /// </summary>
        static readonly System.Collections.Generic.Dictionary<string, float> KosHizi = new System.Collections.Generic.Dictionary<string, float>
        {
            { "Canavar_RuhAyisi", 3.6f },
        };

        /// <summary>Sahneyi kurmadan mevcut canavar animatörlerine KosHizi'ni uygular.</summary>
        public static string KosHiziniUygula()
        {
            var r = new System.Collections.Generic.List<string>();
            foreach (var kv in KosHizi)
            {
                var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>($"{Data}/Animators/{kv.Key}.controller");
                if (ac == null) { r.Add(kv.Key + " yok"); continue; }
                var st = ac.layers[0].stateMachine.states.First(x => x.state.name == "Kos").state;
                st.speed = kv.Value;
                EditorUtility.SetDirty(ac);
                r.Add($"{kv.Key} x{kv.Value}");
            }
            AssetDatabase.SaveAssets();
            return string.Join(", ", r);
        }

        static AnimatorController CanavarAnimatoru(string name, string fbx, string run, string attack, string death)
        {
            var ac = YeniAnimator(name);
            ac.AddParameter("Die", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Spawn", AnimatorControllerParameterType.Trigger);
            var sm = ac.layers[0].stateMachine;
            var runState = sm.AddState("Kos");
            runState.motion = Klip(fbx, run);
            if (KosHizi.TryGetValue(name, out var hz)) runState.speed = hz;
            sm.defaultState = runState;
            if (attack != null)
            {
                var a = sm.AddState("Saldiri");
                a.motion = Klip(fbx, attack);
                var t = sm.AddAnyStateTransition(a); t.hasExitTime = false; t.duration = 0.1f; t.canTransitionToSelf = false; t.AddCondition(AnimatorConditionMode.If, 0, "Attack");
                t = a.AddTransition(runState); t.hasExitTime = true; t.exitTime = 0.9f; t.duration = 0.15f;
            }
            if (death != null)
            {
                var d = sm.AddState("Olum");
                d.motion = Klip(fbx, death);
                var t = sm.AddAnyStateTransition(d); t.hasExitTime = false; t.duration = 0.08f; t.canTransitionToSelf = false; t.AddCondition(AnimatorConditionMode.If, 0, "Die");
            }
            EditorUtility.SetDirty(ac);
            return ac;
        }

        /// <summary>
        /// Canavar prefabı: kök (Enemy) → [uçanlar için "Ucus" pivotu] → model. Model, en büyük boyutu
        /// <paramref name="size"/> metre olacak şekilde ölçeklenir ve tabanı yere oturtulur.
        /// </summary>
        internal static GameObject CanavarPrefabi(string fbxName, float size, EnemyKind kind, string run, string attack, string death, string[] loops,
                                         bool flying = false, float yaw = 0f, string prefabName = null)
        {
            var fbx = $"{Monsters}/{fbxName}.fbx";
            CanavarAyarla(fbx, loops);
            var ac = CanavarAnimatoru("Canavar_" + fbxName, fbx, run, attack, death);

            var root = new GameObject(prefabName ?? fbxName);
            var enemy = root.AddComponent<Enemy>();
            enemy.kind = kind;
            enemy.hasDeathAnim = death != null || flying;

            Transform parent = root.transform;
            if (flying)
            {
                parent = new GameObject("Ucus").transform;
                parent.SetParent(root.transform, false);
            }

            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.SetParent(parent, false);
            model.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            // Boyutu normalleştir ve yere oturt
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            float max = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (max > 0.0001f) model.transform.localScale *= size / max;
            b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            model.transform.localPosition += new Vector3(-b.center.x, -b.min.y, -b.center.z);

            foreach (var r in renderers)
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
            }

            var anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.avatar = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault();
            anim.runtimeAnimatorController = ac;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullCompletely;

            if (flying)
            {
                var pa = root.AddComponent<ProceduralAnim>();
                pa.mode = ProceduralAnim.Mode.Bat;
                pa.body = parent;
                pa.flyHeight = 1.3f;
            }

            AssetDatabase.SaveAssets();
            var path = $"{Data}/Prefabs/{root.name}.prefab";
            AssetDatabase.DeleteAsset(path);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
