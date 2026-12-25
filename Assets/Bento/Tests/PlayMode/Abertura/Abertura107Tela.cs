using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Ajudantes dos testes do cartão 107: troca o tamanho da tela de jogo do editor e fotografa tela e menus juntos.</summary>
    internal static class Abertura107Tela
    {
        /// <summary>
        /// Pede ao editor uma tela de jogo de w por h pixels (o formato de um aparelho). Por reflexão, porque os testes
        /// de PlayMode não citam o UnityEditor. Devolve falso se o editor não tem a função; vale uns quadros depois.
        /// </summary>
        public static bool SetSize(int w, int h)
        {
            var type = System.Type.GetType("UnityEditor.PlayModeWindow,UnityEditor.CoreModule")
                       ?? System.Type.GetType("UnityEditor.PlayModeWindow,UnityEditor");
            var method = type?.GetMethod("SetCustomRenderingResolution", BindingFlags.Public | BindingFlags.Static);
            if (method == null) return false;
            try
            {
                method.Invoke(null, new object[] { (uint)w, (uint)h, "Bento " + w + "x" + h });
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("ABERTURA: não consegui trocar o tamanho da tela: " + (e.InnerException ?? e).Message);
                return false;
            }
        }

        /// <summary>Foto do que a criança vê (câmera do jogo mais os menus por cima), no tamanho da tela, em PPM.</summary>
        public static void Capture(Camera camera, string path)
        {
            int width = Screen.width, height = Screen.height;
            var target = new RenderTexture(width, height, 24);
            camera.targetTexture = target;
            // As telas por cima do jogo não passam pela câmera; para a foto, passam.
            var moved = new List<Canvas>();
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 0.4f + 0.0005f * (200 - canvas.sortingOrder);
                moved.Add(canvas);
            }
            Canvas.ForceUpdateCanvases();
            camera.Render();
            foreach (var canvas in moved) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            camera.targetTexture = null;
            RenderTexture.active = null;
            // PPM (o módulo de conversão de imagem não está no projeto); o script de fotos converte para JPG.
            var pixels = image.GetPixels32();
            using (var file = new FileStream(path, FileMode.Create))
            {
                var header = System.Text.Encoding.ASCII.GetBytes($"P6\n{width} {height}\n255\n");
                file.Write(header, 0, header.Length);
                var row = new byte[width * 3];
                for (var y = height - 1; y >= 0; y--)
                {
                    for (var x = 0; x < width; x++)
                    {
                        var p = pixels[y * width + x];
                        row[x * 3] = p.r; row[x * 3 + 1] = p.g; row[x * 3 + 2] = p.b;
                    }
                    file.Write(row, 0, row.Length);
                }
            }
            Object.Destroy(image);
            target.Release();
            Object.Destroy(target);
        }
    }
}
