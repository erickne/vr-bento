using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Escada, rede ou corda de subir: segura a criança e a leva para cima ou para baixo.</summary>
    public sealed class Ladder : MechanicBehaviour
    {
        private const float ClimbSpeed = 2.2f;       // m/s
        private const float GrabRadius = 0.7f;       // m do pé em que a criança agarra andando
        private const float FallGrabHalfWidth = 0.6f;// m de cada lado em que agarra caindo
        private const float FallGrabDepth = 0.45f;   // m à frente e atrás em que agarra caindo
        private const float FootBelow = 0.3f;        // m abaixo do pé que ainda conta como "no pé"
        private const float FootAbove = 0.6f;        // m acima do pé que ainda conta como "no pé"
        private const float StandOff = 0.25f;        // m que a criança fica à frente da escada
        private const float TopStep = 0.7f;          // m adiante, em cima, onde a criança fica de pé ao chegar
        private const float TopLift = 0.05f;         // m acima do topo ao soltar, para não afundar
        private const float SettleSeconds = 0.2f;    // s parada em cima ao chegar, antes de andar de novo
        private const float PushThreshold = 0.3f;    // quanto do direcional vale como "para a frente"
        private const float JumpBack = 3f;           // m/s para trás ao pular
        private const float JumpUp = 4f;             // m/s para cima ao pular
        private const float JumpSide = 3f;           // m/s de lado ao pular com o direcional de lado
        private const float TopReach = 0.8f;         // m do topo em que pular (sem direcional) já leva para cima
        private const float LungeUp = 1f;            // m que o pulo para a frente sobe no meio da escada
        private const float RegrabSeconds = 0.5f;    // s sem agarrar de novo depois de soltar
        // Patamar de cima (cartão 84): sem chão no topo, a escada faz um.
        private const float LedgeDepth = 1.5f;       // m de fundo do patamar
        private const float LedgeMargin = 0.3f;      // m a mais de cada lado da escada
        private const float LedgeMinWidth = 1.2f;    // m de largura mínima
        private const float LedgeThick = 0.15f;      // m de espessura
        private const float LedgeLiftM = 0.03f;    // m que o desenho do patamar sobe sobre o colisor (cartão 114)
        private const float LedgeGap = 0.08f;        // m entre a escada e o patamar (o corpo sobe sem encostar)
        private const float FloorTolerance = 0.35f;  // m acima ou abaixo do topo que ainda conta como chão do topo
        private const float BridgeReach = 4f;        // m adiante em que um chão longe ganha uma ponte até ele
        private const float HeadRoom = 1.6f;         // m livres acima do patamar para a criança ficar de pé
        private const float PostWidth = 0.12f;       // m das estacas do patamar
        private const float PostMax = 30f;           // m máximos que as estacas descem

        private float _height = 4f;
        private float _y;                            // altura da criança na escada, em metros desde o pé
        private float _cooldown;
        private float _settle;                       // s que ainda segura a criança parada em cima
        private float _width = 0.7f;                 // m de largura do que se sobe
        private float _landY;                        // altura (local) do chão onde chega em cima
        private float _landZ = TopStep;              // m adiante onde chega em cima

        /// <summary>O que tem em cima: "floor" (chão que já existia), "ledge" (patamar), "bridge" (ponte até o chão), "blocked" (parede).</summary>
        public string Landing { get; private set; } = "";

        /// <summary>Verdadeiro enquanto a escada segura a criança.</summary>
        public bool Climbing { get; private set; }

        protected override void OnInit(Params args)
        {
            _height = Mathf.Max(1f, args.GetFloat("h", 4f));
            _landY = _height;
            transform.Rotate(0f, args.GetFloat("yaw", 0f), 0f);
            var look = args.GetString("look", "ladder");
            _width = look == "net" ? 1.25f : look == "rope" ? 0.25f : 0.7f;
            Build(look);
        }

        // Depois de toda a fase montada (o chão de cima pode vir de outra peça), vê se há onde ficar de pé em cima.
        private void Start() => Survey();

        private void Build(string look)
        {
            var wood = new Color(0.62f, 0.42f, 0.2f);
            var rope = new Color(0.85f, 0.75f, 0.5f);
            if (Vida.On) { BuildSoft(look, wood, rope); return; }
            switch (look)
            {
                case "net":
                    for (var i = 0; i <= Mathf.RoundToInt(_height / 0.4f); i++)
                        Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, i * 0.4f, 0f), new Vector3(1.2f, 0.05f, 0.05f), rope);
                    for (var i = -2; i <= 2; i++)
                        Art.Part(PrimitiveType.Cube, transform, new Vector3(i * 0.3f, _height * 0.5f, 0f), new Vector3(0.05f, _height, 0.05f), rope);
                    break;
                case "rope":
                    Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, _height * 0.5f, 0f), new Vector3(0.12f, _height * 0.5f, 0.12f), rope);
                    for (var i = 1; i < Mathf.FloorToInt(_height / 0.5f); i++)
                        Art.Part(PrimitiveType.Sphere, transform, new Vector3(0f, i * 0.5f, 0f), new Vector3(0.22f, 0.22f, 0.22f), wood);
                    break;
                default:
                    for (var side = -1; side <= 1; side += 2)
                        Art.Part(PrimitiveType.Cube, transform, new Vector3(side * 0.3f, _height * 0.5f, 0f), new Vector3(0.08f, _height, 0.08f), wood);
                    for (var i = 1; i <= Mathf.FloorToInt(_height / 0.4f); i++)
                        Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, i * 0.4f - 0.2f, 0f), new Vector3(0.6f, 0.06f, 0.06f), wood);
                    break;
            }
        }

        // As mesmas barras, roliças: pernas e degraus de torno, corda com nós redondos, rede de cordas.
        private void BuildSoft(string look, Color wood, Color rope)
        {
            switch (look)
            {
                case "net":
                    for (var i = 0; i <= Mathf.RoundToInt(_height / 0.4f); i++)
                        PecaMesh.Stick(transform, new Vector3(-0.6f, i * 0.4f, 0f), 0.025f, 1.2f, rope, 0f, 5, Vector3.right);
                    for (var i = -2; i <= 2; i++)
                        PecaMesh.Stick(transform, new Vector3(i * 0.3f, 0f, 0f), 0.025f, _height, rope, 0f, 5);
                    break;
                case "rope":
                    PecaMesh.Stick(transform, Vector3.zero, 0.06f, _height, rope);
                    var knot = RoundMesh.Lathe(new[]
                    {
                        new Vector2(0f, -0.09f), new Vector2(0.08f, -0.06f), new Vector2(0.11f, 0f), new Vector2(0.08f, 0.06f), new Vector2(0f, 0.09f),
                    }, 6);
                    for (var i = 1; i < Mathf.FloorToInt(_height / 0.5f); i++)
                        Art.Soft(knot, transform, new Vector3(0f, i * 0.5f, 0f), wood);
                    break;
                default:
                    for (var side = -1; side <= 1; side += 2)
                        PecaMesh.Stick(transform, new Vector3(side * 0.3f, 0f, 0f), 0.04f, _height, wood);
                    for (var i = 1; i <= Mathf.FloorToInt(_height / 0.4f); i++)
                        PecaMesh.Stick(transform, new Vector3(-0.3f, i * 0.4f - 0.2f, 0f), 0.03f, 0.6f, wood, 0f, 5, Vector3.right);
                    break;
            }
        }

        private void Update()
        {
            if (Player == null) return;
            _cooldown = Mathf.Max(0f, _cooldown - Time.deltaTime);
            if (_settle > 0f)
            {
                _settle -= Time.deltaTime;
                if (_settle <= 0f && Player.Held)
                {
                    Player.Held = false;
                    Player.Launch(Vector3.zero);
                }
                return;
            }
            var input = Game.Input != null ? Game.Input.Frame : default;

            if (Climbing)
            {
                if (!Player.Held) { Climbing = false; return; } // outra peça assumiu a criança
                Climb(input);
            }
            else if (_cooldown <= 0f && !Player.Held && CanGrab(input))
            {
                Grab();
            }
        }

        /// <summary>No pé, andando contra a escada; ou caindo rente a ela.</summary>
        private bool CanGrab(InputFrame input)
        {
            var local = transform.InverseTransformPoint(Player.Body.position);
            if (Player.Grounded)
            {
                var flat = new Vector2(local.x, local.z).magnitude;
                return input.Move.y > PushThreshold && flat < GrabRadius && local.z < 0.3f
                    && local.y > -FootBelow && local.y < FootAbove;
            }
            return Player.Velocity.y < 0f && Mathf.Abs(local.x) <= FallGrabHalfWidth && Mathf.Abs(local.z) <= FallGrabDepth
                && local.y > FootAbove && local.y < _height;
        }

        private void Grab()
        {
            _y = Mathf.Clamp(transform.InverseTransformPoint(Player.Body.position).y, 0f, _height);
            Climbing = true;
            Game.Audio.Play(Cue.Grab, Player.Body.position, 0.6f);
            Player.Held = true;
            Player.Body.rotation = Quaternion.LookRotation(transform.forward, Vector3.up);
            Place(_y);
        }

        private void Climb(InputFrame input)
        {
            if (input.JumpPressed)
            {
                Jump(input.Move);
                return;
            }
            var dir = input.Move.y > PushThreshold ? 1f : input.Move.y < -PushThreshold ? -1f : 0f;
            if (dir != 0f && Mathf.Floor(_y / 0.45f) != Mathf.Floor((_y + dir * ClimbSpeed * Time.deltaTime) / 0.45f)) Game.Audio.Play(Cue.Climb, Player.Body.position, 0.5f);
            _y += dir * ClimbSpeed * Time.deltaTime;
            if (_y >= _height) Arrive();
            else if (_y <= 0f && dir < 0f)
            {
                Release();
                Place(0f);
                Player.Launch(Vector3.zero);
            }
            else Place(_y);
        }

        /// <summary>Pula para onde a criança manda: para trás, de lado, ou para a frente (perto do topo, para cima dele).</summary>
        private void Jump(Vector2 move)
        {
            var back = move.y < -PushThreshold && -move.y >= Mathf.Abs(move.x);
            var side = !back && Mathf.Abs(move.x) > PushThreshold && Mathf.Abs(move.x) > move.y;
            var forward = !back && !side && (move.y > PushThreshold || _height - _y <= TopReach);
            if (side)
            {
                Release();
                Player.Launch(transform.right * (Mathf.Sign(move.x) * JumpSide) - transform.forward * (JumpBack * 0.3f) + Vector3.up * JumpUp);
            }
            else if (forward && _height - _y <= TopReach + LungeUp)
            {
                // Perto do topo: sobe de uma vez e fica de pé em cima (um pulo de verdade podia bater na beirada e cair).
                Arrive();
            }
            else if (forward)
            {
                // Longe do topo: um impulso escada acima, sem soltar (para a frente é a escada).
                _y = Mathf.Min(_height, _y + LungeUp);
                Place(_y);
            }
            else
            {
                Release();
                Player.Launch(-transform.forward * JumpBack + Vector3.up * JumpUp);
            }
        }

        /// <summary>Chegou em cima: de pé no chão do topo, de frente, parada um instante para não sair andando.</summary>
        private void Arrive()
        {
            Climbing = false;
            _cooldown = RegrabSeconds;
            _settle = SettleSeconds;     // continua segurando (Held) até soltar no Update
            Player.Body.position = transform.TransformPoint(new Vector3(0f, _landY + TopLift, _landZ));
            Player.Body.rotation = Quaternion.LookRotation(transform.forward, Vector3.up);
            Physics.SyncTransforms();
        }

        private void Place(float y)
        {
            Player.Body.position = transform.TransformPoint(new Vector3(0f, y, -StandOff));
            (Player as PlayerMotor)?.Avatar.HoldAt(Player.Body.position, true); // sobe mão a mão
            Physics.SyncTransforms(); // o CharacterController lê a posição do transform
        }

        private void Release()
        {
            Climbing = false;
            _cooldown = RegrabSeconds;
            if (Player != null) Player.Held = false;
        }

        private void OnDestroy()
        {
            if ((Climbing || _settle > 0f) && Player != null) Player.Held = false;
            Climbing = false;
            _settle = 0f;
        }

        // ---------- Patamar de cima ----------

        /// <summary>
        /// Procura chão no topo (terreno, laje, andar de outra peça). Sem chão: faz um patamar de madeira rente ao topo;
        /// chão um pouco adiante: estica o patamar até ele (ponte). Parede no lugar: não faz nada.
        /// </summary>
        private void Survey()
        {
            Physics.SyncTransforms();
            var half = Mathf.Max(LedgeMinWidth, _width + 2f * LedgeMargin) * 0.5f;
            var full = true;
            for (var z = 0.35f; z <= 1.1f; z += 0.35f)
                for (var x = -1; x <= 1; x++)
                    if (!FloorAt(new Vector3(x * Mathf.Min(0.3f, half - 0.1f), 0f, z), out _)) full = false;
            if (full)
            {
                FloorAt(new Vector3(0f, 0f, TopStep), out var y);
                _landY = Mathf.Max(_height, y);
                Landing = "floor";
                return;
            }
            // Chão mais adiante, na altura do topo: o patamar vira ponte até ele.
            var depth = LedgeDepth;
            var bridged = false;
            for (var z = LedgeGap + 0.25f; z <= BridgeReach; z += 0.25f)
            {
                if (!FloorAt(new Vector3(0f, 0f, z), out _) || !FloorAt(new Vector3(0f, 0f, z + 0.25f), out _)) continue;
                if (z + 0.4f > LedgeDepth) { depth = z + 0.4f - LedgeGap; bridged = true; }
                break;
            }
            if (Blocked(half, depth))
            {
                if (!bridged || Blocked(half, LedgeDepth)) { NoRoom(); return; }
                depth = LedgeDepth; bridged = false;
            }
            BuildLedge(half, depth, !bridged);
            _landY = _height;
            Landing = bridged ? "bridge" : "ledge";
        }

        // Sem lugar para um patamar (parede, teto baixo, andar de casa): chega no chão que houver mais perto da escada.
        private void NoRoom()
        {
            for (var z = TopStep; z >= 0.35f; z -= 0.05f)
            {
                if (!FloorAt(new Vector3(0f, 0f, z), out var y)) continue;
                _landZ = z;
                _landY = Mathf.Max(_height, y);
                Landing = "floor";
                return;
            }
            Landing = "blocked";
            Debug.LogWarning($"Bento: escada {name} em {transform.position} chega numa parede, sem chão em cima.");
        }

        // Há chão (de outra coisa) neste ponto local, na altura do topo? y = altura local do chão achado.
        private bool FloorAt(Vector3 local, out float y)
        {
            y = _height;
            var from = transform.TransformPoint(new Vector3(local.x, _height + HeadRoom, local.z));
            var best = float.NegativeInfinity;
            foreach (var hit in Physics.RaycastAll(from, Vector3.down, HeadRoom + FloorTolerance + 0.05f, ~0, QueryTriggerInteraction.Ignore))
                if (!Mine(hit.collider) && hit.point.y > best) best = hit.point.y;
            if (float.IsNegativeInfinity(best)) return false;
            y = best - transform.position.y;
            return Mathf.Abs(y - _height) <= FloorTolerance;
        }

        // Alguma coisa ocupa o espaço onde a criança ficaria de pé em cima?
        private bool Blocked(float half, float depth)
        {
            var center = transform.TransformPoint(new Vector3(0f, _height + 0.15f + HeadRoom * 0.5f, LedgeGap + depth * 0.5f));
            var extents = new Vector3(half - 0.05f, HeadRoom * 0.5f - 0.1f, depth * 0.5f - 0.05f);
            foreach (var c in Physics.OverlapBox(center, extents, transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                if (!Mine(c)) return true;
            return false;
        }

        // Colisor que não conta como chão nem parede: da própria escada ou da criança.
        private bool Mine(Collider c) =>
            c.transform.IsChildOf(transform) || (Player != null && Player.Body != null && c.transform.IsChildOf(Player.Body)) || c is CharacterController;

        private void BuildLedge(float half, float depth, bool posts)
        {
            var wood = StructureMechanics.LookColor("wood");
            var ledge = new GameObject("TopLedge");
            ledge.transform.SetParent(transform, false);
            ledge.transform.localPosition = new Vector3(0f, _height - LedgeThick * 0.5f, LedgeGap + depth * 0.5f);
            var box = ledge.AddComponent<BoxCollider>();
            // Cartão 114: o colisor sobe junto com o desenho (LedgeLiftM): o pé fica em cima da tábua, não afundado nela.
            box.center = new Vector3(0f, LedgeLiftM * 0.5f, 0f);
            box.size = new Vector3(half * 2f, LedgeThick + LedgeLiftM, depth);
            // Tábuas atravessadas, uma a cada 0,3 m, como o deque.
            var count = Mathf.Max(1, Mathf.RoundToInt(depth / 0.3f));
            for (var i = 0; i < count; i++)
            {
                var shade = i % 2 == 0 ? wood : Color.Lerp(wood, Color.black, 0.12f);
                var at = new Vector3(0f, LedgeLiftM, -depth * 0.5f + depth * (i + 0.5f) / count);   // cartão 114: tábuas 3 cm acima do chão do topo, para não brigar com o chão do topo
                var size = new Vector3(half * 2f, LedgeThick, depth / count - 0.02f);
                if (Vida.On) PecaMesh.Plank(ledge.transform, at, size, shade, i, 1);
                else Art.Part(PrimitiveType.Cube, ledge.transform, at, size, shade);
            }
            if (!posts) return;
            // Duas estacas nos cantos de fora até o chão, para o patamar não boiar.
            var dark = Color.Lerp(wood, Color.black, 0.3f);
            for (var sx = -1; sx <= 1; sx += 2)
            {
                var corner = new Vector3(sx * (half - PostWidth), _height - LedgeThick, LedgeGap + depth - PostWidth);
                var from = transform.TransformPoint(corner);
                var drop = PostMax;
                foreach (var hit in Physics.RaycastAll(from, Vector3.down, PostMax, ~0, QueryTriggerInteraction.Ignore))
                    if (!Mine(hit.collider)) drop = Mathf.Min(drop, hit.distance);
                if (drop >= PostMax) continue;
                Art.Part(PrimitiveType.Cube, transform, corner - Vector3.up * (drop * 0.5f), new Vector3(PostWidth, drop, PostWidth), dark);
            }
        }
    }
}
