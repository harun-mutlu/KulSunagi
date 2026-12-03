using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>
    /// Magma Devi: Mixamo iskeletli lav devi (Satwik.Bandi, CC-BY), Humanoid olarak alınır.
    /// Yürüme ve ölüm Quaternius kütüphanesinden; Vurus, Halka ve Cagir Blender'da yapılıp FBX'e gömüldü.
    /// </summary>
    public static partial class SahneKurucu
    {
        const string MagmaFbx = Monsters + "/MagmaDevi.fbx";

        internal static GameObject MagmaDeviPrefabi(out string rapor)
        {
            InsanAyarla(MagmaFbx, true, n => false);
            CanavarAyarla(MagmaFbx, new string[0], generic: false, texSize: 1024);

            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{Data}/Materials/Canavar/MagmaDevi_MagmaDevi.mat");
            if (mat == null) throw new System.Exception("MagmaDevi malzemesi çıkmadı");
            // Çatlaklar: modelin kendi ışıma haritası, HDR'de parlasın (ölümde Enemy.FadeEmission ile söner)
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(1f, 0.55f, 0.3f) * 2.6f);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);

            var ac = YeniAnimator("MagmaDevi");
            foreach (var p in new[] { "Die", "Attack", "Spawn", "Vurus", "Halka", "Cagir" }) ac.AddParameter(p, AnimatorControllerParameterType.Trigger);
            var sm = ac.layers[0].stateMachine;
            var yuru = sm.AddState("Kos");
            yuru.motion = Klip(Ual, "Walk_Loop");
            yuru.speed = 0.85f;
            sm.defaultState = yuru;
            void Saldiri(string ad, string tetik, float hiz = 1f)
            {
                var s = sm.AddState(ad);
                s.motion = Klip(MagmaFbx, ad);
                s.speed = hiz;
                var t = sm.AddAnyStateTransition(s); t.hasExitTime = false; t.duration = 0.08f; t.canTransitionToSelf = false; t.AddCondition(AnimatorConditionMode.If, 0, tetik);
                t = s.AddTransition(yuru); t.hasExitTime = true; t.exitTime = 0.92f; t.duration = 0.2f;
            }
            Saldiri("Vurus", "Vurus");
            Saldiri("Halka", "Halka");
            Saldiri("Cagir", "Cagir");
            // Genel saldırı tetiği (yedek yollar) vuruşu oynatır
            var vurus = sm.states.First(s => s.state.name == "Vurus").state;
            var ta = sm.AddAnyStateTransition(vurus); ta.hasExitTime = false; ta.duration = 0.08f; ta.canTransitionToSelf = false; ta.AddCondition(AnimatorConditionMode.If, 0, "Attack");
            var dogus = sm.AddState("Dogus");
            dogus.motion = Klip(MagmaFbx, "Cagir");
            var td = sm.AddAnyStateTransition(dogus); td.hasExitTime = false; td.duration = 0.05f; td.canTransitionToSelf = false; td.AddCondition(AnimatorConditionMode.If, 0, "Spawn");
            td = dogus.AddTransition(yuru); td.hasExitTime = true; td.exitTime = 0.95f; td.duration = 0.2f;
            var olum = sm.AddState("Olum");
            olum.motion = Klip(Ual, "Death01");
            olum.speed = 0.7f;
            var to = sm.AddAnyStateTransition(olum); to.hasExitTime = false; to.duration = 0.1f; to.canTransitionToSelf = false; to.AddCondition(AnimatorConditionMode.If, 0, "Die");
            EditorUtility.SetDirty(ac);

            var prefab = InsanPrefabi("MagmaDevi", MagmaFbx, 5.2f, null, ac, EnemyKind.MagmaGiant, boss: true);
            prefab.GetComponent<Enemy>().hasDeathAnim = true;
            EditorUtility.SetDirty(prefab);
            AssetDatabase.SaveAssets();
            var av = AssetDatabase.LoadAllAssetsAtPath(MagmaFbx).OfType<Avatar>().FirstOrDefault();
            var klipler = AssetDatabase.LoadAllAssetsAtPath(MagmaFbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).Select(c => $"{c.name}:{c.length:0.00}");
            rapor = $"avatar insan={av != null && av.isHuman} geçerli={av != null && av.isValid}, klipler {string.Join(", ", klipler)}";
            return prefab;
        }
    }

}
