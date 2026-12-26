using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Guarda-chuva: no ar, segurar o botão de usar abre o guarda-chuva e a criança desce devagarinho, com controle
    /// para atravessar um vão. Aguenta uns segundos aberto por voo e fecha sozinho; no chão volta a ficar pronto.
    /// </summary>
    public sealed class UmbrellaTool : MonoBehaviour
    {
        public const string Name = "umbrella";
        public const float OpenS = 4f;               // segundos aberto por voo (uns 9 m de descida: atravessa um vão, não a fase)
        public const float FallMps = 2.2f;           // velocidade de descida com ele aberto
        public const float OpenGravity = 0.12f;      // gravidade com ele aberto
        public const float GroundRefillPerS = 2f;    // no chão volta a ficar pronto em meio segundo
        private const float BrakeRise = 0.01f;       // pedido mínimo de subida: o motor freia a queda até quase parar
        private static readonly Vector3 HandOffset = new Vector3(0.2f, 0.9f, 0.1f);
        private static readonly Color Red = new Color(0.95f, 0.3f, 0.3f);
        private static readonly Color Cream = new Color(1f, 0.95f, 0.8f);
        private static readonly Color Wood = new Color(0.55f, 0.36f, 0.18f);

        private GameContext _game;
        private Transform _umbrella, _canopy;
        private bool _wasOpen;

        /// <summary>Segundos que o guarda-chuva ainda aguenta aberto neste voo.</summary>
        public float Left { get; private set; } = OpenS;
        /// <summary>Aberto neste quadro (a criança está descendo devagar).</summary>
        public bool Open { get; private set; }

        /// <summary>Liga o guarda-chuva à partida e registra o item no cinto.</summary>
        public static UmbrellaTool Attach(GameContext game, Transform parent)
        {
            var go = new GameObject("UmbrellaTool");
            go.transform.SetParent(parent, false);
            var tool = go.AddComponent<UmbrellaTool>();
            tool._game = game;
            game.Items.Register(Name, "umbrella");
            return tool;
        }

        private void OnDestroy()
        {
            if (_umbrella != null) Destroy(_umbrella.gameObject);
        }

        private void Update()
        {
            var player = _game?.Player;
            Open = false;
            if (player == null || player.Body == null) return;
            var inHand = _game.Items.InHand(Name);
            var dt = Time.deltaTime;
            var wasFull = Left >= OpenS;
            if (player.Grounded) Left = Mathf.Min(OpenS, Left + GroundRefillPerS * OpenS * dt);

            if (inHand && !player.Grounded && !player.Frozen && !player.Held && _game.Input != null
                && _game.Input.Frame.UseHeld && Left > 0f && player.Velocity.y <= 0.5f)
            {
                Open = true;
                Left = Mathf.Max(0f, Left - dt);
                player.RequestGravity(OpenGravity);
                // Caindo mais rápido que o guarda-chuva deixa: o pedido mínimo de subida faz o motor frear.
                if (player.Velocity.y < -FallMps) player.RequestRise(BrakeRise);
            }
            if (Open && !_wasOpen)
            {
                _game.Audio.Play(Cue.Whoosh, player.Center, 0.7f);
                _game.Events.Publish(new ToolUsed { Tool = Name, Origin = player.Center, Direction = Vector3.down });
            }
            // Tocou no chão (ou sem fôlego): "nada aqui", o guarda-chuva só abre caindo.
            else if (inHand && !Open && _game.Input != null && _game.Input.Frame.UsePressed && !player.Frozen && (player.Grounded || Left <= 0f))
                ToyTargets.NothingHere(_game, player.Center);
            _wasOpen = Open;
            // O anel em volta do ícone mostra quanto ele ainda aguenta aberto.
            if (inHand && !(wasFull && Left >= OpenS))
                _game.Events.Publish(new ToolRecharge { Tool = Name, Left = 1f - Left / OpenS });
            Draw(player.Body, inHand);
        }

        private void Draw(Transform body, bool inHand)
        {
            if (!inHand && _umbrella == null) return;
            EnsureUmbrella(body);
            _umbrella.gameObject.SetActive(inHand);
            if (!inHand) return;
            // Fechado: fino e encostado no ombro. Aberto: cúpula larga em cima da cabeça.
            var target = Open ? 1f : 0.18f;
            var now = Mathf.MoveTowards(_canopy.localScale.x, target, Time.deltaTime * 6f);
            _canopy.localScale = new Vector3(now, Mathf.Lerp(1.5f, 1f, now), now);
            _umbrella.localPosition = Vector3.Lerp(HandOffset, new Vector3(0f, 1.25f, 0.05f), Mathf.InverseLerp(0.18f, 1f, now));
        }

        // O guarda-chuva na mão da criança (filho do corpo, vira junto).
        private void EnsureUmbrella(Transform body)
        {
            if (_umbrella != null && _umbrella.parent == body) return;
            if (_umbrella != null) Destroy(_umbrella.gameObject);
            _umbrella = new GameObject("UmbrellaInHand").transform;
            _umbrella.SetParent(body, false);
            _umbrella.localPosition = HandOffset;
            _canopy = BuildUmbrella(_umbrella);
        }

        /// <summary>O guarda-chuva inteiro (cabo, gancho, copa e gomos); devolve a copa. Também é o modelo da peça achada na fase.</summary>
        internal static Transform BuildUmbrella(Transform umbrella)
        {
            Art.Soft(RoundMesh.Capsule(0.018f, 0.75f), umbrella, Vector3.zero, Wood);
            var hook = Art.Soft(RoundMesh.Torus(0.05f, 0.018f, 10, 6), umbrella, new Vector3(0.05f, 0f, 0f), Wood);
            hook.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var canopy = new GameObject("Canopy").transform;
            canopy.SetParent(umbrella, false);
            canopy.localPosition = new Vector3(0f, 0.62f, 0f);
            canopy.localScale = new Vector3(0.18f, 1.5f, 0.18f);
            Art.Soft(RoundMesh.Dome(0.72f, 0.3f), canopy, Vector3.zero, Red);
            // Gomos claros em volta da borda e a ponteira em cima.
            for (var i = 0; i < 8; i++)
            {
                var a = i * Mathf.PI / 4f;
                Art.Part(PrimitiveType.Sphere, canopy, new Vector3(Mathf.Cos(a) * 0.68f, 0.01f, Mathf.Sin(a) * 0.68f), Vector3.one * 0.11f, i % 2 == 0 ? Cream : Red);
            }
            Art.Soft(RoundMesh.Capsule(0.025f, 0.12f), canopy, new Vector3(0f, 0.28f, 0f), Cream);
            return canopy;
        }
    }
}
