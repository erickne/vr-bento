using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// O que a criança vê de cada golpe: bolinhas de vida em cima da cabeça (aparecem no primeiro golpe),
    /// o vilão piscando e um empurrão para longe dela.
    /// </summary>
    public sealed class HealthView
    {
        private const float PipM = 0.2f;          // diâmetro da bolinha
        private const float GapM = 0.28f;         // distância entre bolinhas
        private const float AboveM = 0.35f;       // acima da cabeça
        private const float FlashS = 0.45f;
        private const float FlashHz = 14f;
        private const float KnockM = 1.4f;        // quanto voa para trás
        private const float KnockS = 0.25f;
        private const float LostScale = 0.55f;    // bolinha perdida fica pequena e cinza
        private static readonly Color FullColor = new Color(1f, 0.25f, 0.35f);
        private static readonly Color LostColor = new Color(0.35f, 0.35f, 0.4f);

        private readonly GameContext _game;
        private readonly Transform _self;
        private readonly Transform _blink;
        private readonly Transform _row;
        private readonly Transform[] _pips;
        private readonly Health _health;
        private readonly bool _moveRoot;
        private readonly Vector3 _blinkRest;
        private float _flash;
        private float _knock;
        private Vector3 _knockDir;

        /// <summary>Verdadeiro depois do primeiro golpe, quando as bolinhas aparecem.</summary>
        public bool PipsShown => _row.gameObject.activeSelf;
        /// <summary>Quantas bolinhas estão cheias.</summary>
        public int PipsFull { get; private set; }
        /// <summary>Verdadeiro enquanto pisca do golpe.</summary>
        public bool Flashing => _flash > 0f;
        /// <summary>Verdadeiro enquanto voa para trás.</summary>
        public bool Knocked => _knock > 0f;

        /// <summary>self: raiz do vilão; blink: o que pisca (o corpo); heightM: topo da cabeça.</summary>
        /// <summary>moveRoot falso: o empurrão é só do corpo (volta ao lugar), para não mudar o caminho dos vilões antigos.</summary>
        public HealthView(GameContext game, Transform self, Transform blink, Health health, float heightM, bool moveRoot = true)
        {
            _moveRoot = moveRoot;
            _blinkRest = blink != null ? blink.localPosition : Vector3.zero;
            _game = game;
            _self = self;
            _blink = blink;
            _health = health;
            _row = new GameObject("Health").transform;
            _row.SetParent(self, false);
            _row.localPosition = new Vector3(0f, heightM + AboveM, 0f);
            _pips = new Transform[health.Max];
            var start = -(health.Max - 1) * GapM * 0.5f;
            for (var i = 0; i < health.Max; i++)
                _pips[i] = Art.Part(PrimitiveType.Sphere, _row, new Vector3(start + i * GapM, 0f, 0f), Vector3.one * PipM, FullColor).transform;
            PipsFull = health.Max;
            _row.gameObject.SetActive(false);
        }

        /// <summary>Muda a altura das bolinhas (o chefão cresce, o "!" fica por cima).</summary>
        public void SetHeight(float heightM) => _row.localPosition = new Vector3(0f, heightM + AboveM, 0f);

        /// <summary>Levou um golpe que não foi o último: pisca, voa para longe de "from" e mostra a vida.</summary>
        public void Hurt(Vector3 from)
        {
            _row.gameObject.SetActive(true);
            Refresh();
            _flash = FlashS;
            _knock = KnockS;
            _knockDir = VillainMotion.Planar(_self.position - from);
            _knockDir = _knockDir.sqrMagnitude < 0.0001f ? -_self.forward : _knockDir.normalized;
        }

        /// <summary>Some com as bolinhas (indo para a mochila).</summary>
        public void Hide()
        {
            _row.gameObject.SetActive(false);
            _flash = 0f;
            _knock = 0f;
            if (_blink != null) _blink.gameObject.SetActive(true);
        }

        private void Refresh()
        {
            PipsFull = _health.Left;
            for (var i = 0; i < _pips.Length; i++)
            {
                var full = i < _health.Left;
                _pips[i].localScale = Vector3.one * (PipM * (full ? 1f : LostScale));
                _pips[i].GetComponent<Renderer>().sharedMaterial = Art.Paint(full ? FullColor : LostColor);
            }
        }

        /// <summary>Um quadro: pisca, empurra e vira as bolinhas para a câmera. ignore: o corpo da criança.</summary>
        public void Tick(float dt, Transform ignore)
        {
            if (_flash > 0f)
            {
                _flash -= dt;
                var on = _flash <= 0f || Mathf.Repeat(_flash * FlashHz, 1f) > 0.5f;
                if (_blink != null && _blink.gameObject.activeSelf != on) _blink.gameObject.SetActive(on);
            }
            if (_knock > 0f && !_moveRoot)
            {
                _knock -= dt;
                var k = Mathf.Sin(Mathf.Clamp01(1f - _knock / KnockS) * Mathf.PI) * KnockM * 0.5f;
                if (_blink != null) _blink.localPosition = _blinkRest + _self.InverseTransformDirection(_knockDir) * k + Vector3.up * k * 0.4f;
                if (_knock <= 0f && _blink != null) _blink.localPosition = _blinkRest;
            }
            else if (_knock > 0f)
            {
                _knock -= dt;
                var turn = _self.rotation;
                var next = _self.position + _knockDir * (KnockM / KnockS * dt);
                if (!BaddieMotion.Blocked(_self.position, _knockDir, KnockM / KnockS * dt + 0.3f, ignore, out _))
                    VillainMotion.TryStep(_self, next, _knockDir, dt, ignore);
                _self.rotation = turn;   // voa de costas, sem virar
            }
            if (_row.gameObject.activeSelf && _game.Camera != null)
            {
                var f = _game.Camera.PlanarForward;
                if (f.sqrMagnitude > 0.0001f) _row.rotation = Quaternion.LookRotation(f, Vector3.up);
            }
        }
    }
}
