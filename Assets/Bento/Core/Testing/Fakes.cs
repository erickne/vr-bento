using UnityEngine;

namespace Bento.Core.Testing
{
    /// <summary>Criança de mentira para testes: um Transform que se move por Teleport.</summary>
    public sealed class FakePlayer : IPlayer
    {
        private readonly EventBus _events;

        public FakePlayer(GameContext game, Vector3 position = default)
        {
            _events = game.Events;
            Body = new GameObject("FakePlayer").transform;
            Body.position = position;
            RespawnPoint = position;
            Abilities = new PlayerAbilities(game.Events);
            game.Player = this;
        }

        public Transform Body { get; }
        public Vector3 Center => Body.position + Vector3.up * 0.6f;
        public Vector3 Velocity { get; set; }
        public bool Grounded { get; set; } = true;
        public PlayerAbilities Abilities { get; }
        public bool Frozen { get; set; }
        public bool Held { get; set; }
        public Vector3 RespawnPoint { get; set; }
        public int Respawns { get; private set; }
        public Vector3 LastLaunch { get; private set; }

        /// <summary>Último pedido de chão especial (1 = nenhum) e quantos pedidos já vieram.</summary>
        public float TerrainSpeed { get; private set; } = 1f;
        public float TerrainJump { get; private set; } = 1f;
        public float TerrainGrip { get; private set; } = 1f;
        public int TerrainRequests { get; private set; }
        /// <summary>Último pedido de vento para cima e quantos já vieram.</summary>
        public float RiseSpeed { get; private set; }
        public int RiseRequests { get; private set; }

        public void RequestTerrain(float speed, float jump, float grip)
        {
            TerrainSpeed = speed; TerrainJump = jump; TerrainGrip = grip; TerrainRequests++;
        }

        public void RequestRise(float upSpeed) { RiseSpeed = upSpeed; RiseRequests++; }

        /// <summary>Último pedido de gravidade e quantos já vieram.</summary>
        public float GravityScale { get; private set; } = 1f;
        public int GravityRequests { get; private set; }
        /// <summary>Último pedido de jato e quantos já vieram.</summary>
        public float Thrust { get; private set; }
        public int ThrustRequests { get; private set; }

        public void RequestGravity(float scale) { GravityScale = scale; GravityRequests++; }
        public void RequestThrust(float upAcceleration) { Thrust = upAcceleration; ThrustRequests++; }

        public void Teleport(Vector3 position, float yaw) =>
            Body.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

        public void Launch(Vector3 velocity) { LastLaunch = velocity; Velocity = velocity; }

        public void Respawn()
        {
            Respawns++;
            Body.position = RespawnPoint;
            _events.Publish(new PlayerRespawned { Position = RespawnPoint });
        }
    }

    /// <summary>Comandos escritos pelo teste. Next vale por um quadro e depois some; Held fica.</summary>
    public sealed class ScriptedInput : IInput, IInputSource
    {
        /// <summary>O que fica apertado até o teste mudar.</summary>
        public InputFrame Held;
        public InputFrame Frame => Held;
        public InputDeviceKind Device { get; set; } = InputDeviceKind.Gamepad;
        public InputFrame Read() => Held;
    }

    /// <summary>Câmera de mentira: mira e "frente" definidas pelo teste.</summary>
    public sealed class FakeCamera : ICameraRig
    {
        public Camera Camera { get; set; }
        public bool FirstPerson { get; set; }
        /// <summary>Sem valor dado, segue FirstPerson (como era antes da primeira pessoa na tela).</summary>
        public bool Goggles { get => _goggles ?? FirstPerson; set => _goggles = value; }
        private bool? _goggles;
        public Vector3 PlanarForward { get; set; } = Vector3.forward;
        public Vector3 AimOrigin { get; set; }
        public Vector3 AimDirection { get; set; } = Vector3.forward;
        public void Follow(IPlayer player) { }
        public void Snap() { }
    }

    public static class TestKit
    {
        /// <summary>Partida mínima: contexto com criança, câmera e comandos de mentira.</summary>
        public static GameContext Game(out FakePlayer player, out ScriptedInput input, Vector3 playerAt = default)
        {
            var game = new GameContext();
            player = new FakePlayer(game, playerAt);
            input = new ScriptedInput();
            game.Input = input;
            game.Camera = new FakeCamera();
            game.LevelRoot = new GameObject("TestLevel").transform;
            return game;
        }

        /// <summary>Chão sólido de size metros de lado, com o topo em y.</summary>
        public static GameObject Floor(float size = 60f, float y = 0f)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "TestFloor";
            floor.transform.position = new Vector3(0f, y - 0.5f, 0f);
            floor.transform.localScale = new Vector3(size, 1f, size);
            return floor;
        }

        /// <summary>Contexto de nascimento para criar uma mecânica direto no teste.</summary>
        public static SpawnContext At(GameContext game, Vector3 position, string args = "", float yaw = 0f) =>
            new SpawnContext { Game = game, Parent = game.LevelRoot, Position = position, Yaw = yaw, Args = new Params(args) };
    }
}
