using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace KulSunagi.Editor
{
    /// <summary>
    /// Görüşü kapatabilecek dünya nesnelerinin malzemelerine saydam (URP Lit, Transparent) kopyalar üretir
    /// ve dünya köküne <see cref="GorusAcici"/> ekleyip eşleşmeyi yazar. Kopyalar asset olarak durur ki
    /// derlenmiş oyunda saydam shader çeşitleri ayıklanmasın.
    /// </summary>
    public static class SaydamMalzemeler
    {
        const string Klasor = "Assets/_Game/Data/Materials";

        public static string Kur(GameObject dunya)
        {
            if (dunya == null) return "Dunya yok.";
            var asil = new List<Material>();
            var adaylar = new List<(Renderer[] r, Bounds kutu)>();
            GorusAcici.Topla(dunya.transform, adaylar);
            foreach (var (rs, _) in adaylar)
            {
                foreach (var r in rs)
                    foreach (var m in r.sharedMaterials)
                        if (m != null && !asil.Contains(m)) asil.Add(m);
            }
            var saydam = new Material[asil.Count];
            for (int i = 0; i < asil.Count; i++) saydam[i] = Kopya(asil[i]);
            AssetDatabase.SaveAssets();
            var g = dunya.GetComponent<GorusAcici>();
            if (g == null) g = dunya.AddComponent<GorusAcici>();
            g.Ayarla(asil.ToArray(), saydam);
            EditorUtility.SetDirty(g);
            return $"{adaylar.Count} aday, {asil.Count} saydam malzeme";
        }

        static Material Kopya(Material m)
        {
            string yol = $"{Klasor}/{m.name}_Saydam.mat";
            var s = AssetDatabase.LoadAssetAtPath<Material>(yol);
            bool yeni = s == null;
            if (yeni) s = new Material(m);
            else s.CopyPropertiesFromMaterial(m);
            s.name = m.name + "_Saydam";
            s.shaderKeywords = m.shaderKeywords;
            s.SetFloat("_Surface", 1f);
            s.SetFloat("_Blend", 0f);
            s.SetOverrideTag("RenderType", "Transparent");
            s.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            s.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            s.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            s.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            s.SetFloat("_ZWrite", 0f);
            s.SetFloat("_AlphaToMask", 0f);
            // Yaprak kırpma eşiği opaklıkla çarpılır: düşük tutulmazsa saydamlaşan yapraklar tamamen kaybolur
            if (s.GetFloat("_AlphaClip") > 0.5f) s.SetFloat("_Cutoff", 0.08f);
            s.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            s.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            s.renderQueue = (int)RenderQueue.Transparent;
            s.SetShaderPassEnabled("DepthOnly", false);
            if (yeni) AssetDatabase.CreateAsset(s, yol);
            else EditorUtility.SetDirty(s);
            return s;
        }
    }
}
