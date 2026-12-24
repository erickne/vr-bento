using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Partida de teste dos desafios: registro, criança de mentira (ou de verdade), margens e limpeza.</summary>
    public sealed class ChallengesKit
    {
        public readonly GameContext Game;
        public readonly FakePlayer Fake;
        public readonly ScriptedInput Input;
        private readonly List<GameObject> _made = new List<GameObject>();
        public PlayerMotor Motor { get; private set; }

        public ChallengesKit(Vector3 playerAt = default)
        {
            Game = TestKit.Game(out Fake, out Input, playerAt);
            ChallengeMechanics.Register(Game.Mechanics);
            // Os ventos do cartão 60 entram nos combinados de vento.
            // Os biomas já trazem os elementos do cartão 60 (BiomeMechanics chama ElementMechanics).
            if (!Game.Mechanics.Has("updraft")) BiomeMechanics.Register(Game.Mechanics);
        }

        /// <summary>Cria a peça pelo nome registrado e devolve o componente pedido.</summary>
        public T Spawn<T>(string name, Vector3 at, string args = "", float yaw = 0f) where T : Component =>
            Game.Mechanics.Spawn(name, TestKit.At(Game, at, args, yaw)).GetComponent<T>();

        /// <summary>Margem de terra: caixa com o topo em y, de x0..x1 e z0..z1.</summary>
        public GameObject Bank(float z0, float z1, float y = 0f, float halfWidth = 4f)
        {
            var bank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bank.name = "Bank";
            bank.transform.position = new Vector3(0f, y - 1f, (z0 + z1) * 0.5f);
            bank.transform.localScale = new Vector3(halfWidth * 2f, 2f, z1 - z0);
            _made.Add(bank);
            return bank;
        }

        /// <summary>Troca a criança de mentira pelo corpo de verdade (anda, cai e pula com física).</summary>
        public PlayerMotor Real(Vector3 at)
        {
            Motor = PlayerMotor.Create(Game, Game.LevelRoot);
            Motor.Teleport(at, 0f);
            Motor.RespawnPoint = at;
            return Motor;
        }

        /// <summary>A criança (qualquer uma) agora.</summary>
        public IPlayer Player => Game.Player;

        /// <summary>Põe a criança de mentira nesse ponto.</summary>
        public void Stand(Vector3 at) => Fake.Teleport(at, 0f);

        /// <summary>Anda com a criança de mentira em linha reta, a speed m/s, sem mexer na altura além do que a peça leva.</summary>
        public IEnumerator Walk(Vector3 from, Vector3 to, float speed)
        {
            Stand(from);
            var dir = (to - from);
            var length = dir.magnitude;
            dir /= Mathf.Max(0.001f, length);
            for (var d = 0f; d < length; d += speed * Time.deltaTime)
            {
                var p = Fake.Body.position;
                var goal = from + dir * d;
                Fake.Body.position = new Vector3(goal.x, p.y, goal.z);
                yield return null;
            }
        }

        public static IEnumerator Frames(int n) { for (var i = 0; i < n; i++) yield return null; }

        public static IEnumerator Seconds(float s) { var end = Time.time + s; while (Time.time < end) yield return null; }

        /// <summary>Raio de cima para baixo: há chão sólido nesse ponto?</summary>
        public static bool Floor(Vector3 at)
        {
            Physics.SyncTransforms();
            return Physics.Raycast(at + Vector3.up * 3f, Vector3.down, 6f);
        }

        public void Dispose()
        {
            foreach (var go in _made) if (go != null) Object.Destroy(go);
            if (Game.LevelRoot != null) Object.Destroy(Game.LevelRoot.gameObject);
            if (Fake.Body != null) Object.Destroy(Fake.Body.gameObject);
        }
    }
}
