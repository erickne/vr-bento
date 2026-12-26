using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bento.Core
{
    /// <summary>
    /// Quem faz o trabalho de quadro do DebugCapture: tira a foto no fim do quadro (ReadPixels da tela, resolução nativa, PNG feito fora da linha principal)
    /// e anota no info.txt o fim do logo do Unity e os quadros travados dos primeiros segundos. Só existe com o diagnóstico ligado.
    /// </summary>
    public sealed class DebugCaptureRunner : MonoBehaviour
    {
        private const float WatchSeconds = 30f;      // s: quanto do começo do app é vigiado
        private const float SlowFrameSeconds = 0.1f; // s: quadro mais longo que isto é anotado
        private const int MaxSlowNotes = 60;

        private bool _watch, _splashDone;
        private int _slowNotes;

        /// <summary>Foto da tela em path, agora (fim do quadro) ou daqui a afterSeconds de tempo real.</summary>
        public void Capture(string path, float afterSeconds, string log, string name) => StartCoroutine(Take(path, afterSeconds, log, name));

        /// <summary>count fotos em quadros seguidos: dir/prefix-K.png (K de 1).</summary>
        public void Burst(string dir, string prefix, int count, string log) => StartCoroutine(BurstRoutine(dir, prefix, count, log));

        private IEnumerator BurstRoutine(string dir, string prefix, int count, string log)
        {
            for (var k = 1; k <= count; k++)
            {
                StartCoroutine(Take(Path.Combine(dir, prefix + "-" + k + ".png"), 0f, log, prefix + "-" + k + ".png"));
                yield return null;
            }
        }

        /// <summary>Começa a vigiar o logo do Unity e os quadros lentos do começo.</summary>
        public void WatchBoot()
        {
            _watch = true;
            _splashDone = SplashScreen.isFinished;
        }

        private IEnumerator Take(string path, float afterSeconds, string log, string name)
        {
            if (afterSeconds > 0f) yield return new WaitForSecondsRealtime(afterSeconds);
            yield return new WaitForEndOfFrame();
            // O que está na tela no fim do quadro (o ReadPixels sem textura ativa lê a tela), no tamanho nativo.
            int w = Screen.width, h = Screen.height;
            Color32[] pixels;
            var shot = new Texture2D(w, h, TextureFormat.RGB24, false);
            try
            {
                var keep = RenderTexture.active;
                RenderTexture.active = null;
                shot.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                RenderTexture.active = keep;
                pixels = shot.GetPixels32();
            }
            catch (System.Exception e)
            {
                DebugCapture.Info("foto falhou " + name + ": " + e.Message);
                Destroy(shot);
                yield break;
            }
            Destroy(shot);
            var stamp = DebugCapture.Stamp;
            // O PNG é feito fora da linha principal: a foto não trava o quadro que ela mede.
            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    DebugPng.Write(path, pixels, w, h);
                    DebugCapture.Raw(log, stamp + " foto gravada " + name + " " + w + "x" + h + " (quadro da foto)");
                }
                catch (System.Exception e) { DebugCapture.Raw(DebugCapture.InfoFile, stamp + " foto falhou " + name + ": " + e.Message); }
            });
        }

        private void Update()
        {
            if (!_watch) return;
            if (!_splashDone && SplashScreen.isFinished)
            {
                _splashDone = true;
                DebugCapture.Info("logo do Unity acabou");
            }
            var dt = Time.unscaledDeltaTime;
            if (dt > SlowFrameSeconds && _slowNotes < MaxSlowNotes)
            {
                _slowNotes++;
                DebugCapture.Info("quadro lento " + dt.ToString("0.000") + " s (deltaTime=" + Time.deltaTime.ToString("0.000") + ")");
            }
            if (Time.realtimeSinceStartup > WatchSeconds) _watch = false;
        }
    }
}
