using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PraxisVirtual.Editor
{
    public static class _TempDiag
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/PraxisVirtual_MVP.unity", OpenSceneMode.Single);
            string outDir = @"C:\Users\LenovoFB\.gemini\antigravity\brain\d829cc29-4293-493f-b8c6-018a5d8a3698\scratch";
            RenderView(new Vector3(-22.2f, 1.65f, -7.8f), new Vector3(-18.45f, 1.3f, -7.85f), Path.Combine(outDir, "diag_sala1c_dispenser_v4.png"));
            RenderView(new Vector3(-16.0f, 5.5f, -3.0f), new Vector3(2.0f, 1.0f, 4.0f), Path.Combine(outDir, "diag_galpao1_miolo_v2.png"));
        }

        private static void RenderView(Vector3 pos, Vector3 lookAt, string path)
        {
            var camGo = new GameObject("_TempDiagCam");
            camGo.transform.position = pos;
            camGo.transform.LookAt(lookAt);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 65f;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo);
        }
    }
}
