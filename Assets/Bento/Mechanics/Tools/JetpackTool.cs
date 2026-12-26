using System;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Mochila a jato do cinto: com ela na mão, segurar o botão de usar empurra para cima enquanto houver combustível;
    /// soltar no ar faz cair devagar, com controle. Enche devagar no chão e rápido no posto (fuelpad).
    /// Só existe nas fases com "items": ["jetpack"]; a mochila da historinha 2 (Jetpack) é outra peça.
    /// </summary>
    public sealed class JetpackTool : MonoBehaviour
    {
        public const string Name = "jetpack";
        public const float TankS = 2.5f;             // segundos de jato com o tanque cheio
        public const float RiseMps = 4.5f;           // velocidade de subida com o jato
        public const float MaxHeightM = 7f;          // teto acima do chão de onde decolou
        public const float MaxAirS = 6f;             // teto de tempo no ar com o jato (depois só plana)
        public const float GroundRefillPerS = 0.4f;  // enche devagar pisando no chão (fração do tanque por segundo)
        public const float FallGravity = 0.45f;      // gravidade ao soltar no ar: cai devagar
        private const float PuffEveryS = 0.22f;      // fumacinha e som enquanto o jato sopra
        /// <summary>No óculos todo toque é pulo: segurar o toque no ar por este tempo (s) liga o jato.</summary>
        public const float GogglesJetDelayS = 0.25f;
        /// <summary>Marca no inventário (vai no save) de quem já usou o jato uma vez: a dica some para sempre.</summary>
        public const string TipKind = "tip:jetpack";
        /// <summary>Tempo (s) da dica de primeiro uso em cada fase, até a criança usar o jato.</summary>
        public const float PromptS = 12f;
        private const float PromptAboveHeadM = 2.3f;  // terceira pessoa: em cima da cabeça
        private const float PromptAheadM = 2.2f;      // primeira pessoa e óculos: na frente dos olhos
        private const float PromptEyeM = 1.5f;
        private const float PromptIconM = 0.7f;
        private const float PromptBobM = 0.25f;
        private const float PromptBobHz = 1.6f;
        private static readonly Color PromptArrow = new Color(1f, 0.85f, 0.1f);
        private static readonly Vector3 BackOffset = new Vector3(0f, 0.85f, -0.32f);
        private static readonly Color White = new Color(0.95f, 0.95f, 0.97f);
        private static readonly Color Gray = new Color(0.45f, 0.47f, 0.52f);
        private static readonly Color Stripe = new Color(0.2f, 0.6f, 1f);
        private static readonly Color FlameOuter = new Color(1f, 0.55f, 0.1f);
        private static readonly Color FlameInner = new Color(1f, 0.92f, 0.4f);
        private static readonly Color Smoke = new Color(0.85f, 0.85f, 0.88f);

        private GameContext _game;
        private Transform _pack, _flames, _gauge, _prompt;
        private float _promptLeft = PromptS;
        private IDisposable _grantSub;
        private float _groundY;
        private float _airTime;
        private float _puff;
        private bool _flew;                          // usou o jato desde a última vez no chão
        private IDisposable _fuelSub;

        /// <summary>Segundos de jato que restam no tanque.</summary>
        public float Fuel { get; private set; } = TankS;
        /// <summary>O jato está soprando neste quadro.</summary>
        public bool Firing { get; private set; }
        /// <summary>A queda lenta está ligada neste quadro.</summary>
        public bool Gliding { get; private set; }
        /// <summary>A dica de primeiro uso (ícone da mochila e seta para cima) está à vista.</summary>
        public bool PromptShown => _prompt != null && _prompt.gameObject.activeSelf;

        /// <summary>Liga a mochila à partida e registra o item no cinto.</summary>
        public static JetpackTool Attach(GameContext game, Transform parent)
        {
            var go = new GameObject("JetpackTool");
            go.transform.SetParent(parent, false);
            var tool = go.AddComponent<JetpackTool>();
            tool._game = game;
            game.Items.Register(Name, "jetpack");
            // O posto de combustível (fuelpad) publica este sinal: enche rápido.
            tool._fuelSub = game.Events.Subscribe<Signal>(e => { if (e.Name == Jetpack.FuelSignal) tool.Fuel = TankS; });
            // Acabou de achar a mochila: a dica de uso aparece de novo, cheia.
            tool._grantSub = game.Events.Subscribe<ItemGranted>(e => { if (e.Item == Name) tool._promptLeft = PromptS; });
            return tool;
        }

        private void OnDestroy()
        {
            _fuelSub?.Dispose();
            _grantSub?.Dispose();
            if (_pack != null) Destroy(_pack.gameObject);
            if (_prompt != null) Destroy(_prompt.gameObject);
        }

        private void Update()
        {
            var player = _game?.Player;
            Firing = false;
            Gliding = false;
            if (player == null || player.Body == null) return;
            var inHand = _game.Items.InHand(Name);
            EnsurePack(player.Body);
            _pack.gameObject.SetActive(inHand);
            var dt = Time.deltaTime;

            if (player.Grounded)
            {
                _groundY = player.Body.position.y;
                _airTime = 0f;
                _flew = false;
                Fuel = Mathf.Min(TankS, Fuel + GroundRefillPerS * TankS * dt);
            }
            else _airTime += dt;

            var wasFull = Fuel >= TankS;
            if (inHand && !player.Frozen && !player.Held && _game.Input != null)
            {
                var height = player.Body.position.y - _groundY;
                var frame = _game.Input.Frame;
                // No óculos não há botão de usar (todo toque é pulo): pular e continuar segurando no ar liga o jato.
                var goggles = _game.Camera != null && _game.Camera.Goggles;
                var held = frame.UseHeld || (goggles && frame.JumpHeld && !player.Grounded && _airTime >= GogglesJetDelayS);
                if (held && Fuel > 0f && height < MaxHeightM && _airTime < MaxAirS)
                {
                    player.RequestRise(RiseMps);
                    Fuel = Mathf.Max(0f, Fuel - dt);
                    Firing = true;
                    _flew = true;
                    if (_game.Inventory != null && _game.Inventory.Get(TipKind) == 0) _game.Inventory.Add(TipKind, 1);
                }
                else if (_flew && !player.Grounded)
                {
                    // Soltou (ou acabou o tanque, ou bateu no teto): desce devagar, dá para escolher onde cair.
                    player.RequestGravity(FallGravity);
                    Gliding = true;
                }
            }
            // O anel em volta do ícone faz de barra de combustível: cheio = tanque cheio.
            if (inHand && !(wasFull && Fuel >= TankS))
                _game.Events.Publish(new ToolRecharge { Tool = Name, Left = 1f - Fuel / TankS });
            Draw(dt);
            UpdatePrompt(player, inHand, dt);
        }

        private void Draw(float dt)
        {
            _flames.gameObject.SetActive(Firing);
            if (Firing)
            {
                _flames.localScale = new Vector3(1f, 0.8f + 0.3f * Mathf.PerlinNoise(Time.time * 18f, 0f), 1f);
                _puff -= dt;
                if (_puff <= 0f)
                {
                    _puff = PuffEveryS;
                    var at = _pack.position + Vector3.down * 0.5f;
                    Burst.Play(_game.LevelRoot, at, Smoke, 4, 1.2f, 0.6f, 0.16f, -1.5f);
                    _game.Audio.Play(Cue.JetpackPuff, at, 0.6f);
                }
            }
            var level = Fuel / TankS;
            _gauge.localScale = new Vector3(0.08f, Mathf.Max(0.01f, 0.26f * level), 0.02f);
            _gauge.localPosition = new Vector3(0f, -0.18f + 0.13f * level, -0.105f);
        }

        // Dica sem texto do primeiro uso: o ícone da mochila com uma seta para cima, pulando, até a criança voar.
        private void UpdatePrompt(IPlayer player, bool inHand, float dt)
        {
            var want = inHand && _promptLeft > 0f && !player.Frozen && (_game.Inventory == null || _game.Inventory.Get(TipKind) == 0);
            if (!want)
            {
                if (_prompt != null && _prompt.gameObject.activeSelf) _prompt.gameObject.SetActive(false);
                return;
            }
            _promptLeft -= dt;
            EnsurePrompt();
            if (!_prompt.gameObject.activeSelf) _prompt.gameObject.SetActive(true);
            var cam = _game.Camera;
            var bob = Mathf.Abs(Mathf.Sin(Time.time * PromptBobHz * Mathf.PI)) * PromptBobM;
            Vector3 at;
            if (cam != null && cam.FirstPerson)
            {
                var forward = cam.PlanarForward; forward.y = 0f;
                forward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
                at = player.Body.position + forward * PromptAheadM + Vector3.up * PromptEyeM;
            }
            else at = player.Body.position + Vector3.up * PromptAboveHeadM;
            _prompt.position = at + Vector3.up * bob;
            var view = cam?.Camera != null ? cam.Camera.transform.position : at - Vector3.forward;
            var away = _prompt.position - view; away.y = 0f;
            if (away.sqrMagnitude > 0.0001f) _prompt.rotation = Quaternion.LookRotation(away);
        }

        private void EnsurePrompt()
        {
            if (_prompt != null) return;
            _prompt = new GameObject("JetpackPrompt").transform;
            _prompt.SetParent(_game.LevelRoot != null ? _game.LevelRoot : transform, true);
            var icon = new GameObject("Icon").transform;
            icon.SetParent(_prompt, false);
            var sprite = icon.gameObject.AddComponent<SpriteRenderer>();
            sprite.sprite = Icons.Get(_game.Items.IconOf(Name));
            var px = sprite.sprite != null ? sprite.sprite.bounds.size.x : 1f;
            icon.localScale = Vector3.one * (PromptIconM / Mathf.Max(0.01f, px));
            // Seta para cima ao lado do ícone: "segure e suba".
            Art.Cone(_prompt, new Vector3(PromptIconM * 0.85f, 0.05f, 0f), new Vector3(0.35f, 0.4f, 0.35f), PromptArrow);
            Art.Part(PrimitiveType.Cylinder, _prompt, new Vector3(PromptIconM * 0.85f, -0.1f, 0f), new Vector3(0.14f, 0.15f, 0.14f), PromptArrow);
            _prompt.gameObject.SetActive(false);
        }

        /// <summary>O corpo da mochila (caixa, faixa, dois bocais e o medidor); devolve o medidor. Também é o modelo da peça achada na fase.</summary>
        internal static Transform BuildPackBody(Transform pack)
        {
            Art.Part(PrimitiveType.Cube, pack, Vector3.zero, new Vector3(0.42f, 0.5f, 0.2f), White);
            Art.Part(PrimitiveType.Cube, pack, new Vector3(0f, 0.12f, -0.105f), new Vector3(0.43f, 0.08f, 0.02f), Stripe);
            Art.Part(PrimitiveType.Cylinder, pack, new Vector3(-0.12f, -0.3f, -0.02f), new Vector3(0.12f, 0.08f, 0.12f), Gray);
            Art.Part(PrimitiveType.Cylinder, pack, new Vector3(0.12f, -0.3f, -0.02f), new Vector3(0.12f, 0.08f, 0.12f), Gray);
            return Art.Part(PrimitiveType.Cube, pack, new Vector3(0f, -0.05f, -0.105f), new Vector3(0.08f, 0.26f, 0.02f), new Color(0.3f, 0.9f, 0.45f)).transform;
        }

        // A mochila nas costas da criança (filha do corpo, vira junto).
        private void EnsurePack(Transform body)
        {
            if (_pack != null && _pack.parent == body) return;
            if (_pack != null) Destroy(_pack.gameObject);
            _pack = new GameObject("JetpackOnBack").transform;
            _pack.SetParent(body, false);
            _pack.localPosition = BackOffset;
            _gauge = BuildPackBody(_pack);
            _flames = new GameObject("Flames").transform;
            _flames.SetParent(_pack, false);
            foreach (var x in new[] { -0.12f, 0.12f })
            {
                var outer = Art.Cone(_flames, new Vector3(x, -0.34f, -0.02f), new Vector3(0.12f, 0.35f, 0.12f), FlameOuter);
                outer.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
                var inner = Art.Cone(_flames, new Vector3(x, -0.34f, -0.02f), new Vector3(0.07f, 0.22f, 0.07f), FlameInner);
                inner.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            }
            _flames.gameObject.SetActive(false);
        }
    }
}
