using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Visual vivo de um bicho: monta o corpo da espécie e anima patas, orelhas, rabo, olhos e emoções.</summary>
    public sealed class CreatureLook : MonoBehaviour
    {
        private const int MaxParts = 22;
        // Andar (medido pela posição no mundo, como o PlayerAvatar)
        private const float PhasePerMeter = 4f;          // rad por metro andado
        private const float FullSwingSpeedMps = 2.5f;    // velocidade em que a pata chega na amplitude máxima
        private const float MaxSwingDegrees = 40f;
        private const float PoseRate = 10f;              // por segundo, suavização
        private const float TeleportSpeedMps = 40f;      // acima disso foi teleporte, não movimento
        private const float FrogBackLegFactor = 1.5f;    // sapo estica mais as patas de trás
        private const float WingFlapDegrees = 50f;
        private const float BatFlapHz = 4f;              // morcego bate asa mesmo parado
        private const float BatFlapBaseDegrees = 20f;
        private const float BatFlapSwingDegrees = 35f;
        private const float TurtlePhaseFactor = 0.5f;    // tartaruga anda com metade da frequência
        private const float PenguinRollDegrees = 8f;     // balanço do pinguim no ritmo do passo
        // Respiração e balanço parado
        private const float BreathAmplitude = 0.03f;     // fração da escala y
        private const float BreathHz = 0.5f;
        private const float IdleSwayDegrees = 6f;
        private const float IdleSwayHz = 0.8f;
        // Pulinhos do coelho e de alegria
        private const float BunnyHopM = 0.12f;
        private const float HappyHopM = 0.15f;
        private const float HappyHopHz = 3f;
        // Olhos
        private const float BlinkMinS = 2f;
        private const float BlinkMaxS = 5f;
        private const float BlinkSeconds = 0.1f;
        private const float BlinkScaleY = 0.1f;
        private const float ScaredEyeFactor = 1.3f;
        private const int BlinkSeed = 20;

        private struct Sway { public Transform T; public Quaternion Rest; public Quaternion Up; }

        private readonly List<Sway> _sways = new List<Sway>();
        private readonly Transform[] _legs = new Transform[4];   // FE, FD, TE, TD
        private readonly float[] _legSign = { 1f, -1f, -1f, 1f }; // pares cruzados
        private readonly float[] _legFactor = { 1f, 1f, 1f, 1f };
        private readonly List<Transform> _eyes = new List<Transform>();
        private readonly List<Vector3> _eyeBase = new List<Vector3>();
        private readonly List<Transform> _wings = new List<Transform>();
        private Transform _hop;
        private Transform _tail;
        private string _species;
        private float _phaseFactor = 1f;     // 1 = ritmo normal das patas
        private float _rollDegrees;          // rolagem do corpo ao andar (pinguim)
        private float _flapIdleHz;           // > 0: bate asa mesmo parado (morcego)
        private Vector3 _lastPosition;
        private bool _hasLast;
        private float _speed;
        private float _phase;
        private float _time;
        private float _happyClock;
        private float _hopY;
        private System.Random _random;
        private float _nextBlink;
        private float _blinkLeft;
        private float _eyeFactor = 1f;

        /// <summary>Corpo (sem as patas): sobe nos pulinhos e respira.</summary>
        public Transform Body { get; private set; }
        /// <summary>Olhos, para os testes.</summary>
        public Transform[] Eyes => _eyes.ToArray();
        /// <summary>Amplitude atual do balanço das patas, em graus.</summary>
        public float StepDegrees;
        /// <summary>Quantas piscadas já aconteceram.</summary>
        public int Blinks;
        /// <summary>Verdadeiro enquanto está assustado.</summary>
        public bool Scared;
        /// <summary>Verdadeiro enquanto está feliz.</summary>
        public bool Happy;
        /// <summary>Quantas peças visuais o bicho tem.</summary>
        public int PartCount;

        /// <summary>Monta o bicho como filho de visualRoot (0,8 m, pés em y = 0, olhando para +Z) e o devolve.</summary>
        public static CreatureLook Build(Transform visualRoot, string species, Color color)
        {
            var look = visualRoot.gameObject.AddComponent<CreatureLook>();
            look.Assemble(species, color);
            return look;
        }

        /// <summary>Assustado: olhos 30% maiores e orelhas, crista ou antenas em pé.</summary>
        public void SetScared(bool scared)
        {
            if (Scared == scared) return;
            Scared = scared;
            _eyeFactor = scared ? ScaredEyeFactor : 1f;
        }

        /// <summary>Feliz: dá pulinhos no lugar.</summary>
        public void SetHappy(bool happy)
        {
            if (Happy == happy) return;
            Happy = happy;
            _happyClock = 0f;
        }

        // ---------- Montagem ----------

        private GameObject P(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color)
        {
            PartCount++;
            return Art.Part(type, parent, pos, scale, color);
        }

        private GameObject Cone(Transform parent, Vector3 pos, Vector3 scale, Color color)
        {
            PartCount++;
            return Art.Cone(parent, pos, scale, color);
        }

        private static Transform Pivot(Transform parent, string name, Vector3 pos, Vector3 euler)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pos;
            pivot.localRotation = Quaternion.Euler(euler);
            return pivot;
        }

        /// <summary>Pata que pende do quadril; o pé termina em y = 0 quando hipY = 2 * half.</summary>
        private Transform Leg(int index, Vector3 hip, float half, float thick, Color color)
        {
            var pivot = Pivot(_hop, "Leg" + index, hip, Vector3.zero);
            P(PrimitiveType.Cylinder, pivot, new Vector3(0f, -half, 0f), new Vector3(thick, half, thick), color);
            _legs[index] = pivot;
            return pivot;
        }

        private void FourLegs(float hipY, float x, float zFront, float zBack, float thick, Color color)
        {
            var half = hipY * 0.5f;
            Leg(0, new Vector3(-x, hipY, zFront), half, thick, color);
            Leg(1, new Vector3(x, hipY, zFront), half, thick, color);
            Leg(2, new Vector3(-x, hipY, zBack), half, thick, color);
            Leg(3, new Vector3(x, hipY, zBack), half, thick, color);
        }

        private void Eyes2(Vector3 pos, float size, Color pupil)
        {
            foreach (var side in new[] { -1f, 1f })
            {
                var eye = P(PrimitiveType.Sphere, Body, new Vector3(side * pos.x, pos.y, pos.z), Vector3.one * size, Color.white).transform;
                var p = P(PrimitiveType.Sphere, eye, new Vector3(0f, 0f, 0.38f), Vector3.one * 0.55f, pupil);
                p.name = "Pupil";
                _eyes.Add(eye);
                _eyeBase.Add(eye.localScale);
            }
        }

        /// <summary>Peça móvel (orelha, crista, antena) que em repouso fica inclinada e assustada fica em pé.</summary>
        private Transform SwayPivot(Vector3 pos, Vector3 restEuler)
        {
            var pivot = Pivot(Body, "Sway", pos, restEuler);
            _sways.Add(new Sway { T = pivot, Rest = pivot.localRotation, Up = Quaternion.identity });
            return pivot;
        }

        private void Assemble(string species, Color color)
        {
            _species = species;
            _hop = Pivot(transform, "Hop", Vector3.zero, Vector3.zero);
            Body = Pivot(_hop, "Body", Vector3.zero, Vector3.zero);
            var dark = new Color(0.1f, 0.1f, 0.12f);
            var white = new Color(0.97f, 0.97f, 0.97f);
            switch (species)
            {
                case "fox": BuildFox(color, dark, white); break;
                case "bunny": BuildBunny(color, dark, white); break;
                case "bird": BuildBird(color, dark, white); break;
                case "frog": BuildFrog(color, dark, white); break;
                case "squirrel": BuildSquirrel(dark); break;
                case "hedgehog": BuildHedgehog(dark); break;
                case "bat": BuildBat(dark); break;
                case "mole": BuildMole(dark); break;
                case "duck": BuildDuck(dark); break;
                case "turtle": BuildTurtle(dark); break;
                case "goat": BuildGoat(dark); break;
                case "penguin": BuildPenguin(dark); break;
                default: BuildOther(color, dark); break;
            }
            if (PartCount > MaxParts) Debug.LogWarning($"Bento: bicho '{species}' com {PartCount} peças (máx. {MaxParts}).");
        }

        private void BuildFox(Color color, Color dark, Color white)
        {
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.4f, 0f), new Vector3(0.34f, 0.34f, 0.56f), color);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.4f, 0.17f), new Vector3(0.2f, 0.2f, 0.2f), white);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.56f, 0.3f), Vector3.one * 0.28f, color);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.52f, 0.46f), new Vector3(0.13f, 0.11f, 0.2f), white);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.54f, 0.58f), Vector3.one * 0.06f, dark);
            foreach (var side in new[] { -1f, 1f })
            {
                var ear = SwayPivot(new Vector3(side * 0.09f, 0.68f, 0.27f), new Vector3(-20f, 0f, side * 12f));
                Cone(ear, Vector3.zero, new Vector3(0.12f, 0.2f, 0.1f), color);
                Cone(ear, new Vector3(0f, 0.01f, 0.025f), new Vector3(0.06f, 0.12f, 0.05f), dark);
            }
            Eyes2(new Vector3(0.08f, 0.6f, 0.43f), 0.06f, dark);
            _tail = Pivot(Body, "Tail", new Vector3(0f, 0.42f, -0.22f), Vector3.zero);
            P(PrimitiveType.Sphere, _tail, new Vector3(0f, 0.04f, -0.18f), new Vector3(0.17f, 0.17f, 0.4f), color);
            P(PrimitiveType.Sphere, _tail, new Vector3(0f, 0.04f, -0.36f), Vector3.one * 0.14f, white);
            FourLegs(0.3f, 0.1f, 0.18f, -0.18f, 0.1f, new Color(0.45f, 0.22f, 0.08f));
        }

        private void BuildBunny(Color color, Color dark, Color white)
        {
            var pink = new Color(1f, 0.6f, 0.7f);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.3f, 0f), new Vector3(0.44f, 0.4f, 0.46f), color);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.5f, 0.2f), Vector3.one * 0.32f, color);
            foreach (var side in new[] { -1f, 1f })
            {
                var ear = SwayPivot(new Vector3(side * 0.08f, 0.62f, 0.17f), new Vector3(-8f, 0f, side * 8f));
                Cone(ear, Vector3.zero, new Vector3(0.1f, 0.4f, 0.07f), color);
                Cone(ear, new Vector3(0f, 0.02f, 0.02f), new Vector3(0.05f, 0.3f, 0.03f), pink);
                P(PrimitiveType.Sphere, Body, new Vector3(side * 0.12f, 0.45f, 0.3f), Vector3.one * 0.1f, white);
            }
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.3f, -0.26f), Vector3.one * 0.14f, white);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.47f, 0.36f), Vector3.one * 0.05f, pink);
            Eyes2(new Vector3(0.08f, 0.54f, 0.32f), 0.06f, dark);
            FourLegs(0.14f, 0.12f, 0.15f, -0.15f, 0.1f, white);
        }

        private void BuildBird(Color color, Color dark, Color white)
        {
            var orange = new Color(1f, 0.65f, 0.15f);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.42f, 0f), new Vector3(0.38f, 0.42f, 0.5f), color);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.37f, 0.1f), new Vector3(0.26f, 0.3f, 0.3f), new Color(0.85f, 0.93f, 1f));
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.68f, 0.17f), Vector3.one * 0.26f, color);
            var beak = Cone(Body, new Vector3(0f, 0.66f, 0.32f), new Vector3(0.1f, 0.16f, 0.1f), orange);
            beak.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Eyes2(new Vector3(0.09f, 0.72f, 0.28f), 0.06f, dark);
            foreach (var side in new[] { -1f, 1f })
            {
                var wing = Pivot(Body, "Wing", new Vector3(side * 0.18f, 0.5f, 0f), Vector3.zero);
                P(PrimitiveType.Sphere, wing, new Vector3(side * 0.12f, -0.04f, 0f), new Vector3(0.24f, 0.05f, 0.26f), color * 0.85f);
                _wings.Add(wing);
            }
            for (var i = -1; i <= 1; i++)
            {
                var feather = SwayPivot(new Vector3(i * 0.05f, 0.8f, 0.14f), new Vector3(-25f, 0f, i * 18f));
                Cone(feather, Vector3.zero, new Vector3(0.05f, 0.14f, 0.05f), orange);
            }
            foreach (var side in new[] { -1f, 1f })
            {
                var index = side < 0 ? 0 : 1;
                Leg(index, new Vector3(side * 0.08f, 0.22f, 0f), 0.11f, 0.03f, orange);
            }
        }

        private void BuildFrog(Color color, Color dark, Color white)
        {
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.28f, 0f), new Vector3(0.6f, 0.34f, 0.52f), color);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.22f, 0.1f), new Vector3(0.44f, 0.22f, 0.38f), new Color(0.82f, 0.95f, 0.6f));
            Eyes2(new Vector3(0.15f, 0.5f, 0.15f), 0.17f, dark);
            P(PrimitiveType.Cube, Body, new Vector3(0f, 0.3f, 0.255f), new Vector3(0.36f, 0.025f, 0.03f), dark);
            FourLegs(0.16f, 0.26f, 0.18f, -0.14f, 0.1f, color * 0.8f);
            _legFactor[2] = _legFactor[3] = FrogBackLegFactor;
        }

        // ---------- Espécies novas (cada uma tem a sua cor; o parâmetro color é ignorado) ----------

        private void BuildSquirrel(Color dark)
        {
            var fur = new Color(0.7f, 0.32f, 0.12f);
            var cream = new Color(0.96f, 0.86f, 0.66f);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.38f, 0f), new Vector3(0.3f, 0.32f, 0.36f), fur);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.36f, 0.12f), new Vector3(0.2f, 0.22f, 0.14f), cream);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.6f, 0.17f), Vector3.one * 0.26f, fur);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.56f, 0.3f), new Vector3(0.1f, 0.09f, 0.1f), cream);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.57f, 0.35f), Vector3.one * 0.04f, dark);
            foreach (var side in new[] { -1f, 1f })
            {
                var ear = SwayPivot(new Vector3(side * 0.08f, 0.73f, 0.15f), new Vector3(-10f, 0f, side * 15f));
                Cone(ear, Vector3.zero, new Vector3(0.07f, 0.1f, 0.05f), fur);
            }
            Eyes2(new Vector3(0.07f, 0.64f, 0.28f), 0.055f, dark);
            // Rabo enorme enrolado para cima: três bolas empilhadas atrás
            _tail = Pivot(Body, "Tail", new Vector3(0f, 0.3f, -0.16f), Vector3.zero);
            P(PrimitiveType.Sphere, _tail, new Vector3(0f, 0.12f, -0.1f), new Vector3(0.2f, 0.34f, 0.22f), fur);
            P(PrimitiveType.Sphere, _tail, new Vector3(0f, 0.46f, -0.08f), new Vector3(0.28f, 0.36f, 0.28f), fur);
            P(PrimitiveType.Sphere, _tail, new Vector3(0f, 0.66f, -0.04f), Vector3.one * 0.14f, cream);
            FourLegs(0.2f, 0.1f, 0.12f, -0.12f, 0.07f, fur * 0.8f);
        }

        private void BuildHedgehog(Color dark)
        {
            var cream = new Color(0.95f, 0.84f, 0.62f);
            var brown = new Color(0.4f, 0.24f, 0.1f);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.22f, -0.02f), new Vector3(0.46f, 0.3f, 0.5f), cream);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.2f, 0.22f), new Vector3(0.22f, 0.2f, 0.24f), cream);
            var snout = Cone(Body, new Vector3(0f, 0.19f, 0.3f), new Vector3(0.11f, 0.17f, 0.11f), cream);
            snout.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.19f, 0.47f), Vector3.one * 0.05f, dark);
            // Espinhos: 6 cones marrons deitados para trás, nas costas
            var spikes = new[]
            {
                new Vector3(-0.13f, 0.38f, 0.06f), new Vector3(0.13f, 0.38f, 0.06f),
                new Vector3(-0.15f, 0.36f, -0.1f), new Vector3(0.15f, 0.36f, -0.1f),
                new Vector3(-0.07f, 0.4f, -0.2f), new Vector3(0.07f, 0.4f, -0.2f),
            };
            foreach (var at in spikes)
            {
                var spike = Cone(Body, at, new Vector3(0.09f, 0.2f, 0.09f), brown);
                spike.transform.localRotation = Quaternion.Euler(-35f, 0f, at.x * -80f);
            }
            foreach (var side in new[] { -1f, 1f })
            {
                var ear = SwayPivot(new Vector3(side * 0.08f, 0.3f, 0.16f), new Vector3(0f, 0f, side * 25f));
                Cone(ear, Vector3.zero, new Vector3(0.06f, 0.08f, 0.04f), brown);
            }
            Eyes2(new Vector3(0.07f, 0.26f, 0.3f), 0.05f, dark);
            FourLegs(0.1f, 0.12f, 0.12f, -0.12f, 0.08f, brown);
        }

        private void BuildBat(Color dark)
        {
            var purple = new Color(0.28f, 0.14f, 0.4f);
            var pink = new Color(1f, 0.6f, 0.75f);
            _flapIdleHz = BatFlapHz;
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.7f, 0f), new Vector3(0.28f, 0.32f, 0.3f), purple);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.9f, 0.1f), Vector3.one * 0.24f, purple);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.87f, 0.22f), Vector3.one * 0.05f, pink);
            foreach (var side in new[] { -1f, 1f })
            {
                var ear = SwayPivot(new Vector3(side * 0.07f, 1f, 0.08f), new Vector3(-10f, 0f, side * 10f));
                Cone(ear, Vector3.zero, new Vector3(0.1f, 0.26f, 0.06f), purple);
                Cone(ear, new Vector3(0f, 0.01f, 0.02f), new Vector3(0.05f, 0.18f, 0.03f), pink);
                // Pé pequeno pendurado
                var foot = Cone(Body, new Vector3(side * 0.06f, 0.55f, 0f), new Vector3(0.05f, 0.08f, 0.05f), dark);
                foot.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            }
            Eyes2(new Vector3(0.06f, 0.93f, 0.2f), 0.06f, new Color(0.9f, 0.2f, 0.3f));
            // Duas asas largas e finas: uma peça interna e outra na ponta
            foreach (var side in new[] { -1f, 1f })
            {
                var wing = Pivot(Body, "Wing", new Vector3(side * 0.12f, 0.74f, 0f), Vector3.zero);
                P(PrimitiveType.Sphere, wing, new Vector3(side * 0.2f, 0f, -0.02f), new Vector3(0.4f, 0.03f, 0.22f), purple * 0.8f);
                P(PrimitiveType.Sphere, wing, new Vector3(side * 0.38f, -0.02f, -0.05f), new Vector3(0.26f, 0.03f, 0.14f), purple * 0.65f);
                _wings.Add(wing);
            }
        }

        private void BuildMole(Color dark)
        {
            var gray = new Color(0.3f, 0.3f, 0.35f);
            var pink = new Color(1f, 0.6f, 0.7f);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.28f, -0.02f), new Vector3(0.5f, 0.42f, 0.52f), gray);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.24f, 0.1f), new Vector3(0.34f, 0.26f, 0.3f), gray * 1.3f);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.34f, 0.26f), Vector3.one * 0.3f, gray);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.31f, 0.44f), new Vector3(0.15f, 0.13f, 0.17f), pink);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.36f, -0.3f), Vector3.one * 0.07f, pink);
            Eyes2(new Vector3(0.09f, 0.42f, 0.38f), 0.035f, dark);
            // Patas da frente largas e rosadas; as de trás finas
            Leg(0, new Vector3(-0.27f, 0.16f, 0.14f), 0.08f, 0.2f, pink);
            Leg(1, new Vector3(0.27f, 0.16f, 0.14f), 0.08f, 0.2f, pink);
            Leg(2, new Vector3(-0.15f, 0.1f, -0.2f), 0.05f, 0.08f, gray);
            Leg(3, new Vector3(0.15f, 0.1f, -0.2f), 0.05f, 0.08f, gray);
        }

        private void BuildDuck(Color dark)
        {
            var yellow = new Color(1f, 0.86f, 0.2f);
            var orange = new Color(1f, 0.55f, 0.1f);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.3f, -0.02f), new Vector3(0.42f, 0.36f, 0.54f), yellow);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.58f, 0.18f), Vector3.one * 0.26f, yellow);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.54f, 0.37f), new Vector3(0.17f, 0.05f, 0.18f), orange);
            var tail = Cone(Body, new Vector3(0f, 0.34f, -0.24f), new Vector3(0.1f, 0.14f, 0.1f), yellow);
            tail.transform.localRotation = Quaternion.Euler(-120f, 0f, 0f);
            Eyes2(new Vector3(0.09f, 0.63f, 0.28f), 0.06f, dark);
            foreach (var side in new[] { -1f, 1f })
            {
                var wing = Pivot(Body, "Wing", new Vector3(side * 0.2f, 0.36f, -0.02f), Vector3.zero);
                P(PrimitiveType.Sphere, wing, new Vector3(side * 0.03f, -0.02f, -0.02f), new Vector3(0.06f, 0.18f, 0.28f), yellow * 0.9f);
                _wings.Add(wing);
                Leg(side < 0 ? 0 : 1, new Vector3(side * 0.09f, 0.12f, 0f), 0.06f, 0.05f, orange);
            }
            var feather = SwayPivot(new Vector3(0f, 0.7f, 0.15f), new Vector3(-25f, 0f, 0f));
            Cone(feather, Vector3.zero, new Vector3(0.05f, 0.1f, 0.05f), yellow);
        }

        private void BuildTurtle(Color dark)
        {
            var shell = new Color(0.12f, 0.36f, 0.18f);
            var plate = new Color(0.35f, 0.62f, 0.3f);
            var skin = new Color(0.55f, 0.82f, 0.4f);
            _phaseFactor = TurtlePhaseFactor;
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.2f, -0.02f), new Vector3(0.62f, 0.4f, 0.72f), shell);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.39f, -0.02f), new Vector3(0.22f, 0.07f, 0.26f), plate);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.33f, 0.2f), new Vector3(0.2f, 0.07f, 0.2f), plate);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.33f, -0.24f), new Vector3(0.2f, 0.07f, 0.2f), plate);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.28f, 0.42f), new Vector3(0.18f, 0.17f, 0.22f), skin);
            Eyes2(new Vector3(0.07f, 0.33f, 0.5f), 0.05f, dark);
            var tail = Cone(Body, new Vector3(0f, 0.12f, -0.38f), new Vector3(0.06f, 0.1f, 0.06f), skin);
            tail.transform.localRotation = Quaternion.Euler(-100f, 0f, 0f);
            FourLegs(0.12f, 0.24f, 0.2f, -0.2f, 0.13f, skin);
        }

        private void BuildGoat(Color dark)
        {
            var white = new Color(0.97f, 0.97f, 0.95f);
            var gray = new Color(0.5f, 0.5f, 0.55f);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.55f, -0.02f), new Vector3(0.34f, 0.34f, 0.6f), white);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.7f, 0.26f), new Vector3(0.17f, 0.3f, 0.17f), white);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.82f, 0.34f), new Vector3(0.2f, 0.22f, 0.28f), white);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.78f, 0.48f), Vector3.one * 0.06f, dark);
            var beard = Cone(Body, new Vector3(0f, 0.74f, 0.44f), new Vector3(0.06f, 0.13f, 0.06f), white * 0.9f);
            beard.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            // Chifres curvos: cone grande para cima e cone menor virado para trás
            foreach (var side in new[] { -1f, 1f })
            {
                var lower = Cone(Body, new Vector3(side * 0.06f, 0.92f, 0.3f), new Vector3(0.06f, 0.16f, 0.06f), gray);
                lower.transform.localRotation = Quaternion.Euler(-15f, 0f, side * -15f);
                var upper = Cone(Body, new Vector3(side * 0.09f, 1.07f, 0.27f), new Vector3(0.045f, 0.12f, 0.045f), gray);
                upper.transform.localRotation = Quaternion.Euler(-60f, 0f, side * -25f);
                var ear = SwayPivot(new Vector3(side * 0.1f, 0.84f, 0.3f), new Vector3(0f, 0f, side * 70f));
                Cone(ear, Vector3.zero, new Vector3(0.06f, 0.12f, 0.04f), white);
            }
            Eyes2(new Vector3(0.09f, 0.86f, 0.42f), 0.05f, dark);
            var tail = Cone(Body, new Vector3(0f, 0.6f, -0.3f), new Vector3(0.06f, 0.1f, 0.06f), white);
            tail.transform.localRotation = Quaternion.Euler(-60f, 0f, 0f);
            FourLegs(0.38f, 0.1f, 0.2f, -0.22f, 0.06f, white * 0.92f);
        }

        private void BuildPenguin(Color dark)
        {
            var black = new Color(0.1f, 0.1f, 0.15f);
            var orange = new Color(1f, 0.6f, 0.12f);
            _rollDegrees = PenguinRollDegrees;
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.42f, 0f), new Vector3(0.38f, 0.64f, 0.36f), black);
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.4f, 0.09f), new Vector3(0.28f, 0.46f, 0.2f), new Color(0.97f, 0.97f, 0.97f));
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.8f, 0.03f), new Vector3(0.28f, 0.26f, 0.28f), black);
            var beak = Cone(Body, new Vector3(0f, 0.78f, 0.14f), new Vector3(0.1f, 0.12f, 0.1f), orange);
            beak.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Eyes2(new Vector3(0.07f, 0.84f, 0.15f), 0.06f, dark);
            foreach (var side in new[] { -1f, 1f })
            {
                var flipper = Pivot(Body, "Wing", new Vector3(side * 0.19f, 0.58f, 0f), Vector3.zero);
                P(PrimitiveType.Sphere, flipper, new Vector3(side * 0.02f, -0.12f, 0f), new Vector3(0.06f, 0.3f, 0.14f), black);
                _wings.Add(flipper);
                Leg(side < 0 ? 0 : 1, new Vector3(side * 0.1f, 0.1f, 0.03f), 0.05f, 0.12f, orange);
            }
        }

        private void BuildOther(Color color, Color dark)
        {
            P(PrimitiveType.Sphere, Body, new Vector3(0f, 0.32f, 0f), new Vector3(0.55f, 0.5f, 0.55f), color);
            foreach (var side in new[] { -1f, 1f })
            {
                var antenna = SwayPivot(new Vector3(side * 0.1f, 0.55f, 0.05f), new Vector3(0f, 0f, side * -25f));
                P(PrimitiveType.Cylinder, antenna, new Vector3(0f, 0.1f, 0f), new Vector3(0.025f, 0.1f, 0.025f), dark);
                P(PrimitiveType.Sphere, antenna, new Vector3(0f, 0.22f, 0f), Vector3.one * 0.07f, color * 0.7f);
            }
            Eyes2(new Vector3(0.1f, 0.4f, 0.24f), 0.1f, dark);
        }

        // ---------- Vida ----------

        private void Update()
        {
            var dt = Time.deltaTime;
            if (dt <= 0f || Body == null) return;
            _time += dt;
            Measure(dt);
            var rate = 1f - Mathf.Exp(-PoseRate * dt);
            var swingTarget = MaxSwingDegrees * Mathf.Clamp01(_speed / FullSwingSpeedMps);
            StepDegrees = Mathf.Lerp(StepDegrees, swingTarget, rate);
            _phase += _speed * PhasePerMeter * _phaseFactor * dt;

            var swing = Mathf.Sin(_phase);
            for (var i = 0; i < _legs.Length; i++)
                if (_legs[i] != null)
                    _legs[i].localRotation = Quaternion.Euler(_legSign[i] * _legFactor[i] * StepDegrees * swing, 0f, 0f);

            var still = Mathf.Clamp01(1f - _speed / FullSwingSpeedMps);
            var moving = 1f - still;
            AnimateSways(dt, rate, moving);
            AnimateBody(dt, rate, still);
            Blink(dt);
        }


        private void Measure(float dt)
        {
            var position = transform.position;
            var speed = 0f;
            if (_hasLast)
            {
                var delta = position - _lastPosition;
                delta.y = 0f;
                speed = delta.magnitude / dt;
                if (speed > TeleportSpeedMps) speed = 0f;
            }
            _lastPosition = position;
            _hasLast = true;
            _speed = speed;
        }

        private void OnEnable() { _hasLast = false; }

        private void AnimateSways(float dt, float rate, float moving)
        {
            var idle = Mathf.Sin(_time * IdleSwayHz * Mathf.PI * 2f) * IdleSwayDegrees;
            for (var i = 0; i < _sways.Count; i++)
            {
                var s = _sways[i];
                var target = (Scared ? s.Up : s.Rest) * Quaternion.Euler(0f, 0f, Scared ? 0f : idle * (i % 2 == 0 ? 1f : -1f));
                s.T.localRotation = Quaternion.Slerp(s.T.localRotation, target, rate);
            }
            if (_tail != null)
            {
                var amp = 15f + 20f * moving;
                var hz = 0.8f + 2f * moving;
                _tail.localRotation = Quaternion.Euler(0f, amp * Mathf.Sin(_time * hz * Mathf.PI * 2f), 0f);
            }
            for (var i = 0; i < _wings.Count; i++)
            {
                var side = i == 0 ? -1f : 1f;
                var flap = _flapIdleHz > 0f
                    ? BatFlapBaseDegrees + BatFlapSwingDegrees * Mathf.Sin(_time * _flapIdleHz * Mathf.PI * 2f)
                    : 10f + WingFlapDegrees * moving * Mathf.Sin(_phase * 2f);
                _wings[i].localRotation = Quaternion.Euler(0f, 0f, side * flap);
            }
        }

        private void AnimateBody(float dt, float rate, float still)
        {
            var breath = 1f + BreathAmplitude * Mathf.Sin(_time * BreathHz * Mathf.PI * 2f) * still;
            Body.localScale = new Vector3(1f, breath, 1f);

            var bodyY = 0f;
            if (_species == "bunny") bodyY = BunnyHopM * Mathf.Abs(Mathf.Sin(_phase)) * (1f - still);
            Body.localPosition = new Vector3(0f, bodyY, 0f);
            // Pinguim balança de um lado para o outro no ritmo do passo (um ciclo por passada)
            var roll = _rollDegrees * Mathf.Sin(_phase) * (1f - still);
            Body.localRotation = Quaternion.Euler(0f, 0f, roll);

            var hopTarget = 0f;
            if (Happy)
            {
                _happyClock += dt;
                hopTarget = HappyHopM * Mathf.Abs(Mathf.Sin(_happyClock * HappyHopHz * Mathf.PI));
            }
            _hopY = Happy ? hopTarget : Mathf.Lerp(_hopY, 0f, rate);
            _hop.localPosition = new Vector3(0f, _hopY, 0f);
        }

        private void Blink(float dt)
        {
            if (_random == null)
            {
                _random = new System.Random(BlinkSeed);
                _nextBlink = NextBlinkInterval();
            }
            var blinkY = 1f;
            if (_blinkLeft > 0f)
            {
                _blinkLeft -= dt;
                blinkY = BlinkScaleY;
            }
            else
            {
                _nextBlink -= dt;
                if (_nextBlink <= 0f)
                {
                    _blinkLeft = BlinkSeconds;
                    _nextBlink = NextBlinkInterval();
                    Blinks++;
                    blinkY = BlinkScaleY;
                }
            }
            for (var i = 0; i < _eyes.Count; i++)
            {
                var b = _eyeBase[i] * _eyeFactor;
                _eyes[i].localScale = new Vector3(b.x, b.y * blinkY, b.z);
            }
        }

        private float NextBlinkInterval() => BlinkMinS + (float)_random.NextDouble() * (BlinkMaxS - BlinkMinS);
    }
}
