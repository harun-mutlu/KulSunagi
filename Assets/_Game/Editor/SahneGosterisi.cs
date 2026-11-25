using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KulSunagi.Editor
{
    /// <summary>
    /// Sahne kurulumunu izlenebilir yapar: dünya nesneleri önce gizlenir, sonra Scene görünümünde
    /// küçük gruplar halinde sırayla belirir; kamera yeni beliren bölgeye kayar. Bitince sahne kaydedilir.
    /// </summary>
    public static class SahneGosterisi
    {
        const int PerTick = 3;
        const double TickInterval = 0.07;

        static List<GameObject> queue;
        static int index;
        static double next;
        static Scene scene;
        static string scenePath;

        public static bool Calisiyor => queue != null;
        public static float TahminiSure(int count) => (float)(count / (double)PerTick * TickInterval) + 2f;

        public static void Baslat(Scene s, string path, List<GameObject> objects)
        {
            scene = s;
            scenePath = path;
            queue = new List<GameObject>(objects);
            // Sınır kayalıkları önce, sonra merkeze doğru: izlerken düzen oluşsun
            queue.Sort((a, b) => b.transform.position.sqrMagnitude.CompareTo(a.transform.position.sqrMagnitude));
            foreach (var go in queue) go.SetActive(false);
            index = 0;
            next = EditorApplication.timeSinceStartup + 0.5;
            var sv = SceneView.lastActiveSceneView;
            if (sv != null)
            {
                sv.Focus();
                sv.LookAt(Vector3.zero, Quaternion.Euler(55f, 30f, 0f), 120f);
            }
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (queue == null) { EditorApplication.update -= Tick; return; }
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + TickInterval;

            Vector3 last = Vector3.zero;
            for (int i = 0; i < PerTick && index < queue.Count; i++, index++)
            {
                var go = queue[index];
                if (go == null) continue;
                go.SetActive(true);
                last = go.transform.position;
            }

            var sv = SceneView.lastActiveSceneView;
            if (sv != null)
            {
                // Kamera beliren bölgeye yavaşça kayar, sonlara doğru tüm alanı gösterir
                float progress = index / (float)queue.Count;
                var target = Vector3.Lerp(sv.pivot, last * 0.6f, 0.08f);
                sv.LookAt(target, Quaternion.Euler(55f, 30f + progress * 120f, 0f), Mathf.Lerp(70f, 140f, progress));
                sv.Repaint();
            }
            SceneView.RepaintAll();

            if (index >= queue.Count)
            {
                EditorApplication.update -= Tick;
                queue = null;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, scenePath);
                Debug.Log("[Kül Sunağı] Sahne gösterisi bitti ve kaydedildi.");
            }
        }
    }
}
