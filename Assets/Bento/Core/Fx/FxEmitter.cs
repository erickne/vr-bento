using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Etiqueta de um emissor contínuo do kit: guarda a emissão pedida (BaseRate) e deixa o FxField do nível
    /// diminuir ou parar conforme a qualidade, o teto de partículas e a distância da câmera. Sinal de perigo nunca para.
    /// </summary>
    public sealed class FxEmitter : MonoBehaviour
    {
        /// <summary>Verdadeiro em sinais de jogo (aviso de gêiser, chão quente, gelo derretendo): nunca some.</summary>
        public bool Signal;
        /// <summary>Vai com o vento do nível (fumaça, brasa, poeira no ar).</summary>
        public bool Windy;
        /// <summary>Qualidade mínima para aparecer (abaixo dela o emissor fica desligado).</summary>
        public int MinQuality;

        private ParticleSystem _ps;
        private ParticleSystemRenderer _renderer;
        private FxField _field;
        private float _base;
        private float _scale = -1f;
        private float _applied = -1f;

        /// <summary>O ParticleSystem do emissor.</summary>
        public ParticleSystem System => _ps;
        /// <summary>Emissão pedida por quem usa, por segundo (antes da qualidade e do teto).</summary>
        public float BaseRate { get => _base; set { _base = Mathf.Max(0f, value); Apply(); } }
        /// <summary>Fração da emissão que o campo deixa sair agora (0 a 1).</summary>
        public float Scale => _scale < 0f ? Fx.RateScale : _scale;
        /// <summary>Emissão que está saindo agora, por segundo.</summary>
        public float Rate => _applied < 0f ? _base : _applied;

        /// <summary>Põe (ou acha) a etiqueta em ps, lendo a emissão atual como pedida. Chamar de novo só muda as opções.</summary>
        public static FxEmitter Attach(ParticleSystem ps, bool signal = false, bool windy = false, int minQuality = 0)
        {
            if (ps == null) return null;
            var e = ps.GetComponent<FxEmitter>();
            if (e == null)
            {
                e = ps.gameObject.AddComponent<FxEmitter>();
                e._ps = ps;
                e._renderer = ps.GetComponent<ParticleSystemRenderer>();
                e._base = ps.emission.rateOverTime.constant;
            }
            e.Signal |= signal;
            e.Windy |= windy;
            e.MinQuality = Mathf.Max(e.MinQuality, minQuality);
            e.Join();
            e.Apply();
            return e;
        }

        /// <summary>O campo manda a fração (0 a 1) e se o desenho fica ligado.</summary>
        internal void SetScale(float scale, bool visible)
        {
            if (Fx.Quality < MinQuality) { scale = 0f; visible = false; }
            _scale = scale;
            if (_renderer != null && _renderer.enabled != visible) _renderer.enabled = visible;
            Apply();
        }

        private void Apply()
        {
            if (_ps == null) return;
            var rate = _base * Scale;
            if (Fx.Quality < MinQuality) rate = 0f;
            if (Mathf.Approximately(rate, _applied)) return;
            _applied = rate;
            var emission = _ps.emission;
            emission.rateOverTime = rate;
        }

        /// <summary>Vento (m/s) empurrando as partículas soltas; só nos emissores Windy.</summary>
        internal void SetWind(Vector3 wind)
        {
            if (!Windy || _ps == null) return;
            var force = _ps.forceOverLifetime;
            force.enabled = wind.sqrMagnitude > 0.0001f;
            force.space = ParticleSystemSimulationSpace.World;
            force.x = new ParticleSystem.MinMaxCurve(wind.x * WindPush);
            force.y = new ParticleSystem.MinMaxCurve(wind.y * WindPush);
            force.z = new ParticleSystem.MinMaxCurve(wind.z * WindPush);
        }

        private const float WindPush = 0.35f; // 1/s: em ~3 s a nuvem anda na velocidade do vento

        private void OnEnable() => Join();
        private void Start() => Join();

        // Entra no campo da raiz atual. No Start confere de novo: a peça pode ter sido pendurada no nível depois de criada.
        private void Join()
        {
            if (!isActiveAndEnabled) return;
            if (_field != null && _field.transform == transform.root) return;
            if (_field != null) _field.Remove(this);
            _field = FxField.For(transform);
            if (_field != null) _field.Add(this);
        }

        private void OnDisable()
        {
            if (_field != null) _field.Remove(this);
            _field = null;
        }
    }
}
