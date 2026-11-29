using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace KulSunagi.Editor
{
    /// <summary>Pişirilmiş animasyon hazırlığı: düşman prefablarının animator durumları, malzemeleri ve köşe sayıları.</summary>
    public static class VatRapor
    {
        public static string Rapor()
        {
            var sb = new StringBuilder();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Data/Prefabs" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var anim = go.GetComponentInChildren<Animator>(true);
                sb.Append($"## {go.name} kök ölçek {go.transform.localScale.x:0.##}");
                if (anim == null) { sb.Append(" animatör yok\n"); continue; }
                var ac = anim.runtimeAnimatorController as AnimatorController;
                sb.Append($" humanoid={anim.isHuman} avatar={(anim.avatar ? anim.avatar.name : "-")} applyRoot={anim.applyRootMotion} denetleyici={(ac ? ac.name : "-")}\n");
                if (ac != null)
                    for (int l = 0; l < ac.layers.Length; l++)
                    {
                        var L = ac.layers[l];
                        sb.Append($"  katman {l} {L.name} ağırlık {L.defaultWeight} senk {L.syncedLayerIndex}: ");
                        foreach (var cs in L.stateMachine.states)
                        {
                            var s = cs.state;
                            var c = s.motion as AnimationClip;
                            sb.Append($"[{s.name} {(c ? c.name : s.motion?.GetType().Name)} {(c ? c.length : 0):0.00}s x{s.speed:0.##} döngü={(c ? c.isLooping : false)} -> {string.Join(",", s.transitions.Select(t => (t.destinationState ? t.destinationState.name : "?") + (t.hasExitTime ? "@" + t.exitTime.ToString("0.##") : "")))}] ");
                        }
                        foreach (var t in L.stateMachine.anyStateTransitions) sb.Append($"(her->{t.destinationState?.name} {string.Join("+", t.conditions.Select(c => c.parameter))}) ");
                        sb.Append('\n');
                    }
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                    sb.Append($"  {r.GetType().Name} {r.name} köşe {(m ? m.vertexCount : 0)} | ");
                    foreach (var mat in r.sharedMaterials)
                        if (mat) sb.Append($"{mat.name}({mat.shader.name}{(mat.HasProperty("_BumpMap") && mat.GetTexture("_BumpMap") ? " normal" : "")}{(mat.IsKeywordEnabled("_EMISSION") ? " emisyon" : "")}{(mat.HasProperty("_Surface") && mat.GetFloat("_Surface") > 0 ? " saydam" : "")}{(mat.HasProperty("_AlphaClip") && mat.GetFloat("_AlphaClip") > 0 ? " kesme" : "")}) ");
                    sb.Append('\n');
                }
            }
            return sb.ToString();
        }
    }
}
