using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Fogo de enfeite que dança: tocha de parede ("torch"), braseiro ("brazier"), tocha de pé ("standtorch"),
    /// poste de lampião ("lamppost") ou fogueira de enfeite ("bonfire"). É ponto de luz (GlowSource) e não queima.
    /// Com signal= começa apagado e acende quando o sinal chega (marca que a criança abriu algo).
    /// </summary>
    public abstract class FirePot : MechanicBehaviour
    {
        /// <summary>O desenho do fogo.</summary>
        protected enum Shape { Wall, Bowl, Pole, Lamp, Camp }

        private const float TorchGlowM = 5.5f;         // m de luz da tocha
        private const float BrazierGlowM = 7.5f;       // m de luz do braseiro
        private const float PoleGlowM = 5.5f;        // m de luz da tocha de pé
        private const float LampGlowM = 6.5f;        // m de luz do poste de lampião
        private const float CampGlowM = 8.5f;        // m de luz da fogueira
        private const float PoleRadiusM = 0.16f;     // m de raio do colisor do cabo (tocha de pé e poste)
        private const float CampRadiusM = 0.75f;     // m de raio do colisor da fogueira (bola baixa: ninguém entra no fogo)
        private const float CrackleEveryS = 1.4f;    // s entre estalos com a criança perto
        private const float HearM = 6f;              // m até onde se ouve

        private const float EmberBreathe = 0.08f;    // fração que o monte de brasas pulsa
        private const float GlassBreathe = 0.04f;    // fração que o vidro do lampião pulsa

        private FlameDance _flame;
        private GlowSource _glow;
        private ParticleSystem _sparks;
        private System.IDisposable _sub;
        private string _signal;
        private float _glowRadius;
        private float _crackle;

        /// <summary>Qual fogo desenhar.</summary>
        protected abstract Shape Kind { get; }
        /// <summary>Verdadeiro com o fogo aceso.</summary>
        public bool Lit { get; private set; }

        protected override void OnInit(Params args)
        {
            _signal = args.GetString("signal", "");
            var tint = GlowSource.FireTint;
            var flicker = 1f;
            switch (Kind)
            {
                case Shape.Bowl: BuildBowl(); break;
                case Shape.Pole: BuildPole(); break;
                case Shape.Lamp: BuildLamp(); tint = GlowSource.LampTint; flicker = 0.35f; break;
                case Shape.Camp: BuildCamp(); break;
                default: BuildWall(); break;
            }
            _sparks = BiomeArt.Particles(_flame.transform, new Vector3(0f, 0.2f, 0f), new Color(1f, 0.7f, 0.25f), 0.05f, 1.1f, 3f, new Vector3(0.15f, 1.3f, 0.15f), 0.1f, 0f, 12);
            _glow = new GameObject("Glow").AddComponent<GlowSource>();
            _glow.transform.SetParent(_flame.transform, false);
            _glow.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            _glow.As(tint, flicker);
            SetLit(string.IsNullOrEmpty(_signal), true);
            if (!string.IsNullOrEmpty(_signal))
                _sub = Game.Events.Subscribe<Signal>(e => { if (!Lit && ElementArt.Is(e, _signal)) SetLit(true, false); });
        }

        // Pé de três pernas, bacia de ferro com borda e brasas.
        private void BuildBowl()
        {
            for (var i = 0; i < 3; i++)
            {
                if (Vida.On)
                {
                    // Perna de torno com pezinho de bola, do chão até a bacia.
                    var turn = Quaternion.Euler(0f, i * 120f, 0f);
                    Vector3 foot = turn * new Vector3(0f, 0f, 0.34f), top = turn * new Vector3(0f, 0.92f, 0.12f);
                    PecaMesh.Stick(transform, top, 0.04f, (foot - top).magnitude, ElementArt.Iron, 0.06f, 6, (foot - top).normalized);
                    continue;
                }
                var leg = Art.Part(PrimitiveType.Cylinder, transform, Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0f, 0.45f, 0.22f), new Vector3(0.08f, 0.48f, 0.08f), ElementArt.Iron);
                leg.transform.localRotation = Quaternion.Euler(-12f, i * 120f, 0f);
            }
            BiomeArt.Lathe("GeyserRim", BiomeArt.RimProfile, transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.95f, 1.1f, 0.95f), ElementArt.Iron);
            // Brasas: com a vida ligada, um monte que pulsa devagar.
            if (Vida.On) Vida.Mark(PecaMesh.BallPart(transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.55f, 0.15f, 0.55f), new Color(0.9f, 0.35f, 0.1f)), Vida.Kind.Breathe, EmberBreathe, 1.5f);
            else Art.Part(PrimitiveType.Sphere, transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.55f, 0.15f, 0.55f), new Color(0.9f, 0.35f, 0.1f));
            _flame = FlameDance.Create(transform, new Vector3(0f, 0.98f, 0f), 1f, 4);
            _glowRadius = BrazierGlowM;
        }

        // Suporte de parede: placa, braço e o cabo de madeira inclinado. Fica na parede, sem colisor.
        private void BuildWall()
        {
            if (Vida.On)
            {
                // Placa de quina redonda, braço e cabo de torno, e um copo de ferro que abre para segurar o fogo.
                Art.Soft(RoundMesh.SoftBox(new Vector3(0.25f, 0.4f, 0.06f), 0.028f, 1), transform, new Vector3(0f, 1.6f, -0.05f), ElementArt.Iron);
                PecaMesh.Stick(transform, new Vector3(0f, 1.6f, -0.03f), 0.03f, 0.3f, ElementArt.Iron, 0f, 5, Vector3.forward);
                var lean = Quaternion.Euler(18f, 0f, 0f) * Vector3.up;
                PecaMesh.Stick(transform, new Vector3(0f, 1.78f, 0.25f) - lean * 0.28f, 0.045f, 0.56f, ElementArt.Wood, 0f, 6, lean);
                Art.Soft(RoundMesh.Lathe(new[]
                {
                    new Vector2(0f, -0.06f), new Vector2(0.06f, -0.06f), new Vector2(0.095f, 0.03f), new Vector2(0.085f, 0.06f), new Vector2(0f, 0.04f),
                }, 8), transform, new Vector3(0f, 2.03f, 0.33f), ElementArt.WoodDark);
            }
            else
            {
                Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 1.6f, -0.05f), new Vector3(0.25f, 0.4f, 0.06f), ElementArt.Iron);
                Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 1.6f, 0.12f), new Vector3(0.06f, 0.06f, 0.3f), ElementArt.Iron);
                var stick = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 1.78f, 0.25f), new Vector3(0.09f, 0.28f, 0.09f), ElementArt.Wood);
                stick.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
                Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 2.03f, 0.33f), new Vector3(0.16f, 0.06f, 0.16f), ElementArt.WoodDark);
            }
            _flame = FlameDance.Create(transform, new Vector3(0f, 2.08f, 0.33f), 0.55f, 3);
            _glowRadius = TorchGlowM;
        }

        // Tocha de pé: cabo de madeira fincado numa base de pedra, cesto de ferro e fogo em cima.
        private void BuildPole()
        {
            if (Vida.On)
            {
                // Base de pedra abaulada e cabo de torno com um nó no meio.
                Art.Soft(Foot(0.21f, 0.16f), transform, Vector3.zero, new Color(0.45f, 0.43f, 0.42f));
                PecaMesh.Stick(transform, new Vector3(0f, 0.05f, 0f), 0.06f, 1.6f, ElementArt.Wood, 0f, 8);
                PecaMesh.BallPart(transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.17f, 0.09f, 0.17f), ElementArt.WoodDark, 8);
            }
            else
            {
                Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.08f, 0f), new Vector3(0.42f, 0.08f, 0.42f), new Color(0.45f, 0.43f, 0.42f));
                Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.12f, 0.8f, 0.12f), ElementArt.Wood);
            }
            BiomeArt.Lathe("GeyserRim", BiomeArt.RimProfile, transform, new Vector3(0f, 1.62f, 0f), new Vector3(0.34f, 0.5f, 0.34f), ElementArt.Iron);
            _flame = FlameDance.Create(transform, new Vector3(0f, 1.68f, 0f), 0.6f, 3);
            _glowRadius = PoleGlowM;
            AddPoleCollider(1.75f);
        }

        // Poste de lampião: haste de ferro, braço e a caixa de luz pendurada com o fogo calmo dentro.
        private void BuildLamp()
        {
            if (Vida.On) { BuildLampSoft(); return; }
            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.36f, 0.1f, 0.36f), ElementArt.Iron);
            Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 1.15f, 0f), new Vector3(0.1f, 1.1f, 0.1f), ElementArt.Iron);
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 2.22f, 0.22f), new Vector3(0.06f, 0.06f, 0.5f), ElementArt.Iron);
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 2.18f, 0.45f), new Vector3(0.3f, 0.05f, 0.3f), ElementArt.Iron);
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 1.78f, 0.45f), new Vector3(0.26f, 0.04f, 0.26f), ElementArt.Iron);
            var glass = Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 1.98f, 0.45f), new Vector3(0.22f, 0.36f, 0.22f), new Color(1f, 0.86f, 0.5f));
            // Vidro aceso: brilha sozinho, não escurece com a noite.
            glass.GetComponent<MeshRenderer>().sharedMaterial = ToyLook.Paint(new Color(1f, 0.86f, 0.5f), ToyLook.Finish.Emissive);
            _flame = FlameDance.Create(transform, new Vector3(0f, 1.84f, 0.45f), 0.3f, 2);
            _glowRadius = LampGlowM;
            AddPoleCollider(2.25f);
        }

        // Poste macio: pé abaulado, haste de torno, braço e a caixa de luz de quinas redondas, com o vidro pulsando.
        private void BuildLampSoft()
        {
            Art.Soft(Foot(0.18f, 0.2f), transform, Vector3.zero, ElementArt.Iron);
            PecaMesh.Stick(transform, new Vector3(0f, 0.05f, 0f), 0.05f, 2.2f, ElementArt.Iron, 0.08f, 8);
            PecaMesh.Stick(transform, new Vector3(0f, 2.22f, -0.03f), 0.03f, 0.5f, ElementArt.Iron, 0f, 5, Vector3.forward);
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.3f, 0.05f, 0.3f), 0.022f, 1), transform, new Vector3(0f, 2.18f, 0.45f), ElementArt.Iron);
            Art.Soft(RoundMesh.SoftBox(new Vector3(0.26f, 0.04f, 0.26f), 0.018f, 1), transform, new Vector3(0f, 1.78f, 0.45f), ElementArt.Iron);
            var glass = Art.Soft(RoundMesh.SoftBox(new Vector3(0.22f, 0.36f, 0.22f), 0.05f), transform, new Vector3(0f, 1.98f, 0.45f), new Color(1f, 0.86f, 0.5f));
            // Vidro aceso: brilha sozinho, não escurece com a noite.
            glass.GetComponent<MeshRenderer>().sharedMaterial = ToyLook.Paint(new Color(1f, 0.86f, 0.5f), ToyLook.Finish.Emissive);
            Vida.Mark(glass, Vida.Kind.Breathe, GlassBreathe, 0.7f);
            _flame = FlameDance.Create(transform, new Vector3(0f, 1.84f, 0.45f), 0.3f, 2);
            _glowRadius = LampGlowM;
            AddPoleCollider(2.25f);
        }

        // Pé de poste feito no torno: disco com a borda de cima arredondada.
        private static Mesh Foot(float radiusM, float heightM) => RoundMesh.Lathe(new[]
        {
            new Vector2(0f, 0f), new Vector2(radiusM, 0f), new Vector2(radiusM, heightM * 0.5f), new Vector2(radiusM * 0.72f, heightM), new Vector2(0f, heightM),
        }, 8);

        // Fogueira de enfeite: roda de pedras, lenha cruzada e fogo grande. Bola baixa de colisor por cima.
        private void BuildCamp()
        {
            const int stones = 8;
            for (var i = 0; i < stones; i++)
            {
                var at = Quaternion.Euler(0f, i * 360f / stones, 0f) * new Vector3(0f, 0.1f, 0.62f);
                // Pedras de tamanhos desiguais (a mesma roda), em bola leve.
                if (Vida.On) PecaMesh.BallPart(transform, at, new Vector3(0.3f, 0.2f, 0.26f) * (0.85f + 0.3f * (i % 3) * 0.5f), new Color(0.5f, 0.48f, 0.46f), 8, 4).transform.localRotation = Quaternion.Euler(0f, i * 47f, 0f);
                else Art.Part(PrimitiveType.Sphere, transform, at, new Vector3(0.3f, 0.2f, 0.26f), new Color(0.5f, 0.48f, 0.46f));
            }
            for (var i = 0; i < 3; i++)
            {
                if (Vida.On)
                {
                    var axis = Quaternion.Euler(0f, i * 60f, 78f) * Vector3.up;
                    PecaMesh.Stick(transform, new Vector3(0f, 0.16f, 0f) - axis * 0.45f, 0.07f, 0.9f, ElementArt.Wood, 0f, 6, axis);
                    continue;
                }
                var log = Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.14f, 0.45f, 0.14f), ElementArt.Wood);
                log.transform.localRotation = Quaternion.Euler(0f, i * 60f, 78f);
            }
            _flame = FlameDance.Create(transform, new Vector3(0f, 0.22f, 0f), 1.3f, 5);
            _glowRadius = CampGlowM;
            var ball = gameObject.AddComponent<CapsuleCollider>();
            ball.radius = CampRadiusM;
            ball.height = CampRadiusM * 2f;
            ball.center = new Vector3(0f, 0.15f, 0f);
        }

        // Cápsula de pé do tamanho do cabo: a criança encosta e não atravessa.
        private void AddPoleCollider(float height)
        {
            var pole = gameObject.AddComponent<CapsuleCollider>();
            pole.radius = PoleRadiusM;
            pole.height = height;
            pole.center = new Vector3(0f, height * 0.5f, 0f);
        }

        private void SetLit(bool lit, bool instant)
        {
            Lit = lit;
            _flame.Target = lit ? 1f : 0f;
            _glow.Radius = lit ? _glowRadius : 0f;
            BiomeArt.Rate(_sparks, lit ? 3f : 0f);
            if (lit && !instant)
            {
                Game.Audio.Play(Cue.Whoosh, _flame.transform.position, 0.5f);
                Burst.Play(transform, _flame.transform.position, new Color(1f, 0.7f, 0.25f), 10, 2f, 0.5f, 0.08f, -1f);
            }
        }

        private void Update()
        {
            if (!Lit) return;
            _crackle -= Time.deltaTime;
            if (_crackle > 0f || !PlayerWithin(HearM)) return;
            _crackle = CrackleEveryS * (0.6f + 0.8f * Mathf.PerlinNoise(Time.time * 0.5f, transform.position.x));
            Game.Audio.Play(Cue.Crackle, _flame.transform.position, 0.25f);
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
