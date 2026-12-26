using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Elevador de plataforma com corda e contrapeso à mostra: parado embaixo ou em cima, leva a criança ao outro andar
    /// quando ela fica nele um instante, e vem buscar quando ela espera no ponto de chamada do outro andar.
    /// Entra-se por +z embaixo e sai-se por -z em cima. Args: h (m), w, d (m), look.
    /// </summary>
    public sealed class Lift : CastlePiece
    {
        /// <summary>Velocidade da plataforma, em m/s.</summary>
        public const float SpeedMps = 1.6f;
        /// <summary>Tempo parado em cima da plataforma (ou no ponto de chamada) antes de andar, em segundos.</summary>
        public const float WaitSeconds = 0.7f;
        private const float CallRadiusM = 1.6f;   // raio do ponto de chamada
        private const float DeckThickM = 0.25f;
        private const float LiftVolume = 0.45f;
        private const float OnTopSlackM = 0.35f;  // altura do pé acima do tampo que ainda conta como "em cima"

        private Transform _deck, _weight, _rope, _ropeWeight, _wheel;
        private float _h, _w, _d, _y, _target, _wait;
        private float _ropeTop;

        /// <summary>Altura atual do tampo (0 embaixo, h em cima), no espaço da peça.</summary>
        public float Height => _y;
        /// <summary>Altura de cima, em metros.</summary>
        public float Rise => _h;

        protected override string DefaultLook => "wood";

        protected override void Make(Params args)
        {
            _h = Mathf.Max(2f, args.GetFloat("h", 2f * CastleKit.StoreyM));
            _w = Mathf.Max(1.6f, args.GetFloat("w", 2.4f));
            _d = Mathf.Max(1.6f, args.GetFloat("d", 2.4f));
            _ropeTop = _h + 2.6f;
            var half = _w * 0.5f + 0.15f;
            foreach (var x in new[] { -half, half })
            {
                Site.Block(new Vector3(x, _ropeTop * 0.5f, 0f), new Vector3(0.25f, _ropeTop, 0.25f), Style.Wood);
                Site.Cube(new Vector3(x, _ropeTop * 0.5f, _d * 0.5f - 0.1f), new Vector3(0.08f, _ropeTop, 0.08f), Style.Trim);
            }
            Site.Block(new Vector3(0f, _ropeTop, 0f), new Vector3(_w + 0.6f, 0.3f, 0.3f), Style.Wood);
            _wheel = new GameObject("Wheel").transform;
            _wheel.SetParent(Site.Live, false);
            _wheel.localPosition = new Vector3(0f, _ropeTop + 0.35f, 0f);
            Art.Part(PrimitiveType.Cylinder, _wheel, Vector3.zero, new Vector3(0.9f, 0.08f, 0.9f), Style.Metal).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Art.Part(PrimitiveType.Cube, _wheel, Vector3.zero, new Vector3(0.2f, 0.8f, 0.1f), Style.Trim);

            _deck = new GameObject("Deck").transform;
            _deck.SetParent(transform, false);
            // Cartão 114: o desenho do piso sobe 3,5 cm sobre o colisor: parado embaixo, rente ao chão, o topo brigava com o terreno.
            Art.Part(PrimitiveType.Cube, _deck, Vector3.up * (-DeckThickM * 0.5f + 0.0175f), new Vector3(_w, DeckThickM + 0.035f, _d), Style.Wood);
            Art.Part(PrimitiveType.Cube, _deck, new Vector3(0f, 0.02f, 0f), new Vector3(_w * 0.7f, 0.04f, _d * 0.7f), Style.Trim);
            foreach (var x in new[] { -_w * 0.5f + 0.1f, _w * 0.5f - 0.1f })
                Art.Part(PrimitiveType.Cube, _deck, new Vector3(x, 0.5f, 0f), new Vector3(0.1f, 1f, _d), Style.Metal).AddComponent<BoxCollider>();   // grade lateral segura
            Art.Part(PrimitiveType.Cube, _deck, new Vector3(0f, 1f, 0f), new Vector3(_w, 0.08f, 0.08f), Style.Metal);
            var box = _deck.gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up * (-DeckThickM * 0.5f + 0.0175f);   // cartão 114: o colisor sobe com o desenho
            box.size = new Vector3(_w, DeckThickM + 0.035f, _d);
            _deck.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            Site.Colliders++;

            _rope = Rope("Rope", Vector3.zero);
            _weight = new GameObject("Counterweight").transform;
            _weight.SetParent(Site.Live, false);
            Art.Part(PrimitiveType.Cube, _weight, Vector3.zero, new Vector3(0.6f, 0.9f, 0.4f), Style.Metal);
            _ropeWeight = Rope("RopeWeight", Vector3.zero);
            Apply();

            Site.Pad(new Vector3(0f, 0.02f, _d * 0.5f + 1f), _w, 2f, "liftbottom");
            Site.Link(new Vector3(0f, 0f, _d * 0.5f + 0.7f), new Vector3(0f, _h, -_d * 0.5f - 0.7f), true, "lift");
            Site.Walk(new Vector3(0f, 0f, _d * 0.5f + 1.5f));
            Site.Walk(new Vector3(0f, 0f, 0f));
        }

        private Transform Rope(string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(Site.Live, false);
            Art.Part(PrimitiveType.Cube, t, new Vector3(0f, -0.5f, 0f), new Vector3(0.06f, 1f, 0.06f), new Color(0.85f, 0.75f, 0.5f));
            return t;
        }

        private bool PlayerOnDeck()
        {
            if (Player == null || !Player.Grounded) return false;
            var local = _deck.InverseTransformPoint(Player.Body.position);
            return Mathf.Abs(local.x) <= _w * 0.5f && Mathf.Abs(local.z) <= _d * 0.5f && local.y > -0.15f && local.y < OnTopSlackM;
        }

        private bool PlayerWaiting(float y, float z)
        {
            if (Player == null || !Player.Grounded) return false;
            var at = transform.TransformPoint(new Vector3(0f, y, z));
            var feet = Player.Body.position;
            return Mathf.Abs(feet.y - at.y) < 0.6f && new Vector2(feet.x - at.x, feet.z - at.z).magnitude < CallRadiusM;
        }

        private void Update()
        {
            var moving = !Mathf.Approximately(_y, _target);
            if (!moving)
            {
                var atTop = _y > _h * 0.5f;
                var want = PlayerOnDeck()
                    || (atTop && PlayerWaiting(0f, _d * 0.5f + 1f))
                    || (!atTop && PlayerWaiting(_h, -_d * 0.5f - 1f));
                _wait = want ? _wait + Time.deltaTime : 0f;
                if (_wait >= WaitSeconds)
                {
                    _target = atTop ? 0f : _h; _wait = 0f;
                    Game.Audio.Play(Cue.Lift, _deck.position, LiftVolume);   // elevador saiu: "vuum" de corda e roda
                }
                return;
            }
            var carry = PlayerOnDeck();
            var before = _deck.position;
            _y = Mathf.MoveTowards(_y, _target, SpeedMps * Time.deltaTime);
            Apply();
            if (carry)
            {
                Player.Body.position += _deck.position - before;
                Physics.SyncTransforms();
            }
            _wheel.localRotation *= Quaternion.Euler(SpeedMps * Time.deltaTime * 140f * Mathf.Sign(_target - _y), 0f, 0f);
        }

        private void Apply()
        {
            _deck.localPosition = Vector3.up * _y;
            var weightY = Mathf.Lerp(_h + 1.2f, 0.6f, _y / _h);
            _weight.localPosition = new Vector3(_w * 0.5f + 0.55f, weightY, 0f);
            Stretch(_rope, new Vector3(0f, _ropeTop, 0f), _y + 1f);
            Stretch(_ropeWeight, new Vector3(_w * 0.5f + 0.55f, _ropeTop, 0f), weightY + 0.45f);
        }

        private static void Stretch(Transform rope, Vector3 top, float bottomY)
        {
            rope.localPosition = top;
            rope.localScale = new Vector3(1f, Mathf.Max(0.05f, top.y - bottomY), 1f);
        }
    }
}
