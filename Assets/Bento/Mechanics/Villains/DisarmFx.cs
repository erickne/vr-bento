using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// O show do ímã num vilão de casco ou escudo (cartão 111): a peça sai voando em arco até o ímã da criança e pousa
    /// perto dela, o bicho cai tonto (de costas, se for o caranguejo) com estrelinhas, uma bota com seta pisca em cima
    /// ("pise em mim") rodeada de bolinhas que acabam (o tempo que falta) e, no fim, a peça pula de volta e encaixa.
    /// Tudo é visual: quem decide o tempo é o Baddie (DisarmLeft).
    /// </summary>
    public sealed class DisarmFx : MonoBehaviour
    {
        /// <summary>Estado do show: a peça indo, parada no chão ou voltando.</summary>
        public enum Stage { Idle, Away, Resting, Back }

        public const float FlyOffS = 0.7f;        // s da peça até o ímã
        public const float DropS = 0.45f;         // s do ímã até o chão
        public const float FlyBackS = 0.6f;       // s da volta (começa com este tanto de tempo faltando)
        private const float ArcM = 1.8f;          // m de altura do arco
        private const float LandSideM = 1.4f;     // m do pouso, ao lado da criança
        private const float DizzyInS = 0.35f;     // s para virar de costas / começar a balançar
        private const float DizzyOutS = 0.5f;     // s para levantar antes de o casco voltar
        private const float WobbleDeg = 9f;
        private const float WobbleHz = 1.6f;
        private const int Dots = 12;              // bolinhas do anel de tempo
        private const float RingM = 0.62f;
        private const float CueAboveM = 1.35f;    // a bota fica acima da cabeça
        private const float CueIconM = 0.85f;
        private const float StarOrbitM = 0.55f;
        private const int Stars = 3;
        private const float WarnTickEveryS = 0.5f;
        private const float WarnFromS = 1.6f;
        private static readonly Color Green = new Color(0.3f, 0.9f, 0.4f);
        private static readonly Color Yellow = new Color(1f, 0.85f, 0.2f);
        private static readonly Color Red = new Color(1f, 0.3f, 0.3f);
        private static readonly Color ArrowColor = new Color(1f, 0.85f, 0.1f);
        private static readonly Color Dust = new Color(0.85f, 0.8f, 0.7f);

        private Baddie _owner;
        private GameContext _game;
        private Transform _pose, _piece, _clone, _cue, _stars, _arrow, _boots;
        private SpriteRenderer[] _dots, _starSprites;
        private float _height;
        private bool _flip;
        private float _t, _total, _stageT, _tickT;
        private Vector3 _from, _to, _land;
        private Vector3 _pieceScale;
        private bool _genericPiece;
        private Quaternion _spin;

        /// <summary>Em que ponto do show está.</summary>
        public Stage Current { get; private set; } = Stage.Idle;
        /// <summary>A peça que voa (cópia do casco) enquanto o show roda; nulo fora disso.</summary>
        public Transform FlyingPiece => _clone;
        /// <summary>A bota de "pise aqui" está à vista.</summary>
        public bool CueShown => _cue != null && _cue.gameObject.activeSelf;
        /// <summary>Quantas bolinhas do anel de tempo ainda estão acesas.</summary>
        public int DotsLit
        {
            get
            {
                var n = 0;
                if (_dots != null) foreach (var d in _dots) if (d != null && d.gameObject.activeSelf) n++;
                return n;
            }
        }

        /// <summary>Liga o show (ou só estende, se já está rodando). piece pode ser nulo: aí a peça é um escudo qualquer.</summary>
        public void Begin(Baddie owner, GameContext game, Transform pose, Transform piece, float heightM, bool flip)
        {
            _owner = owner; _game = game; _pose = pose; _height = Mathf.Max(0.5f, heightM); _flip = flip;
            if (Current != Stage.Idle) { _total = Mathf.Max(_total, owner.DisarmLeft); return; }
            _total = Mathf.Max(0.1f, owner.DisarmLeft);
            _t = 0f; _stageT = 0f; _tickT = 0f;
            _piece = piece;
            BuildPiece();
            BuildCue();
            var player = game.Player;
            var hand = player.Center + Vector3.up * 0.15f + Flat(player.Body.forward) * 0.35f;
            _from = _clone.position;
            _to = hand;
            _land = LandingSpot(player);
            Current = Stage.Away;
            game.Audio.Play(Cue.Whoosh, _from, 0.8f);
            game.Audio.Play(Cue.VillainDizzy, owner.transform.position, 0.8f);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }

        // Pouso ao lado da criança, do lado do bicho, no chão de verdade (ou na altura dos pés).
        private Vector3 LandingSpot(IPlayer player)
        {
            var feet = player.Body.position;
            var toOwner = Flat(_owner.transform.position - feet);
            var side = Vector3.Cross(Vector3.up, toOwner);
            var at = feet + toOwner * (LandSideM * 0.6f) + side * LandSideM * 0.6f;
            var y = feet.y;
            if (Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore)) y = hit.point.y;
            at.y = y + 0.18f;
            return at;
        }

        // A peça que voa é uma cópia do casco (o original some até o fim) ou um escudinho genérico.
        private void BuildPiece()
        {
            var root = _game.LevelRoot != null ? _game.LevelRoot : _owner.transform.parent;
            if (_piece != null)
            {
                var copy = Instantiate(_piece.gameObject);
                _clone = copy.transform;
                _clone.SetParent(root, true);
                _clone.SetPositionAndRotation(_piece.position, _piece.rotation);
                _clone.localScale = _piece.lossyScale;
                _pieceScale = _clone.localScale;
                copy.SetActive(true);
                _piece.gameObject.SetActive(false);
                _genericPiece = false;
            }
            else
            {
                _clone = new GameObject("GuardPiece").transform;
                _clone.SetParent(root, true);
                _clone.position = _owner.ToyCenter + Vector3.up * 0.2f;
                Art.Part(PrimitiveType.Sphere, _clone, Vector3.zero, new Vector3(0.9f, 0.7f, 0.2f), new Color(0.6f, 0.62f, 0.7f));
                Art.Part(PrimitiveType.Sphere, _clone, new Vector3(0f, 0f, 0.08f), new Vector3(0.3f, 0.3f, 0.12f), new Color(1f, 0.82f, 0.15f));
                _pieceScale = Vector3.one;
                _genericPiece = true;
            }
            _spin = Random.rotationUniform;
        }

        // Em cima da cabeça: bota piscando, seta para baixo e o anel de bolinhas; estrelinhas rodando na cabeça.
        private void BuildCue()
        {
            if (_cue == null)
            {
                _cue = new GameObject("StompCue").transform;
                _cue.SetParent(_owner.transform, false);
                _boots = new GameObject("Boots").transform;
                _boots.SetParent(_cue, false);
                var boots = _boots.gameObject.AddComponent<SpriteRenderer>();
                boots.sprite = Icons.Get("springboots");
                var px = boots.sprite != null ? boots.sprite.bounds.size.x : 1f;
                _boots.localScale = Vector3.one * (CueIconM / Mathf.Max(0.01f, px));
                boots.sortingOrder = 50;
                _arrow = new GameObject("Arrow").transform;
                _arrow.SetParent(_cue, false);
                var head = Art.Cone(_arrow, new Vector3(0f, 0.2f, 0f), new Vector3(0.55f, 0.45f, 0.55f), ArrowColor);
                head.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
                Art.Part(PrimitiveType.Cylinder, _arrow, new Vector3(0f, 0.55f, 0f), new Vector3(0.2f, 0.22f, 0.2f), ArrowColor);
                _dots = new SpriteRenderer[Dots];
                for (var i = 0; i < Dots; i++)
                {
                    var d = new GameObject("Dot" + i).AddComponent<SpriteRenderer>();
                    d.transform.SetParent(_cue, false);
                    d.sprite = Icons.Get("circle");
                    d.transform.localScale = Vector3.one * 0.1f;
                    var a = Mathf.PI * 2f * i / Dots;
                    d.transform.localPosition = new Vector3(Mathf.Sin(a) * RingM, Mathf.Cos(a) * RingM, -0.01f);   // a 0 fica em cima, sentido horário
                    d.sortingOrder = 51;
                    _dots[i] = d;
                }
                _stars = new GameObject("DizzyStars").transform;
                _stars.SetParent(_owner.transform, false);
                _starSprites = new SpriteRenderer[Stars];
                for (var i = 0; i < Stars; i++)
                {
                    var s = new GameObject("Star" + i).AddComponent<SpriteRenderer>();
                    s.transform.SetParent(_stars, false);
                    s.sprite = Icons.Get("star");
                    var spx = s.sprite != null ? s.sprite.bounds.size.x : 1f;
                    s.transform.localScale = Vector3.one * (0.3f / Mathf.Max(0.01f, spx));
                    s.sortingOrder = 50;
                    _starSprites[i] = s;
                }
            }
            _cue.gameObject.SetActive(true);
            _stars.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (Current == Stage.Idle || _owner == null) return;
            var dt = Time.deltaTime;
            _t += dt;
            _stageT += dt;
            var left = _owner.DisarmLeft;
            Dizzy(left);
            UpdateCue(left);
            UpdatePiece(left);
            Ticks(left, dt);
        }

        // Bicho de costas (ou balançando), girando em torno do meio do corpo, de volta ao normal no fim.
        private void Dizzy(float left)
        {
            if (_pose == null) return;
            var w = Mathf.SmoothStep(0f, 1f, Mathf.Min(_t / DizzyInS, left / DizzyOutS));
            var wobble = Mathf.Sin(_t * WobbleHz * Mathf.PI * 2f) * WobbleDeg * w;
            var rot = Quaternion.Euler(0f, 0f, (_flip ? 180f * w : 0f) + wobble);
            var pivot = Vector3.up * (_height * 0.35f);
            _pose.localRotation = rot;
            _pose.localPosition = pivot - rot * pivot;
        }

        private void UpdateCue(float left)
        {
            var cam = _game.Camera != null && _game.Camera.Camera != null ? _game.Camera.Camera.transform : null;
            var frac = Mathf.Clamp01(left / _total);
            _cue.localPosition = Vector3.up * (_height + CueAboveM);
            var pulse = 1f + 0.16f * Mathf.Sin(Time.time * 2.6f * Mathf.PI * 2f);
            _boots.localScale = Vector3.one * (CueIconM / Mathf.Max(0.01f, _boots.GetComponent<SpriteRenderer>().sprite.bounds.size.x)) * pulse;
            _boots.localPosition = Vector3.zero;
            _arrow.localPosition = new Vector3(0f, -0.95f - Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.22f, 0f);
            // Bolinhas: acesas pelo tempo que falta, verde, depois amarelo, depois vermelho piscando no fim.
            var lit = Mathf.CeilToInt(frac * Dots);
            var color = frac > 0.45f ? Green : frac > 0.22f ? Yellow : Red;
            var blink = left < WarnFromS && Mathf.Repeat(Time.time * 4f, 1f) < 0.5f;
            for (var i = 0; i < Dots; i++)
            {
                var on = i < lit;
                if (_dots[i].gameObject.activeSelf != on) _dots[i].gameObject.SetActive(on);
                _dots[i].color = blink ? Color.white : color;
            }
            _stars.localPosition = Vector3.up * (_height + 0.15f);
            for (var i = 0; i < Stars; i++)
            {
                var a = (Time.time * 3.2f + i * Mathf.PI * 2f / Stars);
                var star = _starSprites[i].transform;
                star.localPosition = new Vector3(Mathf.Cos(a) * StarOrbitM, Mathf.Sin(a * 2f) * 0.06f, Mathf.Sin(a) * StarOrbitM);
                if (cam != null) star.rotation = cam.rotation;
            }
            if (cam != null) _cue.rotation = cam.rotation;
        }

        private void UpdatePiece(float left)
        {
            if (_clone == null) return;
            switch (Current)
            {
                case Stage.Away:
                {
                    var k = Mathf.Clamp01(_stageT / FlyOffS);
                    // O ímã segue a criança enquanto a peça voa.
                    _to = _game.Player.Center + Vector3.up * 0.15f + Flat(_game.Player.Body.forward) * 0.35f;
                    _clone.position = Arc(_from, _to, ArcM, k);
                    Tumble(540f);
                    if (k >= 1f) { Current = Stage.Resting; _stageT = 0f; _from = _clone.position; }
                    break;
                }
                case Stage.Resting:
                {
                    // Primeiro cai do ímã até o chão, quicando; depois fica deitada, parada.
                    var k = Mathf.Clamp01(_stageT / DropS);
                    if (k < 1f)
                    {
                        _clone.position = Arc(_from, _land, 0.5f, k);
                        Tumble(360f * (1f - k));
                        if (_stageT + Time.deltaTime >= DropS) Landed();
                    }
                    else _clone.position = _land + Vector3.up * (Mathf.Abs(Mathf.Sin(_stageT * 9f)) * 0.04f * Mathf.Exp(-(_stageT - DropS) * 3f));
                    if (left <= FlyBackS) StartBack();
                    break;
                }
                case Stage.Back:
                {
                    var k = Mathf.Clamp01(_stageT / Mathf.Max(0.05f, FlyBackS));
                    var target = _piece != null ? _piece.position : _owner.ToyCenter + Vector3.up * 0.2f;
                    _clone.position = Arc(_from, target, 1.2f, k);
                    _clone.rotation = Quaternion.Slerp(_clone.rotation, _piece != null ? _piece.rotation : _clone.rotation, k);
                    Tumble(360f * (1f - k));
                    if (k >= 1f || left <= 0f) Finish();
                    break;
                }
            }
        }

        private void Tumble(float degPerS) => _clone.rotation = Quaternion.AngleAxis(degPerS * Time.deltaTime, _spin * Vector3.up) * _clone.rotation;

        private static Vector3 Arc(Vector3 a, Vector3 b, float height, float k) =>
            Vector3.Lerp(a, b, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * height);

        private void Landed()
        {
            _game.Audio.Play(Cue.PartFall, _land, 0.9f);
            Burst.Play(_game.LevelRoot, _land, Dust, 8, 2f, 0.5f, 0.14f, 6f, true);
            _clone.rotation = Quaternion.Euler(80f, Random.Range(0f, 360f), 0f);
        }

        private void StartBack()
        {
            Current = Stage.Back;
            _stageT = 0f;
            _from = _clone.position;
            _game.Audio.Play(Cue.Spring, _from, 0.7f);
        }

        // O casco encaixa de volta com um estalo; se o ímã pegou de novo no meio da volta, recomeça o show.
        private void Finish()
        {
            var again = _owner != null && _owner.DisarmLeft > 0.2f;
            if (_piece != null) _piece.gameObject.SetActive(true);
            if (_clone != null) Destroy(_clone.gameObject);
            _clone = null;
            if (_owner != null)
            {
                _game.Audio.Play(Cue.Clank, _owner.transform.position, 0.9f);
                Burst.Play(_owner.transform.parent, _owner.ToyCenter, Dust, 8, 2.5f, 0.5f, 0.14f, 6f);
            }
            if (_pose != null) { _pose.localRotation = Quaternion.identity; _pose.localPosition = Vector3.zero; }
            if (_cue != null) _cue.gameObject.SetActive(false);
            if (_stars != null) _stars.gameObject.SetActive(false);
            Current = Stage.Idle;
            if (again && _piece != null) Begin(_owner, _game, _pose, _piece, _height, _flip);
        }

        // Os últimos segundos têm tique-taque: dá tempo de pisar.
        private void Ticks(float left, float dt)
        {
            if (left > WarnFromS || Current == Stage.Idle) return;
            _tickT -= dt;
            if (_tickT > 0f) return;
            _tickT = WarnTickEveryS;
            _game.Audio.Play(Cue.Tick, _owner.transform.position + Vector3.up * _height, 0.6f);
        }

        private void OnDestroy()
        {
            if (_clone != null) Destroy(_clone.gameObject);
            if (_cue != null) Destroy(_cue.gameObject);
            if (_stars != null) Destroy(_stars.gameObject);
        }
    }
}
