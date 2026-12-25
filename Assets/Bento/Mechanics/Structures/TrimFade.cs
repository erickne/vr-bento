using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Enfeite só de desenho (telhas, portas, janelas) que some e volta junto com a peça firme dele: no meio do
    /// caminho usa cópias dos materiais no shader Bento/ToyFade; inteiro, volta aos materiais de todo mundo.
    /// </summary>
    public sealed class TrimFade
    {
        /// <summary>Nome do shader transparente do enfeite (em Resources/Shaders, então entra no jogo pronto).</summary>
        public const string ShaderName = "Bento/ToyFade";
        private const float GoneBelow = 0.005f;   // opacidade abaixo da qual o enfeite desliga
        private const float WholeFrom = 0.995f;   // e a partir da qual volta ao material de sempre
        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private static Shader _shader;
        private static bool _looked;

        private readonly GameObject _trim;
        private readonly List<MeshRenderer> _renderers = new List<MeshRenderer>();
        private readonly List<Material> _opaque = new List<Material>();
        private readonly Dictionary<Material, Material> _clear = new Dictionary<Material, Material>();
        private bool _fading;

        /// <summary>Opacidade atual do enfeite: 1 inteiro, 0 sumido.</summary>
        public float Amount { get; private set; } = 1f;
        /// <summary>Verdadeiro enquanto o enfeite está com os materiais transparentes.</summary>
        public bool Fading => _fading;

        /// <summary>Cuida do enfeite trim (pode ser null: não faz nada).</summary>
        public TrimFade(GameObject trim) => _trim = trim;

        /// <summary>Peça nova no enfeite (tampa da chaminé, cano): a lista de desenhos é refeita no próximo sumiço.</summary>
        public void Refresh()
        {
            if (_fading) Restore();
        }

        /// <summary>Põe o enfeite na opacidade amount (0 a 1).</summary>
        public void Set(float amount)
        {
            if (_trim == null) return;
            amount = Mathf.Clamp01(amount);
            Amount = amount;
            if (!Ready())
            {
                // Sem o shader (não deveria acontecer): some inteiro, como antes do cartão 102.
                var whole = amount >= WholeFrom;
                if (_trim.activeSelf != whole) _trim.SetActive(whole);
                return;
            }
            if (amount >= WholeFrom)
            {
                if (_fading) Restore();
                if (!_trim.activeSelf) _trim.SetActive(true);
                return;
            }
            if (amount <= GoneBelow)
            {
                // Sumido: desliga tudo (fumaça da chaminé, placa que balança) e já deixa os materiais de sempre.
                if (_fading) Restore();
                if (_trim.activeSelf) _trim.SetActive(false);
                return;
            }
            if (!_trim.activeSelf) _trim.SetActive(true);
            if (!_fading) Begin();
            foreach (var clear in _clear.Values) clear.SetFloat(FadeId, amount);
        }

        /// <summary>Destrói as cópias de material (chame no OnDestroy de quem usa).</summary>
        public void Dispose()
        {
            if (_fading) Restore();
            foreach (var clear in _clear.Values) if (clear != null) Object.Destroy(clear);
            _clear.Clear();
        }

        private static bool Ready()
        {
            if (!_looked)
            {
                _looked = true;
                _shader = Shader.Find(ShaderName);
            }
            return _shader != null;
        }

        // Troca cada desenho de malha do enfeite pela cópia transparente do material dele (uma cópia por material).
        private void Begin()
        {
            _renderers.Clear();
            _opaque.Clear();
            foreach (var renderer in _trim.GetComponentsInChildren<MeshRenderer>(true))
            {
                var source = renderer.sharedMaterial;
                if (source == null || renderer.sharedMaterials.Length != 1) continue;
                if (!_clear.TryGetValue(source, out var clear) || clear == null)
                {
                    clear = new Material(source) { name = source.name + "Fade", shader = _shader };
                    // A cópia herda a fila do material opaco: volta para a fila do shader transparente.
                    clear.renderQueue = -1;
                    _clear[source] = clear;
                }
                _renderers.Add(renderer);
                _opaque.Add(source);
                renderer.sharedMaterial = clear;
            }
            _fading = true;
        }

        private void Restore()
        {
            for (var i = 0; i < _renderers.Count; i++)
                if (_renderers[i] != null) _renderers[i].sharedMaterial = _opaque[i];
            _renderers.Clear();
            _opaque.Clear();
            _fading = false;
        }
    }
}
