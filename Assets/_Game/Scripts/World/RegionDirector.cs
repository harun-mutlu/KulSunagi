using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace KulSunagi
{
    /// <summary>
    /// Bölgeleri yönetir: ara boss (sonsuzda her boss) ölünce portal açar, oyuncu portala girince beyaz bir geçişle
    /// sıradaki bölgeye geçer. Bölgenin ışık/renk düzenini, hava parçacıklarını ve Lav Sunağı'nın patlamalarını uygular.
    /// Arena aynıdır; düzen sahne nesnelerinin kopya malzemeleriyle değişir (varlık dosyalarına dokunulmaz).
    /// </summary>
    public sealed class RegionDirector : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        const float PortalEnterRadius = 1.9f;
        const float LavaRadius = 2.4f;
        public const float LavaWarn = UyariKurallari.EnAz + 0.2f;
        /// <summary>Patlamanın oyuncunun önüne düştüğü mesafe: koşarak içinden geçip çıkabilmeli, önüne dikilmemeli.</summary>
        public const float LavaLeadMin = 7f, LavaLeadMax = 10f;

        public static RegionDirector Instance { get; private set; }

        public RegionId Current { get; private set; }
        public int PortalsTaken { get; private set; }
        public bool PortalOpen => portal != null;
        public Vector3 PortalPosition => portal != null ? portal.position : Vector3.zero;
        public RegionId NextRegion => RegionInfo.At(Mode, PortalsTaken + 1);
        public bool Transitioning { get; private set; }

        public event Action<RegionId> RegionChanged;
        public event Action PortalOpened;

        static RunMode Mode => RunManager.Instance != null ? RunManager.Instance.Mode : RunMode.Bolum;

        Light sun, fill;
        Color paletteFilter = Color.white, paletteSun = Color.white;
        float lastBlood = -1f;
        Camera cam;
        Material groundMat;
        Color groundBase;
        TerrainLayer[] groundLayers;
        Color[] groundLayerBase;
        readonly List<(Material mat, Color baseColor)> propMats = new List<(Material, Color)>();
        readonly List<(Material mat, Color baseColor)> grassMats = new List<(Material, Color)>();
        ColorAdjustments adjust;
        WhiteBalance balance;
        Bloom bloom;
        ShadowsMidtonesHighlights tones;
        DepthOfField dof;
        ParticleSystem weather;
        YerSisi groundMist;

        Transform portal, portalRing, portalCore;
        Light portalLight;
        float portalAge, portalPulse;
        MaterialPropertyBlock mpb;

        float lavaTimer = 3f;
        readonly List<(Vector3 pos, float t)> eruptions = new List<(Vector3, float)>();
        readonly List<Enemy> hits = new List<Enemy>();

        CanvasGroup overlayGroup;
        Image whiteout;
        Text titleText, subText, tagText;

        void Awake()
        {
            Instance = this;
            mpb = new MaterialPropertyBlock();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            sun = RenderSettings.sun;
            var fillGo = GameObject.Find("DolguIsigi");
            fill = fillGo ? fillGo.GetComponent<Light>() : null;
            cam = Camera.main;
            HaritaKoku.Etkinlestir(RegionId.KulluOrman);
            CloneWorldMaterials();
            BuildVolume();
            groundMist = new GameObject("YerSisi").AddComponent<YerSisi>();
            groundMist.transform.SetParent(transform, false);
            BuildWeather();
            BuildOverlay();
            ApplyPalette(RegionInfo.Palette(RegionId.KulluOrman));
            SetWeather(RegionId.KulluOrman);
            var boss = BossDirector.Instance;
            if (boss != null) boss.BossDefeated += () => { if (RegionInfo.OpensPortal(Mode, PortalsTaken, true)) OpenPortalNear(boss.LastDeathPosition); };
        }

        // ---------- Kurulum ----------

        /// <summary>Her haritanın arazi verisini ve katmanlarını bu oturum için kopyalar (varlık dosyaları değişmez); bölge tonu katmanlara uygulanır.</summary>
        void CloneTerrain(Terrain t, List<TerrainLayer> layers, List<Color> bases)
        {
            if (t == null || t.terrainData == null) return;
            var data = Instantiate(t.terrainData);
            var src = data.terrainLayers;
            var own = new TerrainLayer[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                var s = src[i];
                own[i] = new TerrainLayer
                {
                    diffuseTexture = s.diffuseTexture, normalMapTexture = s.normalMapTexture, maskMapTexture = s.maskMapTexture,
                    tileSize = s.tileSize, tileOffset = s.tileOffset, normalScale = s.normalScale, metallic = s.metallic, smoothness = s.smoothness,
                    specular = s.specular, diffuseRemapMin = s.diffuseRemapMin, diffuseRemapMax = s.diffuseRemapMax,
                    maskMapRemapMin = s.maskMapRemapMin, maskMapRemapMax = s.maskMapRemapMax,
                };
                var m = s.diffuseRemapMax;
                layers.Add(own[i]);
                bases.Add(new Color(m.x, m.y, m.z));
            }
            data.terrainLayers = own;
            t.terrainData = data;
            var col = t.GetComponent<TerrainCollider>();
            if (col) col.terrainData = data;
        }

        /// <summary>Dünya nesnelerinin malzemelerini kopyalar: renklendirme yalnız bu oturumda geçerli olur.</summary>
        void CloneWorldMaterials()
        {
            var clones = new Dictionary<Material, Material>();
            Material Clone(Material m, List<(Material, Color)> into)
            {
                if (m == null) return null;
                if (clones.TryGetValue(m, out var c)) return c;
                c = new Material(m) { name = m.name + " (bölge)" };
                clones[m] = c;
                into.Add((c, c.HasProperty(BaseColorId) ? c.GetColor(BaseColorId) : Color.white));
                return c;
            }

            var layers = new List<TerrainLayer>();
            var bases = new List<Color>();
            var roots = new List<Transform>();
            foreach (var k in HaritaKoku.Hepsi) roots.Add(k.transform);
            if (roots.Count == 0) { var d = GameObject.Find("Dunya"); if (d != null) roots.Add(d.transform); }
            foreach (var world in roots)
            {
                foreach (var t in world.GetComponentsInChildren<Terrain>(true)) CloneTerrain(t, layers, bases);
                foreach (var r in world.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer || r is LineRenderer) continue;
                    if (r.gameObject.name == "Zemin")
                    {
                        groundMat = new Material(r.sharedMaterial);
                        groundBase = groundMat.HasProperty(BaseColorId) ? groundMat.GetColor(BaseColorId) : Color.white;
                        r.sharedMaterial = groundMat;
                        continue;
                    }
                    if (r.GetComponentInParent<Altar>() != null) continue;
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = Clone(mats[i], propMats);
                    r.sharedMaterials = mats;
                }
            }
            groundLayers = layers.ToArray();
            groundLayerBase = bases.ToArray();
            foreach (var scatter in FindObjectsByType<InstancedScatter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                scatter.ReplaceMaterials(m => Clone(m, grassMats));
        }

        void BuildVolume()
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            adjust = profile.Add<ColorAdjustments>(true);
            adjust.colorFilter.Override(Color.white);
            adjust.saturation.Override(10f);
            balance = profile.Add<WhiteBalance>(true);
            balance.temperature.Override(4f);
            adjust.contrast.Override(0f);
            adjust.postExposure.Override(GorselAyarlar.PostExposure);
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(GorselAyarlar.BloomThreshold);
            bloom.intensity.Override(GorselAyarlar.BloomIntensity);
            bloom.scatter.Override(0.7f);
            bloom.highQualityFiltering.Override(true);
            tones = profile.Add<ShadowsMidtonesHighlights>(true);
            tones.shadows.Override(new Vector4(1f, 1f, 1f, 0f));
            tones.highlights.Override(new Vector4(1f, 1f, 1f, 0f));
            dof = profile.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianMaxRadius.Override(1f);
            dof.highQualitySampling.Override(true);
            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.12f);
            profile.Add<Vignette>(true).intensity.Override(0.22f);
            var vol = new GameObject("BolgeRengi").AddComponent<Volume>();
            vol.transform.SetParent(transform, false);
            vol.isGlobal = true;
            vol.priority = 5f;
            vol.profile = profile;
        }

        void BuildWeather()
        {
            var go = new GameObject("BolgeHavasi");
            go.transform.SetParent(transform, false);
            weather = go.AddComponent<ParticleSystem>();
            weather.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = weather.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = 3000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = weather.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(44f, 0.5f, 44f);
            var noise = weather.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 0.3f;
            var col = weather.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = SoftDotMaterial(RunManager.Instance.Config.trailMaterial);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>Kare yerine yumuşak yuvarlak parçacık: eklemeli malzemenin kopyasına radyal doku.</summary>
        static Material SoftDotMaterial(Material baseMat)
        {
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "YumusakNokta" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    a = a * a * (3f - 2f * a);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            var m = new Material(baseMat) { name = "BolgeParcacik" };
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            return m;
        }

        void SetWeather(RegionId region)
        {
            var main = weather.main;
            var em = weather.emission;
            var vel = weather.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            float height;
            switch (region)
            {
                case RegionId.DonmusMezarlik: // kar
                    height = 13f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 7f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
                    main.startSpeed = 0f;
                    main.startColor = new Color(0.85f, 0.93f, 1f, 0.75f);
                    vel.x = new ParticleSystem.MinMaxCurve(-0.4f, 0.8f);
                    vel.y = new ParticleSystem.MinMaxCurve(-2.6f, -1.8f);
                    vel.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
                    em.rateOverTime = 260f;
                    break;
                case RegionId.LavSunagi: // yükselen közler
                    height = 0.2f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
                    main.startSpeed = 0f;
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.45f, 0.1f, 0.9f), new Color(1f, 0.75f, 0.25f, 0.9f));
                    vel.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
                    vel.y = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
                    vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
                    em.rateOverTime = 150f;
                    break;
                default: // Küllü Orman: yavaşça düşen gri kül, arada sönmekte olan korlar
                    height = 12f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 8f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
                    main.startSpeed = 0f;
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.62f, 0.58f, 0.56f, 0.45f), new Color(1f, 0.55f, 0.25f, 0.5f));
                    vel.x = new ParticleSystem.MinMaxCurve(0.2f, 0.7f);
                    vel.y = new ParticleSystem.MinMaxCurve(-1.4f, -0.9f);
                    vel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
                    em.rateOverTime = 110f;
                    break;
            }
            weather.transform.localPosition = Vector3.zero;
            weatherHeight = height;
            weather.Clear();
            weather.Play();
        }

        float weatherHeight;

        void BuildOverlay()
        {
            var canvasGo = new GameObject("BolgeGecisi", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            var root = canvasGo.transform;
            overlayGroup = canvasGo.AddComponent<CanvasGroup>();
            overlayGroup.blocksRaycasts = false;
            whiteout = UiFactory.Image("Beyaz", root, new Color(1f, 1f, 1f, 0f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var c = new Vector2(0.5f, 0.5f);
            titleText = UiFactory.Title("Bolge", root, "", 96, TextAnchor.MiddleCenter, c, c, new Vector2(-900, 60), new Vector2(900, 200));
            subText = UiFactory.Text("Alt", root, "", 30, TextAnchor.MiddleCenter, c, c, new Vector2(-900, 10), new Vector2(900, 60), FontStyle.Normal);
            tagText = UiFactory.Text("Not", root, "", 26, TextAnchor.MiddleCenter, c, c, new Vector2(-900, -50), new Vector2(900, 0), FontStyle.Normal);
            foreach (var t in new Graphic[] { titleText, subText, tagText }) t.color = Color.clear;
        }

        // ---------- Renk düzeni ----------

        /// <summary>Kan Ayı sürerken renk süzgeci ve güneş kızıla döner.</summary>
        void UpdateBloodMoon()
        {
            float k = KanAyi.Intensity;
            if (Mathf.Abs(k - lastBlood) < 0.005f) return;
            lastBlood = k;
            adjust.colorFilter.value = Color.Lerp(paletteFilter, paletteFilter * KanAyiRules.Tint, k);
            if (sun) sun.color = Color.Lerp(paletteSun, new Color(1f, 0.4f, 0.32f), k * 0.5f);
        }

        void ApplyPalette(RegionPalette p)
        {
            paletteFilter = p.colorFilter;
            paletteSun = p.sun;
            lastBlood = -1f;
            if (sun) { sun.color = p.sun; sun.intensity = p.sunIntensity; }
            if (fill) { fill.color = p.fill; fill.intensity = p.fillIntensity; }
            RenderSettings.ambientSkyColor = p.ambientSky;
            RenderSettings.ambientEquatorColor = p.ambientEquator;
            RenderSettings.ambientGroundColor = p.ambientGround;
            RenderSettings.fogColor = p.fog;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = p.fogDensity;
            if (groundMist) groundMist.Uygula(p.fog, p.fogHeight);
            GorselYoneticisi.SondaYenile();
            if (cam) cam.backgroundColor = p.fog;
            if (groundMat) groundMat.SetColor(BaseColorId, groundBase * p.groundTint);
            if (groundLayers != null)
                for (int i = 0; i < groundLayers.Length; i++)
                {
                    var c = groundLayerBase[i] * p.groundTint;
                    groundLayers[i].diffuseRemapMax = new Vector4(c.r, c.g, c.b, 1f);
                }
            foreach (var (m, b) in propMats) if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, b * p.propTint);
            foreach (var (m, b) in grassMats) if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, b * p.grassTint);
            adjust.colorFilter.value = p.colorFilter;
            adjust.saturation.value = p.saturation;
            adjust.contrast.value = p.contrast;
            balance.temperature.value = p.temperature;
            bloom.threshold.value = p.bloomThreshold;
            bloom.intensity.value = p.bloomIntensity;
            tones.shadows.value = Tint(p.shadowsTint);
            tones.highlights.value = Tint(p.highlightsTint);
            UpdateFocus(p.dofFocus);
        }

        /// <summary>Alan derinliği odağı kameranın gerçek uzaklığını izler: uzaklaşınca oyuncu bulanıklaşmaz.</summary>
        void UpdateFocus(float fallback)
        {
            if (dof == null) return;
            var (start, end) = KameraKurallari.DofRange(FollowCamera.Instance ? FollowCamera.Instance.FocusDistance : fallback);
            dof.gaussianStart.value = start;
            dof.gaussianEnd.value = end;
        }

        static Vector4 Tint(Color c) => new Vector4(c.r, c.g, c.b, 0f);

        /// <summary>Teşhis: geçiş ekranı olmadan bölgeyi değiştirir (görüntü karşılaştırması için).</summary>
        public string DebugSetRegion(RegionId r)
        {
            Current = r;
            if (HaritaKoku.Etkinlestir(r))
            {
                if (EnemyManager.Instance) EnemyManager.Instance.HaritaDegisti();
                if (ChestManager.Instance) ChestManager.Instance.HaritaDegisti();
                foreach (var a in Altar.All) a.ResetForRegion();
            }
            wind.Reset();
            spirit.Reset();
            ApplyPalette(RegionInfo.Palette(Current));
            SetWeather(Current);
            RegionChanged?.Invoke(Current);
            return RegionInfo.UpperName(Current);
        }

        // ---------- Portal ----------

        /// <summary>Ara boss öldü: kuralı sağlıyorsa portal açılır.</summary>
        public void OnChampionKilled(Vector3 at)
        {
            if (RegionInfo.OpensPortal(Mode, PortalsTaken, false)) OpenPortalNear(at);
        }

        void OpenPortalNear(Vector3 at)
        {
            if (portal != null || RunManager.Instance == null || RunManager.Instance.IsOver) return;
            var pos = Zemin.Yere(RunConfig.ClampToArena(new Vector3(at.x, 0f, at.z), 6f));
            BuildPortal(pos, RegionInfo.Palette(NextRegion).accent);
            GameAudio.Play("altar", 1f, 0f, 0.5f, 0.6f);
            GameAudio.Play("sparkle", 0.8f, 0f);
            FollowCamera.Shake(0.35f);
            var fx = Effects.Instance;
            if (fx)
            {
                var a = RegionInfo.Palette(NextRegion).accent;
                fx.Ring(pos + Vector3.up * 0.12f, 9f, a, 0.9f, 1f);
                fx.LightFlash(pos + Vector3.up * 3f, a, 12f, 18f, 0.8f);
                fx.SparkCircle(pos + Vector3.up * 1.6f, 1.5f, a, 40);
            }
            PortalOpened?.Invoke();
        }

        void BuildPortal(Vector3 pos, Color color)
        {
            var mat = RunManager.Instance.Config.trailMaterial;
            portal = new GameObject("Portal").transform;
            portal.SetParent(transform, false);
            portal.position = pos;
            portalRing = Part("Halka", Annulus(64, 2.0f, 2.45f), mat, color * 2.4f);
            portalCore = Part("Ic", Annulus(48, 0f, 2.05f, true), mat, new Color(color.r * 1.4f, color.g * 1.4f, color.b * 1.4f, 0.8f));
            var glowRing = Part("Hale", Annulus(64, 2.45f, 3.1f, true), mat, new Color(color.r, color.g, color.b, 0.35f));
            glowRing.localScale = Vector3.one;
            portalLight = new GameObject("Isik").AddComponent<Light>();
            portalLight.transform.SetParent(portal, false);
            portalLight.transform.localPosition = new Vector3(0f, 2f, -0.8f);
            portalLight.type = LightType.Point;
            portalLight.color = color;
            portalLight.range = 9f;
            portalLight.intensity = 0f;
            portalLight.shadows = LightShadows.None;
            portalAge = 0f;
            portal.localScale = Vector3.one * 0.01f;
        }

        Transform Part(string name, Mesh mesh, Material mat, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(portal, false);
            go.transform.localPosition = new Vector3(0f, 2.6f, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            mpb.Clear();
            mpb.SetColor(BaseColorId, color);
            r.SetPropertyBlock(mpb);
            return go.transform;
        }

        /// <summary>XY düzleminde halka (inner 0 ise disk); iki yüzlü, iç kenarı soluk.</summary>
        static Mesh Annulus(int seg, float inner, float outer, bool fadeEdge = false)
        {
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                v.Add(d * inner); v.Add(d * outer);
                c.Add(new Color(1f, 1f, 1f, fadeEdge ? 0.15f : 0.6f)); c.Add(new Color(1f, 1f, 1f, fadeEdge ? 1f : 1f));
            }
            for (int i = 0; i < seg; i++)
            {
                int k = i * 2;
                t.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 });
                t.AddRange(new[] { k, k + 3, k + 1, k, k + 2, k + 3 });
            }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetColors(c);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        void UpdatePortal(RunManager run, float dt)
        {
            portalAge += dt;
            float grow = Mathf.Clamp01(portalAge / 0.9f);
            float e = 1f + 2.70158f * Mathf.Pow(grow - 1f, 3f) + 1.70158f * Mathf.Pow(grow - 1f, 2f);
            portal.localScale = Vector3.one * Mathf.Max(0.01f, e);
            // Kameraya dönük dursun
            if (cam) portal.rotation = Quaternion.Euler(35f, cam.transform.eulerAngles.y, 0f);
            portalRing.localRotation = Quaternion.Euler(0f, 0f, portalAge * 40f);
            portalCore.localRotation = Quaternion.Euler(0f, 0f, -portalAge * 90f);
            portalCore.localScale = Vector3.one * (0.92f + Mathf.Sin(portalAge * 3f) * 0.06f);
            portalLight.intensity = grow * (4f + Mathf.Sin(portalAge * 4f) * 1f);

            portalPulse -= dt;
            var fx = Effects.Instance;
            var color = RegionInfo.Palette(NextRegion).accent;
            if (portalPulse <= 0f && fx)
            {
                portalPulse = 0.7f;
                fx.Ring(portal.position + Vector3.up * 0.1f, 3.2f, color, 0.9f, 0.6f);
                fx.Sparks(portal.position + Vector3.up * 2f, color, 4);
            }

            var p = run.Player.transform.position;
            var d = new Vector2(p.x - portal.position.x, p.z - portal.position.z);
            if (grow >= 1f && d.sqrMagnitude < PortalEnterRadius * PortalEnterRadius && !run.IsChoosing && !run.IsPaused)
                StartCoroutine(TransitionRoutine(run));
        }

        // ---------- Geçiş ----------

        IEnumerator TransitionRoutine(RunManager run)
        {
            Transitioning = true;
            float oldScale = Time.timeScale;
            Time.timeScale = 0f;
            GameAudio.Play("dash", 1f, 0f, 0.3f, 0.6f);
            GameAudio.Play("boss_warning", 0.6f, 0f, 1f, 1.6f);
            var accent = RegionInfo.Palette(NextRegion).accent;
            yield return Fade(0.55f, t => whiteout.color = new Color(Mathf.Lerp(1f, accent.r, 0.15f), Mathf.Lerp(1f, accent.g, 0.15f), Mathf.Lerp(1f, accent.b, 0.15f), t));

            // Beyaz ekranın arkasında: bölgeyi değiştir. Bir adım hata verse bile ekran mutlaka açılmalı.
            try
            {
            PortalsTaken++;
            Current = RegionInfo.At(run.Mode, PortalsTaken);
            Destroy(portal.gameObject);
            portal = null;
            eruptions.Clear();
            lavaTimer = 3f;
            if (EnemyManager.Instance) EnemyManager.Instance.DespawnAll();
            if (EnemyProjectiles.Instance) EnemyProjectiles.Instance.Clear();
            // Her bölgenin kendi haritası: kökler değişir, yol alanı ve sandıklar yeni araziye uyar
            if (HaritaKoku.Etkinlestir(Current))
            {
                if (EnemyManager.Instance) EnemyManager.Instance.HaritaDegisti();
                if (ChestManager.Instance) ChestManager.Instance.HaritaDegisti();
            }
            lavTick = 0f;
            foreach (var a in Altar.All) a.ResetForRegion();
            run.Player.Teleport(Zemin.BaslangicNoktasi);
            if (FollowCamera.Instance) FollowCamera.Instance.SnapToTarget();
            wind.Reset();
            spirit.Reset();
            ApplyPalette(RegionInfo.Palette(Current));
            SetWeather(Current);
            RegionChanged?.Invoke(Current);

            titleText.text = RegionInfo.UpperName(Current);
            subText.text = run.Mode == RunMode.Sonsuz
                ? $"Tur {RegionInfo.Loop(PortalsTaken)}  ·  Bölge {(int)Current + 1} / {RegionInfo.Count}"
                : $"Bölge {(int)Current + 1} / {RegionInfo.Count}";
            tagText.text = RegionInfo.Tagline(Current);
            }
            catch (Exception e) { Debug.LogException(e); }
            var tc = RegionInfo.Palette(Current).accent;
            GameAudio.Play("altar", 1f, 0f, 0.5f, 0.5f);
            yield return Fade(0.9f, t =>
            {
                whiteout.color = new Color(1f, 1f, 1f, 1f - t);
                titleText.color = Color.Lerp(Color.clear, Color.Lerp(tc, Color.white, 0.25f), t);
                subText.color = new Color(1f, 1f, 1f, t * 0.9f);
                tagText.color = new Color(0.85f, 0.85f, 0.9f, t * 0.85f);
                titleText.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, 1f - (1f - t) * (1f - t));
            });
            Time.timeScale = run.IsPaused ? 0f : (oldScale > 0f ? 1f : 1f);
            Transitioning = false;
            yield return Fade(2.2f, _ => { });
            yield return Fade(0.6f, t =>
            {
                titleText.color = new Color(titleText.color.r, titleText.color.g, titleText.color.b, 1f - t);
                subText.color = new Color(1f, 1f, 1f, 0.9f * (1f - t));
                tagText.color = new Color(0.85f, 0.85f, 0.9f, 0.85f * (1f - t));
            });
        }

        static IEnumerator Fade(float d, Action<float> step)
        {
            for (float t = 0f; t < d; t += Time.unscaledDeltaTime) { step(t / d); yield return null; }
            step(1f);
        }

        // ---------- Her kare ----------

        void Update()
        {
            var run = RunManager.Instance;
            if (run == null) return;
            if (weather != null)
            {
                var p = run.Player.transform.position;
                weather.transform.position = new Vector3(p.x, weatherHeight, p.z);
            }
            UpdateFocus(KameraKurallari.DefaultDistance);
            float dt = Time.deltaTime;
            if (!run.Started || run.IsOver || Transitioning || dt <= 0f) return;

            if (portal != null) UpdatePortal(run, dt);
            UpdateBloodMoon();
            if (Current == RegionId.LavSunagi) UpdateLava(run, dt);
            if (Zemin.Harita.lav) UpdateLavaRiver(run, dt);
            if (KayipRuhRules.Bolgede(Current)) spirit.Tick(run, dt);
            if (Current == RegionId.DonmusMezarlik) wind.Tick(run, dt);
            else if (run.Player.ExternalPush != Vector3.zero) run.Player.ExternalPush = Vector3.zero;
        }

        readonly AyazRuzgari wind = new AyazRuzgari();
        readonly KayipRuh spirit = new KayipRuh();
        public KayipRuh Spirit => spirit;
        public string DebugSpirit(bool force) { if (force) spirit.ForceSoon(); return spirit.Debug; }
        public string DebugWind(bool force) { if (force) wind.ForceSoon(); return wind.Debug; }

        float lavTick;

        /// <summary>Lav nehrine basan oyuncu her yarım saniyede yanar (köprüler ve kıyı güvenli; havadayken yanmaz).</summary>
        void UpdateLavaRiver(RunManager run, float dt)
        {
            var p = run.Player.transform.position;
            bool yerde = p.y < Zemin.Yukseklik(p.x, p.z) + 0.35f;
            if (!yerde || !Zemin.LavdaMi(p.x, p.z)) { lavTick = Mathf.Max(0f, lavTick - dt); return; }
            lavTick -= dt;
            if (lavTick > 0f) return;
            lavTick = LavRiverInterval;
            float dmgScale = Mathf.Max(1f, SpawnSchedule.DamageMultiplier(run.Elapsed));
            run.DamagePlayer(LavRiverDamage * dmgScale);
            var fx = Effects.Instance;
            if (fx)
            {
                fx.Sparks(p + Vector3.up * 0.3f, new Color(1f, 0.45f, 0.12f), 14);
                fx.Burst(p + Vector3.up * 0.2f, new Color(0.25f, 0.1f, 0.06f), 6);
            }
        }

        /// <summary>Lav nehri: yarım saniyede bir hasar.</summary>
        public const float LavRiverInterval = 0.5f, LavRiverDamage = 9f;

        /// <summary>Lav Sunağı: oyuncunun yanında ve önünde kızaran halkalar, kısa süre sonra patlar.</summary>
        void UpdateLava(RunManager run, float dt)
        {
            var fx = Effects.Instance;
            var orange = new Color(1f, 0.45f, 0.12f);
            lavaTimer -= dt;
            if (lavaTimer <= 0f && !run.IsChoosing)
            {
                lavaTimer = UnityEngine.Random.Range(3f, 4.5f);
                var pl = run.Player;
                var p = pl.transform.position;
                var lead = p + pl.transform.forward * UnityEngine.Random.Range(LavaLeadMin, LavaLeadMax);
                var spots = new[] { lead, p + (Vector3)(Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward * UnityEngine.Random.Range(4f, 8f)) };
                foreach (var s in spots)
                {
                    var pos = RunConfig.ClampToArena(new Vector3(s.x, 0f, s.z), 2f);
                    eruptions.Add((pos, LavaWarn));
                    DangerZones.Mark(pos, LavaRadius, LavaWarn);
                    if (fx)
                    {
                        fx.Ring(pos + Vector3.up * 0.1f, LavaRadius, orange, LavaWarn, LavaRadius * 0.97f);
                        fx.Ring(pos + Vector3.up * 0.11f, LavaRadius, new Color(1f, 0.2f, 0.05f), LavaWarn, 0.2f);
                    }
                }
            }
            for (int i = eruptions.Count - 1; i >= 0; i--)
            {
                var (pos, t) = eruptions[i];
                t -= dt;
                if (t > 0f) { eruptions[i] = (pos, t); continue; }
                eruptions.RemoveAt(i);
                var p = run.Player.transform.position;
                float dmgScale = Mathf.Max(1f, SpawnSchedule.DamageMultiplier(run.Elapsed));
                if (new Vector2(p.x - pos.x, p.z - pos.z).sqrMagnitude < LavaRadius * LavaRadius) run.DamagePlayer(16f * dmgScale);
                var enemies = EnemyManager.Instance;
                if (enemies != null)
                {
                    hits.Clear();
                    enemies.Within(pos, LavaRadius, hits);
                    foreach (var e in hits) if (!EnemyRules.IsBoss(e.kind)) enemies.Damage(e, 20f * SpawnSchedule.HealthMultiplier(run.Elapsed), Vector3.zero);
                }
                if (fx)
                {
                    fx.Burst(pos + Vector3.up * 0.4f, new Color(0.25f, 0.1f, 0.06f), 14);
                    fx.Sparks(pos + Vector3.up * 0.6f, orange, 26);
                    fx.LightFlash(pos + Vector3.up * 1.5f, orange, 7f, 8f, 0.35f);
                    fx.Ring(pos + Vector3.up * 0.12f, LavaRadius + 0.8f, orange, 0.4f, 0.5f);
                }
                FollowCamera.Shake(0.12f);
                GameAudio.Play("boss_slam", 0.35f, 0.1f, 0.15f, 1.3f);
            }
        }

        /// <summary>Teşhis için: portalı hemen oyuncunun önünde açar.</summary>
        public void DebugOpenPortal(Vector3 at) => OpenPortalNear(at);
    }
}
