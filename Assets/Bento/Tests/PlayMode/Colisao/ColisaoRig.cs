using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>
    /// Uma partida com uma cópia da peça e o corpo de verdade como a criança dela (cartão 76): a peça leva, empurra,
    /// segura e devolve esse corpo, como no jogo. Várias partidas lado a lado, longe uma da outra, testam vários
    /// caminhos ao mesmo tempo sem um corpo atrapalhar o outro.
    /// </summary>
    public sealed class ColisaoRig
    {
        /// <summary>m entre uma partida e a próxima: as maiores construções cabem com folga.</summary>
        public const float SpacingM = 150f;
        private const float ReachM = 0.4f;          // m: perto assim do alvo, chegou

        public GameContext Game;
        public ScriptedInput Input;
        public PlayerMotor Motor;
        public GameObject Piece;
        public Vector3 Offset;
        /// <summary>Quantas vezes a criança voltou ao ponto seguro.</summary>
        public int Respawns;
        /// <summary>Primeira vez que o corpo entrou num colisor (null = nunca).</summary>
        public string Inside;
        private FakePlayer _fake;
        private GameObject _floor;
        private System.IDisposable _sub;

        private FakeCamera Cam => (FakeCamera)Game.Camera;

        /// <summary>Monta a partida número index: a peça em offset, com chão em floorY (NaN = sem chão).</summary>
        public static ColisaoRig Make(int index, string type, string args, float floorY = 0f, float yaw = 0f)
        {
            var rig = new ColisaoRig();
            rig.Game = TestKit.Game(out rig._fake, out rig.Input);
            rig._fake.Teleport(new Vector3(-5000f, 0f, -5000f), 0f);
            MechanicPacks.RegisterAll(rig.Game.Mechanics, typeof(BasicMechanics).Assembly);
            rig.Offset = new Vector3(index * SpacingM + 300f, 0f, 0f);
            if (!float.IsNaN(floorY))
            {
                rig._floor = TestKit.Floor(SpacingM * 0.9f, floorY);
                rig._floor.transform.position += rig.Offset;
            }
            rig.Piece = rig.Game.Mechanics.Spawn(type, TestKit.At(rig.Game, rig.Offset, args, yaw));
            rig._sub = rig.Game.Events.Subscribe<PlayerRespawned>(_ => rig.Respawns++);
            return rig;
        }

        /// <summary>Põe o corpo de verdade em at (mundo) e faz dele a criança da partida.</summary>
        public PlayerMotor Body(Vector3 at)
        {
            if (Motor == null) Motor = PlayerMotor.Create(Game, Game.LevelRoot);
            Motor.Teleport(at, 0f);
            Motor.RespawnPoint = at;
            return Motor;
        }

        /// <summary>Margem de terra (caixa sem ser da peça) com o topo em topLocal, do tamanho size, girada como a peça.</summary>
        public GameObject Bank(Vector3 topLocal, Vector3 size)
        {
            var bank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bank.name = "Bank";
            bank.transform.SetParent(Game.LevelRoot, false);
            bank.transform.rotation = Piece.transform.rotation;
            bank.transform.position = World(topLocal) - Vector3.up * (size.y * 0.5f);
            bank.transform.localScale = size;
            return bank;
        }

        /// <summary>Ponto local da peça (como a peça o desenhou) no mundo.</summary>
        public Vector3 World(Vector3 local) => Piece.transform.TransformPoint(local);

        /// <summary>Anda para target (só no plano), correndo se pedido, com um empurrão de lado (-1 a 1). Verdadeiro se chegou.</summary>
        public bool Steer(Vector3 target, bool run = true, float side = 0f)
        {
            var flat = target - Motor.Body.position;
            flat.y = 0f;
            if (flat.magnitude < ReachM) { Input.Held.Move = Vector2.zero; return true; }
            Cam.PlanarForward = flat.normalized;
            Input.Held.Move = new Vector2(side, 1f).normalized;
            Input.Held.Run = run;
            return false;
        }

        /// <summary>Solta os comandos.</summary>
        public void Stop() => Input.Held = default;

        /// <summary>Confere, depois do quadro, se o corpo entrou em algum colisor da peça (guarda a primeira vez).</summary>
        public void Check(string when)
        {
            if (Inside != null || Motor == null) return;
            var inside = ColisaoProbe.Inside(Motor, Piece.transform);
            if (inside != null) Inside = $"{when}: dentro de {inside} em {Motor.Body.position - Offset:F2}";
        }

        /// <summary>O corpo está de pé em cima de algum colisor da peça (até down metros abaixo dos pés)?</summary>
        public bool StandsOnPiece(float down = 0.35f)
        {
            Physics.SyncTransforms();
            var from = Motor.Body.position + Vector3.up * 0.3f;
            foreach (var hit in Physics.SphereCastAll(from, 0.25f, Vector3.down, 0.3f + down, ~(1 << ColisaoProbe.ShadowLayer), QueryTriggerInteraction.Ignore))
                if (hit.collider.transform.IsChildOf(Piece.transform) && !(hit.collider is CharacterController)) return true;
            return false;
        }

        public void Dispose()
        {
            _sub?.Dispose();
            if (Game.LevelRoot != null) Object.Destroy(Game.LevelRoot.gameObject);
            if (_fake.Body != null) Object.Destroy(_fake.Body.gameObject);
            if (_floor != null) Object.Destroy(_floor);
        }

        /// <summary>Destrói todas.</summary>
        public static void DisposeAll(List<ColisaoRig> rigs)
        {
            foreach (var r in rigs) r.Dispose();
            rigs.Clear();
        }
    }
}
