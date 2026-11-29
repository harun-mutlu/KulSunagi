using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

namespace KulSunagi
{
    /// <summary>Teşhis: son birkaç saniyenin kare sürelerini ve çizim sayaçlarını tutar (performans ölçümü için).</summary>
    public sealed class KareOlcer : MonoBehaviour
    {
        const float Window = 5f;
        readonly Queue<(float t, float dt)> frames = new Queue<(float, float)>();

        ProfilerRecorder mainThread, renderThread, batches, setPass, tris, shadowCasters, skinned, gcAlloc;
        static readonly (ProfilerCategory cat, string name)[] Markers =
        {
            (ProfilerCategory.Scripts, "Update.ScriptRunBehaviourUpdate"),
            (ProfilerCategory.Scripts, "PreLateUpdate.ScriptRunBehaviourLateUpdate"),
            (ProfilerCategory.Animation, "PreLateUpdate.DirectorUpdateAnimationBegin"),
            (ProfilerCategory.Animation, "PreLateUpdate.DirectorUpdateAnimationEnd"),
            (ProfilerCategory.Animation, "PostLateUpdate.UpdateAllSkinnedMeshes"),
            (ProfilerCategory.Physics, "FixedUpdate.PhysicsFixedUpdate"),
            (ProfilerCategory.Scripts, "FixedUpdate.ScriptRunBehaviourFixedUpdate"),
            (ProfilerCategory.Render, "PostLateUpdate.FinishFrameRendering"),
            (ProfilerCategory.Render, "PostLateUpdate.UpdateAllRenderers"),
            (ProfilerCategory.Gui, "PostLateUpdate.PlayerUpdateCanvases"),
            (ProfilerCategory.Gui, "PreLateUpdate.UpdateCanvasRectTransform"),
            (ProfilerCategory.Particles, "PreLateUpdate.ParticleSystemBeginUpdateAll"),
        };
        readonly ProfilerRecorder[] markerRec = new ProfilerRecorder[Markers.Length];
        readonly float[] markerSum = new float[Markers.Length];
        readonly FrameTiming[] timing = new FrameTiming[1];
        float cpuSum, gpuSum, mainSum, renderSum, batchSum, setPassSum, triSum, shadowSum, skinSum, gcSum;
        int samples;

        void OnEnable()
        {
            mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 15);
            renderThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Render Thread", 15);
            batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            shadowCasters = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
            skinned = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Visible Skinned Meshes Count");
            gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            for (int i = 0; i < Markers.Length; i++) markerRec[i] = ProfilerRecorder.StartNew(Markers[i].cat, Markers[i].name);
        }

        void OnDisable()
        {
            mainThread.Dispose(); renderThread.Dispose(); batches.Dispose(); setPass.Dispose();
            tris.Dispose(); shadowCasters.Dispose(); skinned.Dispose(); gcAlloc.Dispose();
            foreach (var r in markerRec) r.Dispose();
        }

        void Update()
        {
            float now = Time.realtimeSinceStartup;
            frames.Enqueue((now, Time.unscaledDeltaTime));
            while (frames.Count > 0 && now - frames.Peek().t > Window) frames.Dequeue();

            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
            {
                cpuSum += (float)timing[0].cpuFrameTime;
                gpuSum += (float)timing[0].gpuFrameTime;
            }
            mainSum += mainThread.LastValue * 1e-6f;
            renderSum += renderThread.LastValue * 1e-6f;
            batchSum += batches.LastValue; setPassSum += setPass.LastValue; triSum += tris.LastValue;
            shadowSum += shadowCasters.LastValue; skinSum += skinned.LastValue; gcSum += gcAlloc.LastValue;
            for (int i = 0; i < Markers.Length; i++) markerSum[i] += markerRec[i].LastValue * 1e-6f;
            samples++;
        }

        /// <summary>Ortalama fps, en kötü kare (ms) ve 33 ms'yi aşan kare sayısı.</summary>
        public (float avgFps, float worstMs, int spikes, int count) Rapor()
        {
            float sum = 0f, worst = 0f;
            int spikes = 0;
            foreach (var (_, dt) in frames)
            {
                sum += dt;
                worst = Mathf.Max(worst, dt);
                if (dt > 0.0333f) spikes++;
            }
            return (frames.Count > 0 ? frames.Count / Mathf.Max(sum, 1e-4f) : 0f, worst * 1000f, spikes, frames.Count);
        }

        /// <summary>Son okumadan bu yana ortalama sayaçlar; okuduktan sonra sıfırlar.</summary>
        public string Sayaclar()
        {
            int n = Mathf.Max(samples, 1);
            string s = $"cpu {cpuSum / n:0.0} ms, gpu {gpuSum / n:0.0} ms, ana {mainSum / n:0.0} ms, render {renderSum / n:0.0} ms, " +
                       $"batch {batchSum / n:0}, setpass {setPassSum / n:0}, üçgen {triSum / n / 1000f:0}k, gölge atan {shadowSum / n:0}, " +
                       $"deri {skinSum / n:0}, gc {gcSum / n / 1024f:0.0} KB/kare";
            for (int i = 0; i < Markers.Length; i++) { if (markerRec[i].Valid) s += $" | {Markers[i].name.Substring(Markers[i].name.IndexOf('.') + 1)} {markerSum[i] / n:0.00}"; markerSum[i] = 0f; }
            cpuSum = gpuSum = mainSum = renderSum = batchSum = setPassSum = triSum = shadowSum = skinSum = gcSum = 0f;
            samples = 0;
            return s;
        }
    }
}
