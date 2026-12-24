using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Base dos voadores da leva 2: fica numa altura acima do chão, bate as asas (pivôs WingL/WingR) e só leva pisão
    /// quando desce baixo. Atordoado, desce devagar até perto do chão: a criança vê que "derrubou" o bicho.
    /// </summary>
    public abstract class Flyer : Baddie
    {
        public const float LowM = 1.7f;              // abaixo disto (acima do chão) o pisão alcança
        public const float StunnedHoverM = 0.4f;     // altura em que fica tonto
        public const float StunnedFallMps = 3f;
        private const float GroundProbeM = 30f;

        private Transform _wingL, _wingR;

        /// <summary>Altura de voo normal acima do chão.</summary>
        protected virtual float FlyHeightM => 4f;
        protected override float SightHeight => FlyHeightM + 4f;
        protected override bool StompWorks => Low;
        protected override bool Airborne => true;
        /// <summary>Altura acima do chão logo abaixo dele.</summary>
        public float Altitude => transform.position.y - GroundY(transform.position);
        /// <summary>Baixo o bastante para o pisão.</summary>
        protected bool Low => Altitude < LowM;

        protected sealed override void Setup(Params args)
        {
            _wingL = Body.Get("WingL");
            _wingR = Body.Get("WingR");
            transform.position = Home + Vector3.up * FlyHeightM;
            Begin(args);
        }

        /// <summary>Monta o resto do tipo (no lugar de Setup).</summary>
        protected virtual void Begin(Params args) { }

        /// <summary>Altura do chão abaixo de at (ou a de casa, se não achar).</summary>
        protected float GroundY(Vector3 at) =>
            VillainMotion.TryGround(at, at.y, 0.3f, GroundProbeM, Player?.Body, out var y) ? y : Home.y;

        /// <summary>Ponto height metros acima do chão em at.</summary>
        protected Vector3 Above(Vector3 at, float height) => new Vector3(at.x, GroundY(at) + height, at.z);

        /// <summary>Voa em linha reta até goal, no máximo speed m/s.</summary>
        protected void FlyTo(Vector3 goal, float speed, float dt) =>
            transform.position = Vector3.MoveTowards(transform.position, goal, speed * dt);

        /// <summary>Bate as asas: hz batidas por segundo, deg de abertura.</summary>
        protected void Flap(float hz, float deg)
        {
            var a = Mathf.Sin(Time.time * hz * Mathf.PI * 2f) * deg;
            if (_wingL != null) _wingL.localRotation = Quaternion.Euler(0f, 0f, -a);
            if (_wingR != null) _wingR.localRotation = Quaternion.Euler(0f, 0f, a);
        }

        protected override void Update()
        {
            base.Update();
            // Tonto ou dentro do gelo: desce devagar até perto do chão (o bloco de gelo vira degrau lá embaixo).
            if (State != BaddieState.Stunned && !Frozen) return;
            var goal = Above(transform.position, StunnedHoverM);
            if (transform.position.y > goal.y) FlyTo(goal, StunnedFallMps, Time.deltaTime);
            Flap(1f, 10f);
        }
    }

    /// <summary>Tetos da leva 2 para o iPad: quantos vilões vivos cabem numa fase (reforços e bandos respeitam).</summary>
    public static class VillainCaps
    {
        public const int MaxLivePerLevel = 24;
        public const int MaxCallsPerWhistler = 2;
        public const int MaxWallsPerBeaver = 3;

        /// <summary>Vilões ainda soltos dentro de root.</summary>
        public static int Live(Transform root)
        {
            if (root == null) return 0;
            var n = 0;
            foreach (var b in root.GetComponentsInChildren<Baddie>()) if (b.State != BaddieState.Captured) n++;
            return n;
        }

        /// <summary>Cabe mais um vilão nesta fase?</summary>
        public static bool Room(GameContext game) => Live(game.LevelRoot) < MaxLivePerLevel;

        /// <summary>Chama um vilão (reforço). Null se a fase já está cheia.</summary>
        public static Baddie Spawn(GameContext game, Transform parent, string name, Vector3 at, float yaw, string args)
        {
            if (!Room(game)) return null;
            var go = game.Mechanics.Spawn(name, new SpawnContext { Game = game, Parent = parent, Position = at, Yaw = yaw, Args = new Params(args) });
            return go != null ? go.GetComponent<Baddie>() : null;
        }
    }
}
