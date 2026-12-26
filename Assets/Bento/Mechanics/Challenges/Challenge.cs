using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Base dos desafios de travessia (cartão 67). Cuida do que todos repetem: pisos sólidos que se mexem e levam a
    /// criança (andando, girando ou balançando), perigo que manda de volta ao ponto seguro com espera entre um e
    /// outro, sombra no chão do que voa ou cai, avisos sonoros só para quem está perto e o botão de usar.
    /// A peça monta o desenho em Build e anima em Tick; a base mexe a criança depois do Tick.
    /// </summary>
    public abstract class Challenge : MechanicBehaviour
    {
        private const float HurtCooldown = 1.2f;     // s sem tirar outro coração da mesma peça
        private const float HearMeters = 16f;        // m até onde os avisos tocam
        private const float OnAbove = 0.45f;         // m acima do piso que ainda contam como "em cima"
        private const float OnBelow = 0.25f;         // m abaixo do piso que ainda contam
        private const float OnMargin = 0.15f;        // m de folga na borda do piso
        private const float ShadowProbe = 40f;       // m que a sombra procura chão para baixo
        private const float ShadowWallProbe = 0.1f;  // m acima do chão em que a sombra procura parede em volta
        protected const float FallMeters = 3f;       // m de queda no vão até voltar ao ponto seguro

        /// <summary>Um piso da peça: a origem fica no meio do topo; o colisor desce Size.y.</summary>
        protected sealed class Pad
        {
            public Transform T;
            public BoxCollider Box;
            public Vector3 Size;
            /// <summary>Quanto o piso empurra a criança por segundo, no espaço local dele (esteira, tronco).</summary>
            public Vector3 Belt;
            internal Matrix4x4 Before;
            /// <summary>Colisor com a forma do desenho (disco, tronco), quando a caixa não serve; a caixa vira só gatilho.</summary>
            public Collider Shape;
            /// <summary>Raio do piso redondo (0 = caixa), para saber se a criança está em cima.</summary>
            public float Radius;
            /// <summary>O piso está segurando (colisor ligado)?</summary>
            public bool Solid
            {
                get => Box.enabled;
                set { Box.enabled = value; if (Shape != null) Shape.enabled = value; }
            }
        }

        private static Mesh _cylinder;

        /// <summary>
        /// Piso redondo: o colisor vira um cilindro de raio radius, igual ao desenho. A caixa de lado 1,6 r deixava a borda
        /// desenhada sem chão e as quinas de chão invisível (cartão 76).
        /// </summary>
        protected void Round(Pad pad, float radius)
        {
            if (_cylinder == null)
            {
                var probe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _cylinder = probe.GetComponent<MeshFilter>().sharedMesh;
                Destroy(probe);
            }
            var shape = new GameObject("Round");
            shape.transform.SetParent(pad.T, false);
            shape.transform.localPosition = new Vector3(0f, -pad.Size.y * 0.5f, 0f);
            shape.transform.localScale = new Vector3(radius * 2f, pad.Size.y * 0.5f, radius * 2f);
            var mc = shape.AddComponent<MeshCollider>();
            mc.sharedMesh = _cylinder;
            mc.convex = true;
            UseShape(pad, mc, radius);
        }

        /// <summary>Troca a caixa do piso por outro colisor (a caixa fica só para o "está em cima").</summary>
        protected static void UseShape(Pad pad, Collider shape, float radius)
        {
            pad.Box.isTrigger = true;
            pad.Shape = shape;
            pad.Radius = radius;
            shape.enabled = pad.Box.enabled;
        }

        private sealed class Shade { public Transform Follow, Disc; public float Radius; }

        private readonly List<Pad> _pads = new List<Pad>();
        private readonly List<Shade> _shades = new List<Shade>();
        private float _hurtLeft;
        private bool _usePrev = true;                // começa "apertado": o botão que trouxe a criança não conta

        /// <summary>O piso em que a criança estava no começo deste quadro (null = nenhum).</summary>
        protected Pad Riding { get; private set; }
        /// <summary>Quantas vezes esta peça mandou a criança de volta (para os testes).</summary>
        public int Hurts { get; private set; }
        /// <summary>A criança está em cima de algum piso da peça?</summary>
        public bool PlayerOn => Riding != null;

        protected sealed override void OnInit(Params args)
        {
            Build(args);
            foreach (var pad in _pads) pad.Before = pad.T.localToWorldMatrix;
        }

        /// <summary>Monta o desenho e lê os argumentos.</summary>
        protected abstract void Build(Params args);
        /// <summary>Anima a peça. Chamado a cada quadro, antes de a base levar a criança junto com o piso.</summary>
        protected abstract void Tick(float dt);

        protected virtual void Update()
        {
            var dt = Time.deltaTime;
            _hurtLeft -= dt;
            for (var i = 0; i < _pads.Count; i++) _pads[i].Before = _pads[i].T.localToWorldMatrix;
            Riding = FindRiding();
            Tick(dt);
            Carry(dt);
            for (var i = 0; i < _shades.Count; i++) PlaceShade(_shades[i]);
        }

        // ---- Pisos ----

        /// <summary>
        /// Cria um piso de tamanho size (largura x, altura y, comprimento z) com o topo em localTop.
        /// moving = vai se mexer (ganha corpo cinemático, para a física não recalcular tudo a cada quadro).
        /// </summary>
        private const float PadLiftM = 0.03f;

        protected Pad AddPad(Transform parent, Vector3 localTop, Vector3 size, bool moving = true, string name = "Pad")
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent != null ? parent : transform, false);
            // Cartão 114: piso que fica parado sobe 3 cm (desenho e colisor juntos): o topo rente ao chão brigava com o terreno.
            t.localPosition = moving ? localTop : localTop + Vector3.up * PadLiftM;
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -size.y * 0.5f, 0f);
            box.size = size;
            if (moving) t.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            var pad = new Pad { T = t, Box = box, Size = size };
            pad.Before = t.localToWorldMatrix;
            _pads.Add(pad);
            return pad;
        }

        /// <summary>Os pés da criança estão em cima deste piso (ligado)?</summary>
        protected bool IsOn(Pad pad)
        {
            if (Player == null || pad == null || !pad.Box.enabled || !pad.T.gameObject.activeInHierarchy) return false;
            var local = pad.T.InverseTransformPoint(Player.Body.position);
            var across = pad.Radius > 0f && pad.Shape is MeshCollider
                ? new Vector2(local.x, local.z).magnitude <= pad.Radius + OnMargin
                : Mathf.Abs(local.x) <= Mathf.Max(pad.Size.x * 0.5f, pad.Radius) + OnMargin && Mathf.Abs(local.z) <= pad.Size.z * 0.5f + OnMargin;
            return across && local.y <= OnAbove && local.y >= -OnBelow;
        }

        private Pad FindRiding()
        {
            if (Player == null || Player.Held || !Player.Grounded) return null;
            for (var i = 0; i < _pads.Count; i++) if (IsOn(_pads[i])) return _pads[i];
            return null;
        }

        // Leva a criança junto: o ponto dos pés, preso ao piso, vai para onde o piso foi neste quadro.
        private void Carry(float dt)
        {
            var pad = Riding;
            if (pad == null || Player == null || Player.Held || !pad.Box.enabled) return;
            var feet = Player.Body.position;
            var local = pad.Before.inverse.MultiplyPoint3x4(feet);
            var now = pad.T.localToWorldMatrix.MultiplyPoint3x4(local);
            if (pad.Belt.sqrMagnitude > 0f) now += pad.T.TransformVector(pad.Belt) * dt;
            if ((now - feet).sqrMagnitude < 1e-10f) return;
            Player.Body.position = now;
            Physics.SyncTransforms(); // o CharacterController lê a posição do transform
        }

        // ---- Perigo ----

        /// <summary>Manda a criança de volta ao ponto seguro (tira um coração), com faíscas e som. Falso se ainda está na espera.</summary>
        protected bool Hurt(Color sparks)
        {
            if (Player == null || _hurtLeft > 0f) return false;
            _hurtLeft = HurtCooldown;
            Hurts++;
            var at = Player.Center;
            Game.Audio.Play(Cue.Whoosh, at, 0.6f);
            Burst.Play(transform, at, sparks, 12, 3f, 0.6f, 0.14f, 2f);
            Player.Respawn();
            return true;
        }

        /// <summary>
        /// Golpe de perigo que se desvia (serra, marreta, chão quente): tira um coração, empurra para longe de from e dá 2 s
        /// de proteção, sem mandar a criança de volta ao ponto seguro (só quando os corações acabam o app faz isso).
        /// Falso se ainda está na espera da peça ou se a criança está protegida.
        /// </summary>
        protected bool Strike(Color sparks, Vector3? from = null)
        {
            if (Player == null || _hurtLeft > 0f || !Damage.CanHit(Game)) return false;
            _hurtLeft = HurtCooldown;
            Hurts++;
            var at = Player.Center;
            Game.Audio.Play(Cue.Whoosh, at, 0.6f);
            Burst.Play(transform, at, sparks, 12, 3f, 0.6f, 0.14f, 2f);
            return Damage.Hit(Game, "perigo", from ?? transform.position);
        }

        /// <summary>A criança (pés) está dentro da caixa local de centro center e tamanho size deste objeto ou de t?</summary>
        protected bool FeetInside(Transform t, Vector3 center, Vector3 size)
        {
            if (Player == null) return false;
            var local = t.InverseTransformPoint(Player.Body.position) - center;
            return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.y) <= size.y * 0.5f && Mathf.Abs(local.z) <= size.z * 0.5f;
        }

        /// <summary>O corpo da criança (uma cápsula de 1,2 m) encosta na bola de raio radius em point?</summary>
        protected bool Touches(Vector3 point, float radius)
        {
            if (Player == null) return false;
            var feet = Player.Body.position;
            var y = Mathf.Clamp(point.y, feet.y + 0.3f, feet.y + 0.9f);
            var near = new Vector3(feet.x, y, feet.z);
            return (near - point).sqrMagnitude <= (radius + 0.3f) * (radius + 0.3f);
        }

        /// <summary>Guarda o ponto seguro onde a criança está (antes de um trecho sobre o vazio).</summary>
        protected void SafePoint(Vector3 world)
        {
            if (Player != null && (Player.RespawnPoint - world).sqrMagnitude > 0.01f) Player.RespawnPoint = world;
        }

        /// <summary>
        /// Queda de verdade no vão: se os pés estão dentro da pegada (caixa local centro/tamanho no plano) e mais de
        /// FallMeters abaixo da borda (y local 0), volta ao ponto seguro custando um coração. Antes do guarda do nível.
        /// </summary>
        protected bool FellInto(Vector3 center, Vector2 footprint)
        {
            if (Player == null) return false;
            var local = transform.InverseTransformPoint(Player.Body.position) - center;
            if (Mathf.Abs(local.x) > footprint.x * 0.5f || Mathf.Abs(local.z) > footprint.y * 0.5f) return false;
            if (local.y + center.y > -FallMeters) return false;
            return Hurt(new Color(0.8f, 0.85f, 1f));
        }

        /// <summary>
        /// Cria outra peça registrada (por exemplo os ventos do cartão 60) como filha desta, em pos local, virada
        /// yaw graus a mais. Nulo se o nome não existe no catálogo: o combinado continua sem ela.
        /// </summary>
        protected GameObject SpawnPiece(string name, Vector3 local, float yaw, string args)
        {
            if (Game?.Mechanics == null || !Game.Mechanics.Has(name)) return null;
            return Game.Mechanics.Spawn(name, new SpawnContext
            {
                Game = Game,
                Parent = transform,
                Position = transform.TransformPoint(local),
                Yaw = transform.eulerAngles.y + yaw,
                Args = new Params(args),
            });
        }

        // ---- Aviso ----

        /// <summary>Toca o som se a criança estiver perto o bastante para ele importar.</summary>
        protected void Sound(string cue, Vector3 at, float volume = 0.5f)
        {
            if (PlayerWithin(at, HearMeters)) Game.Audio.Play(cue, at, volume);
        }

        /// <summary>Sombra redonda no chão embaixo de follow (o que voa, cai ou balança). Procura o chão a cada quadro.</summary>
        // Sombra no fundo de um vão encolhe para não entrar na parede ao lado (cartão 91).
        private static float Room(Vector3 floor, float radius)
        {
            var from = floor + Vector3.up * ShadowWallProbe;
            for (var k = 0; k < 8; k++)
                if (Physics.Raycast(from, Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward, out var wall, radius, ~0, QueryTriggerInteraction.Ignore))
                    radius = Mathf.Max(0.05f, wall.distance);
            return radius;
        }

        protected Transform Shadow(Transform follow, float radius)
        {
            var disc = ChallengeArt.Disc(transform, Vector3.zero, radius, ChallengeArt.ShadowColor).transform;
            disc.name = "Shadow";
            var shade = new Shade { Follow = follow, Disc = disc, Radius = radius };
            _shades.Add(shade);
            PlaceShade(shade);
            return disc;
        }

        private static void PlaceShade(Shade s)
        {
            if (s.Follow == null || !s.Follow.gameObject.activeInHierarchy) { s.Disc.gameObject.SetActive(false); return; }
            var from = s.Follow.position + Vector3.down * 0.6f;
            if (Physics.Raycast(from, Vector3.down, out var hit, ShadowProbe, ~0, QueryTriggerInteraction.Ignore))
            {
                s.Disc.gameObject.SetActive(true);
                s.Disc.position = hit.point + Vector3.up * 0.03f;
                var near = Mathf.Clamp01(1f - hit.distance / 12f);
                var radius = Room(hit.point, s.Radius * (0.6f + 0.4f * near));
                s.Disc.localScale = new Vector3(radius * 2f, 0.01f, radius * 2f);
            }
            else s.Disc.gameObject.SetActive(false);
        }

        // ---- Botão de usar ----

        /// <summary>A criança apertou usar (borda) a menos de radius metros de world?</summary>
        protected bool UsePressed(Vector3 world, float radius)
        {
            var frame = Game.Input != null ? Game.Input.Frame : default;
            var pressed = frame.UsePressed || frame.InteractPressed;
            var edge = pressed && !_usePrev;
            _usePrev = pressed;
            return edge && PlayerWithin(world, radius);
        }

        /// <summary>A criança segura usar a menos de radius metros de world?</summary>
        protected bool UseHeld(Vector3 world, float radius)
        {
            var frame = Game.Input != null ? Game.Input.Frame : default;
            return (frame.UseHeld || frame.UsePressed || frame.InteractPressed) && PlayerWithin(world, radius);
        }

        /// <summary>Pulo apertado neste quadro (para soltar do balão, da barra, da bolha).</summary>
        protected bool JumpPressed => Game.Input != null && Game.Input.Frame.JumpPressed;

        /// <summary>A direção em que a criança empurra o controle, no mundo (plano), de 0 a 1.</summary>
        protected Vector3 MoveWorld()
        {
            if (Game.Input == null || Game.Camera == null) return Vector3.zero;
            var m = Game.Input.Frame.Move;
            var fwd = Game.Camera.PlanarForward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
            fwd.Normalize();
            var right = Vector3.Cross(Vector3.up, fwd);
            return fwd * m.y + right * m.x;
        }

        /// <summary>Repete o valor no ciclo de period segundos (0 a 1).</summary>
        protected static float Phase(float time, float period) => period <= 0f ? 0f : Mathf.Repeat(time / period, 1f);
    }
}
