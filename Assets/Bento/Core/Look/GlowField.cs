using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Nos temas escuros, entrega aos shaders a lanterna da criança e as luzes quentes mais próximas dela.</summary>
    public sealed class GlowField : MonoBehaviour
    {
        /// <summary>Quantas luzes o shader aceita.</summary>
        public const int MaxLights = 4;
        /// <summary>Alcance da lanterna que a criança sempre carrega, em metros.</summary>
        public const float LanternRadiusM = 5.5f;
        private const float RescanSeconds = 0.5f;

        private static readonly int DarkId = Shader.PropertyToID("_VrDark");
        private static readonly int GlowId = Shader.PropertyToID("_VrGlow");
        private static readonly Vector4[] None = new Vector4[MaxLights];

        private readonly Vector4[] _lights = new Vector4[MaxLights];
        private readonly List<GlowSource> _sources = new List<GlowSource>();
        private GameContext _game;
        private float _nextScan;

        /// <summary>Quantas luzes foram entregues no último quadro (com a lanterna).</summary>
        public int Active { get; private set; }

        /// <summary>Liga o escuro (0 = dia, 1 = breu). Com dark maior que zero, cria o campo de luzes sob root.</summary>
        public static GlowField Apply(GameContext game, Transform root, float dark)
        {
            Shader.SetGlobalFloat(DarkId, Mathf.Clamp01(dark));
            Shader.SetGlobalVectorArray(GlowId, None);
            if (dark <= 0f) return null;
            var field = root.gameObject.AddComponent<GlowField>();
            field._game = game;
            return field;
        }

        private void LateUpdate()
        {
            if (Time.time >= _nextScan)
            {
                _nextScan = Time.time + RescanSeconds;
                _sources.Clear();
                GetComponentsInChildren(false, _sources);
            }

            var center = _game.Player != null ? _game.Player.Center : transform.position;
            for (var i = 0; i < MaxLights; i++) _lights[i] = Vector4.zero;
            _lights[0] = new Vector4(center.x, center.y, center.z, LanternRadiusM);
            Active = 1;

            // As três mais próximas da criança: longe dela ninguém vê a diferença.
            _sources.RemoveAll(source => source == null);
            _sources.Sort((a, b) => (a.transform.position - center).sqrMagnitude.CompareTo((b.transform.position - center).sqrMagnitude));
            foreach (var source in _sources)
            {
                if (Active >= MaxLights) break;
                if (source.Radius <= 0f || !source.isActiveAndEnabled) continue;
                var at = source.transform.position;
                _lights[Active++] = new Vector4(at.x, at.y, at.z, source.Radius);
            }
            Shader.SetGlobalVectorArray(GlowId, _lights);
        }

        private void OnDestroy()
        {
            Shader.SetGlobalFloat(DarkId, 0f);
            Shader.SetGlobalVectorArray(GlowId, None);
        }
    }
}
