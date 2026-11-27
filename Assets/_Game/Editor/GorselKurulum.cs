using System.Text;
using UnityEditor;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>PC URP varlığını ve renderer'ını <see cref="GorselAyarlar"/> değerlerine yükseltir (köprüden: metot KulSunagi.Editor.GorselKurulum.Uygula).</summary>
    public static class GorselKurulum
    {
        const string AssetPath = "Assets/Settings/PC_RPAsset.asset";
        const string RendererPath = "Assets/Settings/PC_Renderer.asset";

        public static string Uygula()
        {
            var sb = new StringBuilder();
            var asset = AssetDatabase.LoadMainAssetAtPath(AssetPath);
            if (asset == null) return "URP varlığı yok: " + AssetPath;
            var so = new SerializedObject(asset);
            Set(so, "m_MSAA", GorselAyarlar.Msaa, sb);
            Set(so, "m_MainLightShadowmapResolution", GorselAyarlar.ShadowResolution, sb);
            Set(so, "m_ShadowDistance", GorselAyarlar.ShadowDistance, sb);
            Set(so, "m_ShadowCascadeCount", GorselAyarlar.ShadowCascades, sb);
            Set(so, "m_SupportsHDR", true, sb);
            Set(so, "m_ColorGradingMode", 1, sb); // HighDynamicRange
            Set(so, "m_ColorGradingLutSize", 64, sb);
            Set(so, "m_SoftShadowsSupported", true, sb);
            Set(so, "m_SoftShadowQuality", 3, sb); // High
            so.ApplyModifiedPropertiesWithoutUndo();

            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(RendererPath))
            {
                if (o == null || o.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                var f = new SerializedObject(o);
                Set(f, "m_Settings.AOMethod", 0, sb);      // BlueNoise
                Set(f, "m_Settings.Samples", 0, sb);       // High
                Set(f, "m_Settings.BlurQuality", 0, sb);   // High
                Set(f, "m_Settings.Downsample", false, sb);
                Set(f, "m_Settings.Intensity", GorselAyarlar.SsaoIntensity, sb);
                Set(f, "m_Settings.Radius", GorselAyarlar.SsaoRadius, sb);
                Set(f, "m_Settings.Falloff", GorselAyarlar.SsaoFalloff, sb);
                f.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.SaveAssets();
            return sb.ToString().TrimEnd();
        }

        static void Set(SerializedObject so, string path, object value, StringBuilder sb)
        {
            var p = so.FindProperty(path);
            if (p == null) { sb.Append($"YOK:{path} "); return; }
            switch (value)
            {
                case int i: if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = i; else p.intValue = i; break;
                case float x: p.floatValue = x; break;
                case bool b: p.boolValue = b; break;
            }
            sb.Append($"{path}={value} ");
        }
    }
}
