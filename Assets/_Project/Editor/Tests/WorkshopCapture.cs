using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastMinute.EditorBuild
{
    // Optional image output from the same replay. Only enabled by the batch flag.
    static class WorkshopCapture
    {
        static readonly bool Enabled = Array.IndexOf(Environment.GetCommandLineArgs(), "-workshopCapture") >= 0;

        public static void Frame(GameManager manager, string name)
        {
            if (!Enabled) return;
            var camera = manager.repair.scene.view;
            var canvas = manager.repair.hints.canvas;
            const int width = 1600;
            const int height = 900;
            var current = RenderTexture.active;
            var target = camera.targetTexture;
            var rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var screen = new Texture2D(width,height,TextureFormat.RGB24,false);
            var centre = manager.repair.hints.pointer.transform.position;
            try
            {
                camera.targetTexture = rt;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.sortingOrder = 30000;
                canvas.planeDistance = .22f;
                Canvas.ForceUpdateCanvases();
                if (name == "01-Desk") camera.Render();
                camera.Render();
                RenderTexture.active = rt;
                screen.ReadPixels(new Rect(0,0,width,height),0,0);
                screen.Apply();
                Directory.CreateDirectory("Builds/Captures");
                File.WriteAllBytes($"Builds/Captures/{name}.png",screen.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = current;
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
                canvas.sortingOrder = 0;
                Canvas.ForceUpdateCanvases();
                manager.repair.hints.pointer.transform.position = centre;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(screen);
            }
        }
    }
}
