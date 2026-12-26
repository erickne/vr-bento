using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// A boca de um personagem: abre com o volume do áudio de quem está falando e some quando a fala acaba.
    /// Quem toca a voz chama Fala a cada quadro (parou de chamar, fechou); um resmungo de um tiro só usa Grito.
    /// Parada, fica o rosto de sempre (as peças de repouso voltam).
    /// </summary>
    public sealed class Boca : MonoBehaviour
    {
        private const float JanelaS = 0.04f;       // s de cada medida de volume
        private const float PisoVolume = 0.1f;     // abaixo desta fração do volume cheio a boca fica fechada
        private const float AlturaFechada = 0.12f; // altura da boca fechada, em fração da largura
        private const float AlturaAberta = 0.65f;  // altura da boca escancarada, em fração da largura
        private const float AbrePorS = 18f, FechaPorS = 12f;
        private const float Fundo = 0.25f;         // espessura, em fração da largura

        private static readonly Dictionary<AudioClip, float[]> Volumes = new Dictionary<AudioClip, float[]>();
        private static readonly List<Boca> Achadas = new List<Boca>();

        private Renderer _boca;
        private Renderer[] _repouso;
        private bool[] _escondi;
        private float _largura, _nivel, _alvo;
        private int _alimentada = -10;
        private AudioClip _grito;
        private float _gritoT;

        /// <summary>Quanto está aberta agora (0 a 1).</summary>
        public float Aberta => _nivel;
        /// <summary>Está falando neste quadro.</summary>
        public bool Falando => _boca != null && _boca.enabled;

        /// <summary>Cria a boca sob cabeca, em onde (local), virada para +Z. repouso: a boca desenhada de sempre, que some enquanto fala.</summary>
        public static Boca Criar(Transform cabeca, Vector3 onde, float largura, Color cor, params GameObject[] repouso)
        {
            var go = Shapes.Ball(cabeca, onde, new Vector3(largura, largura * AlturaFechada, largura * Fundo), cor);
            go.name = "Boca";
            var boca = go.AddComponent<Boca>();
            boca._boca = go.GetComponent<Renderer>();
            boca._boca.enabled = false;
            boca._largura = largura;
            boca._repouso = new Renderer[repouso.Length];
            boca._escondi = new bool[repouso.Length];
            for (var i = 0; i < repouso.Length; i++) boca._repouso[i] = repouso[i] != null ? repouso[i].GetComponent<Renderer>() : null;
            return boca;
        }

        /// <summary>quem está dizendo clip, no segundo t dele. Chame a cada quadro enquanto a fala toca.</summary>
        public static void Fala(Transform quem, AudioClip clip, float t)
        {
            if (quem == null || clip == null || t < 0f || t >= clip.length) return;
            var volume = Volume(clip, t);
            quem.GetComponentsInChildren(true, Achadas);
            foreach (var b in Achadas) { b._alvo = volume; b._alimentada = Time.frameCount; b._grito = null; }
        }

        /// <summary>Um som curto de quem (resmungo, aviso): a boca acompanha sozinha até ele acabar.</summary>
        public static void Grito(Transform quem, AudioClip clip)
        {
            if (quem == null || clip == null) return;
            quem.GetComponentsInChildren(true, Achadas);
            foreach (var b in Achadas) { b._grito = clip; b._gritoT = 0f; }
        }

        /// <summary>Volume de 0 a 1 de clip no segundo t, contra o volume cheio dele mesmo.</summary>
        public static float Volume(AudioClip clip, float t)
        {
            if (clip == null || t < 0f || t >= clip.length) return 0f;
            if (!Volumes.TryGetValue(clip, out var v)) Volumes[clip] = v = Medir(clip);
            return v.Length == 0 ? 0f : v[Mathf.Clamp((int)(t / JanelaS), 0, v.Length - 1)];
        }

        private static float[] Medir(AudioClip clip)
        {
            clip.LoadAudioData();
            var amostras = new float[clip.samples * clip.channels];
            if (amostras.Length == 0 || !clip.GetData(amostras, 0))
            {
                Debug.LogWarning("Bento: sem acesso ao áudio '" + clip.name + "', a boca fica parada.");
                return new float[0];
            }
            var passo = Mathf.Max(1, (int)(clip.frequency * JanelaS) * clip.channels);
            var rms = new float[(amostras.Length + passo - 1) / passo];
            for (var j = 0; j < rms.Length; j++)
            {
                double soma = 0;
                var fim = Mathf.Min(amostras.Length, (j + 1) * passo);
                for (var i = j * passo; i < fim; i++) soma += amostras[i] * amostras[i];
                rms[j] = Mathf.Sqrt((float)(soma / (fim - j * passo)));
            }
            var ordem = (float[])rms.Clone();
            System.Array.Sort(ordem);
            var cheio = Mathf.Max(0.001f, ordem[(int)((ordem.Length - 1) * 0.95f)]);
            for (var j = 0; j < rms.Length; j++) rms[j] = Mathf.Clamp01((rms[j] / cheio - PisoVolume) / (1f - PisoVolume));
            return rms;
        }

        private void LateUpdate()
        {
            var falando = Time.frameCount - _alimentada <= 1;
            var alvo = falando ? _alvo : 0f;
            if (_grito != null)
            {
                if (_gritoT < _grito.length) { falando = true; alvo = Volume(_grito, _gritoT); _gritoT += Time.deltaTime; }
                else _grito = null;
            }
            var ritmo = alvo > _nivel ? AbrePorS : FechaPorS;
            _nivel = falando ? Mathf.MoveTowards(_nivel, alvo, ritmo * Time.unscaledDeltaTime) : 0f;
            Mostrar(falando);
            if (falando)
                transform.localScale = new Vector3(_largura * (1f - 0.2f * _nivel),
                    _largura * Mathf.Lerp(AlturaFechada, AlturaAberta, _nivel), _largura * Fundo);
        }

        private void Mostrar(bool falando)
        {
            _boca.enabled = falando;
            for (var i = 0; i < _repouso.Length; i++)
            {
                var r = _repouso[i];
                if (r == null) continue;
                // Só devolve o que eu mesmo escondi: quem piscou ou sumiu por outro motivo continua assim.
                if (falando && r.enabled) { r.enabled = false; _escondi[i] = true; }
                else if (!falando && _escondi[i]) { r.enabled = true; _escondi[i] = false; }
            }
        }
    }
}
