using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace KulSunagi
{
    /// <summary>Çalışma anında kamera, gölge ve kenar yumuşatmayı <see cref="GorselAyarlar"/> ve seçili kaliteye göre kurar.</summary>
    public sealed class GorselYoneticisi : MonoBehaviour
    {
        static GorselYoneticisi instance;
        ReflectionProbe probe;

        void Awake()
        {
            instance = this;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            Uygula(GameSettings.Quality);
            KurGunes();
            KurSonda();
        }

        void OnDestroy() { if (instance == this) instance = null; }

        /// <summary>Güneş: yumuşak gölge, temas gölgesinde akne ve kopukluk olmayacak yanlılık.</summary>
        static void KurGunes()
        {
            var sun = RenderSettings.sun;
            if (sun == null) return;
            sun.shadows = GorselAyarlar.SoftShadowsFor(GameSettings.Quality) ? LightShadows.Soft : LightShadows.Hard;
            sun.shadowStrength = GorselAyarlar.SunShadowStrength;
            sun.shadowBias = GorselAyarlar.SunBias;
            sun.shadowNormalBias = GorselAyarlar.SunNormalBias;
        }

        /// <summary>Tek, büyük yansıma sondası: başta ve bölge geçişinde bir kez çizilir (gerçek zamanlı değil).</summary>
        void KurSonda()
        {
            var go = new GameObject("YansimaSondasi");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 12f, 0f);
            probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.size = new Vector3(GorselAyarlar.ReflectionProbeSize, 80f, GorselAyarlar.ReflectionProbeSize);
            probe.resolution = GorselAyarlar.ReflectionProbeResolution;
            probe.hdr = true;
            probe.boxProjection = false;
            probe.importance = 0;
        }

        /// <summary>Bölge renkleri değişince yansımayı tazeler.</summary>
        public static void SondaYenile()
        {
            if (instance != null && instance.probe != null) instance.probe.RenderProbe();
        }

        /// <summary>Kaliteyi uygular: URP varlığındaki MSAA/gölge, SSAO açık/kapalı, kameranın kenar yumuşatması.</summary>
        public static void Uygula(KaliteSeviyesi k)
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                Yedekle(urp);
                urp.msaaSampleCount = GorselAyarlar.MsaaFor(k);
                urp.mainLightShadowmapResolution = GorselAyarlar.ShadowResFor(k);
                urp.shadowDistance = GorselAyarlar.ShadowDistanceFor(k);
                urp.shadowCascadeCount = GorselAyarlar.CascadesFor(k);
                urp.renderScale = GorselAyarlar.RenderScaleFor(k);
                urp.upscalingFilter = UpscalingFilterSelection.Auto;
                foreach (var f in Features(urp))
                    if (f is ScreenSpaceAmbientOcclusion) f.SetActive(GorselAyarlar.SsaoFor(k));
            }
            QualitySettings.meshLodThreshold = GorselAyarlar.MeshLodThresholdFor(k);
            QualitySettings.skinWeights = k == KaliteSeviyesi.Dusuk ? SkinWeights.TwoBones : SkinWeights.FourBones;
            if (RenderSettings.sun != null) RenderSettings.sun.shadows = GorselAyarlar.SoftShadowsFor(k) ? LightShadows.Soft : LightShadows.Hard;
            bool shadowsChanged = GorselAyarlar.EnemyShadows != GorselAyarlar.EnemyShadowsFor(k);
            GorselAyarlar.EnemyShadows = GorselAyarlar.EnemyShadowsFor(k);
            GorselAyarlar.SmallLights = GorselAyarlar.SmallLightsFor(k);
            KucukIsik.Guncelle();
            if (shadowsChanged && EnemyManager.Instance != null)
                foreach (var e in EnemyManager.Instance.Active) e.GolgeAyarla();
            var cam = Camera.main;
            if (cam == null) return;
            cam.farClipPlane = GorselAyarlar.FarClip;
            cam.allowMSAA = true;
            cam.allowHDR = true;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = k == KaliteSeviyesi.Dusuk ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = k >= KaliteSeviyesi.Yuksek ? AntialiasingQuality.High : AntialiasingQuality.Medium;
        }

        // Editörde çalışma anı değişiklikleri varlık dosyasının bellekteki kopyasını değiştirir; play bitince geri alınır.
        static readonly Dictionary<UniversalRenderPipelineAsset, (int msaa, int res, float dist, int casc, float scale, List<(ScriptableRendererFeature f, bool on)> feats)> yedek =
            new Dictionary<UniversalRenderPipelineAsset, (int, int, float, int, float, List<(ScriptableRendererFeature, bool)>)>();

        static void Yedekle(UniversalRenderPipelineAsset urp)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying || yedek.ContainsKey(urp)) return;
            var feats = new List<(ScriptableRendererFeature, bool)>();
            foreach (var f in Features(urp)) feats.Add((f, f.isActive));
            yedek[urp] = (urp.msaaSampleCount, urp.mainLightShadowmapResolution, urp.shadowDistance, urp.shadowCascadeCount, urp.renderScale, feats);
            if (yedek.Count == 1) UnityEditor.EditorApplication.playModeStateChanged += GeriYukle;
#endif
        }

#if UNITY_EDITOR
        static void GeriYukle(UnityEditor.PlayModeStateChange s)
        {
            if (s != UnityEditor.PlayModeStateChange.ExitingPlayMode) return;
            UnityEditor.EditorApplication.playModeStateChanged -= GeriYukle;
            foreach (var kv in yedek)
            {
                var (msaa, res, dist, casc, scale, feats) = kv.Value;
                kv.Key.msaaSampleCount = msaa;
                kv.Key.mainLightShadowmapResolution = res;
                kv.Key.shadowDistance = dist;
                kv.Key.shadowCascadeCount = casc;
                kv.Key.renderScale = scale;
                foreach (var (f, on) in feats) if (f != null) f.SetActive(on);
            }
            yedek.Clear();
        }
#endif
        /// <summary>URP renderer özellikleri (liste dışarıya açık değil; yansımayla okunur).</summary>
        static IEnumerable<ScriptableRendererFeature> Features(UniversalRenderPipelineAsset urp)
        {
            var field = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Instance);
            if (field?.GetValue(urp) is not ScriptableRendererData[] list) yield break;
            foreach (var d in list)
                if (d != null)
                    foreach (var f in d.rendererFeatures)
                        if (f != null) yield return f;
        }
    }
}
