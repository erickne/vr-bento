using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Escuta os eventos do jogo e responde com explosões e anéis, no máximo 6 ao mesmo tempo.</summary>
    public sealed class FxDirector : MonoBehaviour
    {
        /// <summary>Teto de efeitos vivos; o que passar disso é ignorado.</summary>
        public const int MaxLive = 6;
        private const int ConfettiPieces = 36;        // papeizinhos da festa
        private const int CaptureStars = 22;          // pedacinhos dourados da captura (com estrelinhas por cima)
        private const float CaptureStarMps = 5f;      // velocidade de saída das estrelas da captura
        private const float CaptureBurstS = 1f;
        private const float CaptureRingM = 1.8f;      // raio final do anel rápido da captura
        private const float CaptureRingS = 0.35f;
        private const float FlashSizeM = 1.6f;        // tamanho do clarão da mochila
        private const float FlashS = 0.2f;            // vida do clarão: curto, nunca pisca
        private const float FlashMinM = 1.5f;         // câmera mais perto que isto: sem clarão
        private const float FlashFullM = 3.5f;        // a partir daqui, clarão inteiro
        private const float RunDustMps = 4.5f;        // m/s de corrida a partir da qual o pé levanta poeira
        private const float RunDustEveryS = 0.14f;    // s entre duas nuvenzinhas de corrida
        private float _runDust;
        private const float MinLandFallSpeed = 3f; // m/s: abaixo disso o pouso não levanta poeira

        private static readonly Color Gold = new Color(1f, 0.82f, 0.2f);
        private static readonly Color Cyan = new Color(0.3f, 0.9f, 1f);
        private static readonly Color LightBlue = new Color(0.6f, 0.85f, 1f);

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly List<Burst> _bursts = new List<Burst>();
        private readonly List<Ring> _rings = new List<Ring>();
        private readonly List<Dust> _dust = new List<Dust>();
        private readonly List<Sparkle> _sparkles = new List<Sparkle>();
        private GameContext _game;
        private Transform _fx;
        private Ambient _ambient;

        /// <summary>Efeitos ainda vivos agora.</summary>
        public int Live { get { Prune(); return _bursts.Count + _rings.Count + _dust.Count + _sparkles.Count; } }
        /// <summary>Quantos efeitos já foram disparados (os ignorados por excesso não contam).</summary>
        public int Played { get; private set; }

        /// <summary>Cria o diretor sob parent; os efeitos ficam num objeto Fx à parte, fora do nível.</summary>
        public static FxDirector Create(GameContext game, Transform parent)
        {
            var go = new GameObject("FxDirector");
            if (parent != null) go.transform.SetParent(parent, false);
            var director = go.AddComponent<FxDirector>();
            director._game = game;
            // Raiz da cena: se fosse filho do nível, morreria junto no meio da animação.
            director._fx = new GameObject("Fx").transform;
            director._ambient = Ambient.Create(game, director._fx);
            director.Listen();
            return director;
        }

        /// <summary>Tema da fase ("forest", "cave", "lake", "mountain", "night"); troca as partículas de ambiente. O app chama ao abrir a fase.</summary>
        public void SetTheme(string theme)
        {
            if (_ambient != null) _ambient.SetTheme(theme);
        }

        private void Listen()
        {
            var e = _game.Events;
            _subscriptions.Add(e.Subscribe<Collected>(OnCollected));
            _subscriptions.Add(e.Subscribe<PlayerLanded>(OnLanded));
            _subscriptions.Add(e.Subscribe<PlayerJumped>(v => Ring_(v.Position, Color.white, 0.6f, 0.4f)));
            _subscriptions.Add(e.Subscribe<PlayerLaunched>(v =>
            {
                Burst_(v.Position, Cyan, 12, 4f, 0.8f);
                Ring_(v.Position, Cyan, 1.2f, 0.6f);
            }));
            _subscriptions.Add(e.Subscribe<CreatureBubbled>(v => Burst_(CreaturePoint(v.Creature), LightBlue, 10, 3f, 0.7f)));
            _subscriptions.Add(e.Subscribe<CreatureDelivered>(v =>
            {
                Burst_(v.Position, new Color(1f, 0.6f, 0.8f), 14, 4f, 0.9f);
                Burst_(v.Position, Color.yellow, 14, 3f, 0.9f);
            }));
            _subscriptions.Add(e.Subscribe<CreatureEscaped>(v => Ring_(CreaturePoint(v.Creature), LightBlue, 1f, 0.6f)));
            _subscriptions.Add(e.Subscribe<AbilityGranted>(v => Celebrate()));
            _subscriptions.Add(e.Subscribe<MissionCompleted>(v => Celebrate()));
            _subscriptions.Add(e.Subscribe<CheckpointReached>(v => Ring_(v.Position, Color.green, 1.5f, 0.8f)));
            _subscriptions.Add(e.Subscribe<PlayerRespawned>(v => Ring_(v.Position, Color.white, 1.2f, 0.6f)));
            _subscriptions.Add(e.Subscribe<BuffStarted>(OnBuff));
            _subscriptions.Add(e.Subscribe<ActionMove>(OnAction));
            _subscriptions.Add(e.Subscribe<SecretFound>(v => Sparkle_(v.Position + Vector3.up * 0.5f, 12)));
            _subscriptions.Add(e.Subscribe<VillainCaptured>(OnCaptured));
        }

        // Vilão entrou na mochila: clarão curto, anel rápido e chuva de estrelas (o som continua o mesmo).
        private void OnCaptured(VillainCaptured v)
        {
            var at = v.Position + Vector3.up * 0.3f;
            Burst_(at, Gold, CaptureStars, CaptureStarMps, CaptureBurstS);
            Ring_(v.Position, Color.white, CaptureRingM, CaptureRingS);
            Sparkle_(at + Vector3.up * 0.3f, 20);
            Flash(at);
        }

        // Clarão que não ofusca: pequeno, some em 0,2 s, e some de vez com a câmera perto (óculos, mochila no rosto).
        private void Flash(Vector3 at)
        {
            var cam = _game.Camera != null ? _game.Camera.Camera : null;
            var away = cam != null ? Vector3.Distance(cam.transform.position, at) : FlashFullM;
            var k = Mathf.InverseLerp(FlashMinM, FlashFullM, away);
            if (k <= 0f) return;
            var field = FxField.For(_fx);
            if (field == null) return;
            var c = Color.Lerp(Gold, Color.white, 0.6f); c.a = 0.9f * k;
            field.Emit(FxField.Shot.Stars, at, Vector3.zero, FlashSizeM, FlashS, c);
        }

        private void OnCollected(Collected v)
        {
            var color = v.Kind == "nut" ? Color.yellow : v.Kind == "gear" ? new Color(1f, 0.55f, 0.1f) : Color.white;
            Burst_(v.Position, color, 8, 3f, 0.6f);
        }

        private void OnLanded(PlayerLanded v)
        {
            if (Mathf.Abs(v.FallSpeed) < MinLandFallSpeed) return;
            if (!HasRoom()) return;
            _dust.Add(Dust.Land(_fx, v.Position));
            Played++;
        }

        // Barrigada solta um anel de poeira; arrancada deixa um rastro atrás da criança.
        private void OnAction(ActionMove v)
        {
            if (!HasRoom()) return;
            if (v.Kind == "pound") _dust.Add(Dust.Ring(_fx, v.Position, v.Power));
            else if (v.Kind == "dash") _dust.Add(Dust.Trail(_fx, v.Position, _game.Player != null ? -_game.Player.Velocity : Vector3.back));
            else return;
            Played++;
        }

        private void Sparkle_(Vector3 position, int count)
        {
            if (!HasRoom()) return;
            _sparkles.Add(Sparkle.Play(_fx, position, count));
            Played++;
        }

        private void OnBuff(BuffStarted v)
        {
            var color = v.Stat == "speed" ? Color.yellow : v.Stat == "jump" ? Color.green : v.Stat == "magnet" ? Color.red : Color.white;
            Burst_(Center(), color, 10, 3f, 0.7f);
        }

        // Habilidade ou missão: clarão dourado em volta da criança.
        private void Celebrate()
        {
            var feet = _game.Player != null ? _game.Player.Body.position : Vector3.zero;
            Ring_(feet, Gold, 2.5f, 1f);
            Burst_(Center(), Gold, 20, 4f, 1f);
            // Festa: chuva de confete colorido por cima (fora da conta de Live, é só enfeite).
            Fx.Confetti(_fx, Center() + Vector3.up * 0.8f, ConfettiPieces);
        }

        private Vector3 Center() => _game.Player != null ? _game.Player.Center : Vector3.zero;

        private Vector3 CreaturePoint(GameObject creature) => creature != null ? creature.transform.position : Center();

        private void Burst_(Vector3 position, Color color, int count, float speed, float seconds, bool flat = false)
        {
            if (!HasRoom()) return;
            _bursts.Add(Burst.Play(_fx, position, color, count, speed, seconds, flat: flat));
            Played++;
        }

        private void Ring_(Vector3 position, Color color, float radius, float seconds)
        {
            if (!HasRoom()) return;
            _rings.Add(Ring.Play(_fx, position, color, radius, seconds));
            Played++;
        }

        private bool HasRoom() => Live < MaxLive;

        // Tira da lista os efeitos que já acabaram ou foram destruídos.
        private void Prune()
        {
            _bursts.RemoveAll(b => b == null || b.Finished);
            _rings.RemoveAll(r => r == null || r.Finished);
            _dust.RemoveAll(d => d == null || d.Finished);
            _sparkles.RemoveAll(x => x == null || x.Finished);
        }

        private void Update()
        {
            Prune();
            RunDust();
        }

        // Correndo no chão: nuvenzinha macia atrás do pé, de tempos em tempos (pelo pool, sem objeto novo).
        private void RunDust()
        {
            var p = _game != null ? _game.Player : null;
            if (p == null || p.Body == null || !p.Grounded || Fx.Paused || Fx.Quality < 1) return;
            var v = p.Velocity; v.y = 0f;
            if (v.magnitude < RunDustMps) { _runDust = 0f; return; }
            _runDust -= Time.deltaTime;
            if (_runDust > 0f) return;
            _runDust = RunDustEveryS;
            var field = FxField.For(_fx);
            field.Emit(FxField.Shot.Dust, p.Body.position - v.normalized * 0.25f + Vector3.up * 0.12f, -v * 0.08f + Vector3.up * 0.35f,
                UnityEngine.Random.Range(0.3f, 0.45f), UnityEngine.Random.Range(0.4f, 0.6f), field.DustTint);
        }

        private void OnDestroy()
        {
            foreach (var subscription in _subscriptions) subscription.Dispose();
            _subscriptions.Clear();
            if (_fx != null) Destroy(_fx.gameObject);
        }
    }
}
