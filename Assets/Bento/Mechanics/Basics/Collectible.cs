using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Coisa que a criança pega chegando perto: gira, flutua e pode ser puxada pelo imã.</summary>
    public class Collectible : MechanicBehaviour, INetPiece
    {
        private const float HoverHeight = 0.7f;      // m acima do chão
        private const float SpinSpeed = 120f;        // graus por segundo
        private const float BobAmplitude = 0.08f;    // m
        private const float BobSpeed = 2.5f;         // rad por segundo
        private const float MagnetRadius = 1.5f;     // m, antes do multiplicador do imã
        private const float MagnetSpeed = 9f;        // m/s
        private const float VidaSpinDegPerSec = 90f; // giro do Vida com velocidade 1 (Vida.cginc)
        private const float PopRadiusM = 2.6f;       // m: mais perto que isto a peça cresce para chamar a criança
        private const float PopScale = 1.22f;        // tamanho da peça com a criança perto
        private const float PopPerSec = 2.5f;        // quanto do tamanho muda por segundo

        private string _kind = "nut";
        private int _amount = 1;
        private float _radius = 0.9f;
        private Transform _visual;
        private float _phase;
        private bool _taken;
        private bool _soft;          // forma macia: o giro e o sobe e desce são do shader (Vida)
        private float _pop = 1f;
        private TrailRenderer _trail;
        private static readonly Color TrailRed = new Color(0.95f, 0.3f, 0.35f, 0.9f);
        private static readonly Color TrailBlue = new Color(0.3f, 0.5f, 1f, 0f);

        /// <summary>Tipo fixo dos atalhos (nut, gear). Nulo = vem do argumento kind.</summary>
        protected virtual string FixedKind => null;

        public override bool Answers(string goal) => isActiveAndEnabled && GoalKey.Matches(goal, "collect:" + _kind);

        protected override void OnInit(Params args)
        {
            _kind = FixedKind ?? args.GetString("kind", "nut");
            _amount = Mathf.Max(1, args.GetInt("amount", 1));
            _radius = args.GetFloat("radius", 0.9f);
            _phase = Random.value * Mathf.PI * 2f;

            // A raiz fica na altura de flutuar: é ela que voa até a criança.
            transform.position += Vector3.up * HoverHeight;
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            BuildVisual(args);
        }

        // Forma macia (cartão 100): uma malha e um material por tipo; gira e flutua no shader, sem conta por quadro.
        private void BuildSoft(Params args)
        {
            Mesh mesh;
            Color color;
            switch (_kind)
            {
                case "gear": mesh = PecaMesh.Gear(); color = args.GetColor("color", new Color(1f, 0.55f, 0.1f)); break;
                case "nut": mesh = PecaMesh.Nut(); color = args.GetColor("color", new Color(1f, 0.8f, 0.2f)); break;
                case "heart": mesh = PecaMesh.Heart(); color = args.GetColor("color", new Color(0.95f, 0.2f, 0.3f)); break;
                // Tesouros da nave: o material é o tom claro e a cor do vértice escurece o resto.
                case SpaceTreasure.Crystal: mesh = PecaMesh.Crystal(Ratio(SpaceTreasure.Ice, SpaceTreasure.IceLight)); color = SpaceTreasure.IceLight; break;
                case SpaceTreasure.Firestone: mesh = PecaMesh.Firestone(Ratio(SpaceTreasure.Fire, SpaceTreasure.FireCore)); color = SpaceTreasure.FireCore; break;
                case SpaceTreasure.Candy: mesh = PecaMesh.Candy(Ratio(SpaceTreasure.Pink, SpaceTreasure.Cream)); color = SpaceTreasure.Cream; break;
                default: mesh = PecaMesh.Gem(); color = args.GetColor("color", new Color(0.9f, 0.4f, 0.8f)); break;
            }
            var part = Art.Soft(mesh, _visual, Vector3.zero, color);
            Vida.Mark(part, Vida.Kind.SpinBob, BobAmplitude, SpinSpeed / VidaSpinDegPerSec);
            _soft = true;
        }

        // Cor do vértice que, vezes a cor clara do material, dá a cor escura.
        private static Color Ratio(Color dark, Color light) =>
            new Color(Mathf.Clamp01(dark.r / light.r), Mathf.Clamp01(dark.g / light.g), Mathf.Clamp01(dark.b / light.b));

        private void BuildVisual(Params args)
        {
            if (Vida.On) { BuildSoft(args); return; }
            if (_kind == "gear")
            {
                var orange = args.GetColor("color", new Color(1f, 0.55f, 0.1f));
                var disc = Art.Part(PrimitiveType.Cylinder, _visual, Vector3.zero, new Vector3(0.6f, 0.05f, 0.6f), orange);
                disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                for (var i = 0; i < 6; i++)
                {
                    var angle = i * 60f * Mathf.Deg2Rad;
                    var tooth = Art.Part(PrimitiveType.Cube, _visual,
                        new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.32f, new Vector3(0.14f, 0.14f, 0.1f), orange);
                    tooth.transform.localRotation = Quaternion.Euler(0f, 0f, i * 60f);
                }
            }
            else if (_kind == "nut")
            {
                var gold = args.GetColor("color", new Color(1f, 0.8f, 0.2f));
                var nut = Art.Part(PrimitiveType.Cylinder, _visual, Vector3.zero, new Vector3(0.35f, 0.06f, 0.35f), gold);
                nut.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            else if (_kind == "heart")
            {
                // Coração: duas bolas em cima e um cubo virado de ponta embaixo.
                var red = args.GetColor("color", new Color(0.95f, 0.2f, 0.3f));
                Art.Part(PrimitiveType.Sphere, _visual, new Vector3(-0.14f, 0.1f, 0f), Vector3.one * 0.32f, red);
                Art.Part(PrimitiveType.Sphere, _visual, new Vector3(0.14f, 0.1f, 0f), Vector3.one * 0.32f, red);
                var tip = Art.Part(PrimitiveType.Cube, _visual, new Vector3(0f, -0.06f, 0f), new Vector3(0.3f, 0.3f, 0.22f), red);
                tip.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            else
            {
                Art.Part(PrimitiveType.Sphere, _visual, Vector3.zero, Vector3.one * 0.4f,
                    args.GetColor("color", new Color(0.9f, 0.4f, 0.8f)));
            }
        }

        private void Update()
        {
            if (Player == null) return;

            if (_soft) Pop();
            else
            {
                _visual.Rotate(0f, SpinSpeed * Time.deltaTime, 0f, Space.World);
                _visual.localPosition = Vector3.up * (Mathf.Sin(Time.time * BobSpeed + _phase) * BobAmplitude);
            }

            // A engrenagem não é puxada: a criança precisa ir buscá-la.
            if (_kind != "gear")
            {
                var pull = MagnetRadius * Player.Abilities.Multiplier(Stat.Magnet);
                if (PlayerWithin(pull))
                {
                    transform.position = Vector3.MoveTowards(transform.position, Player.Center, MagnetSpeed * Time.deltaTime);
                    if (pull > MagnetRadius * 1.5f) EnsureTrail();   // só com o ímã forte: rastro vermelho e azul
                }
            }

            if (_taken || !PlayerWithin(_radius)) return;

            _taken = true;
            var big = _amount > 1 || _kind != "nut";
            Game.Events.Publish(new Collected { Kind = _kind, Amount = _amount, Position = transform.position });
            Game.Audio.Play(big ? Cue.CollectBig : Cue.Collect, transform.position);
            Destroy(gameObject);
        }

        /// <summary>O ímã com este multiplicador puxaria esta peça de from? (A engrenagem não é puxada.)</summary>
        public bool PullableBy(Vector3 from, float multiplier) =>
            !_taken && _kind != "gear" && (transform.position - from).sqrMagnitude <= MagnetRadius * multiplier * MagnetRadius * multiplier;

        // Rastro curto atrás da peça puxada, para ver o fio de coisas vindo.
        private void EnsureTrail()
        {
            if (_trail != null) { _trail.emitting = true; return; }
            _trail = gameObject.AddComponent<TrailRenderer>();
            _trail.sharedMaterial = Ambient.ParticleMaterial();
            _trail.time = 0.3f;
            _trail.startWidth = 0.22f;
            _trail.endWidth = 0f;
            _trail.startColor = TrailRed;
            _trail.endColor = TrailBlue;
            _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trail.receiveShadows = false;
        }

        // Com a criança perto a peça cresce um pouco (e volta quando ela se afasta). Parada, não escreve nada.
        private void Pop()
        {
            var target = PlayerWithin(PopRadiusM) ? PopScale : 1f;
            if (_pop == target) return;
            _pop = Mathf.MoveTowards(_pop, target, PopPerSec * Time.deltaTime);
            _visual.localScale = Vector3.one * _pop;
        }

        /// <summary>O amigo pegou esta no aparelho dele: some daqui e conta aqui também.</summary>
        public bool ApplyRemote(NetAction action)
        {
            if (_taken || action.Action != "collect") return false;
            _taken = true;
            Game.Events.Publish(new Collected { Kind = _kind, Amount = _amount, Position = transform.position });
            Destroy(gameObject);
            return true;
        }

        public bool Owns(string action, string arg) => false;
    }
}
