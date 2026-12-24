using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "boss_robot": robô-máquina. Atira pedras pelos braços-canhão e corre nas esteiras; cansado depois de cada ataque.
    /// A cada fase uma peça cai com barulho: fase 2 perde um braço e passa a dar super saltos; fase 3 perde o outro
    /// braço e as esteiras, e vai aos pulinhos rápidos (sem tiros). A criança vê a máquina se desmontando.
    /// </summary>
    public sealed class RobotKing : Boss
    {
        public const float PartFallS = 2.5f;
        private const float PartGravity = 9f;

        private readonly List<(Transform t, Vector3 v, float life)> _falling = new List<(Transform, Vector3, float)>();

        /// <summary>Quantas peças já caíram.</summary>
        public int PartsLost { get; private set; }

        protected override string Look => "robot";
        protected override Color Tint => new Color(0.75f, 0.75f, 0.82f);
        protected override string Voice => "robotking";
        protected override float DefaultScale => 2f;

        protected override void Configure(MoveKit kit, Params args)
        {
            kit.Shoot ??= new ShootMove(Pace, "rock", false, 2.4f, ShotWeakS);
            kit.Sprint ??= new SprintMove(Pace);
            kit.Muzzle = () => { var arm = Body.Get("ArmR") ?? Body.Get("ArmL"); return arm != null ? arm.position + transform.forward * 0.8f : transform.position + Vector3.up * HeightM; };
        }

        protected override void OnPhase(int phase)
        {
            if (phase == 2) { Drop("ArmL"); Moves.SuperJump ??= new SuperJumpMove(Pace); }
            if (phase == 3)
            {
                Drop("ArmR");
                Drop("Tracks");
                Moves.Shoot = null;
                Moves.Sprint = null;
                Moves.Hop ??= new HopMove(Pace);
            }
        }

        private void Drop(string part)
        {
            var t = Body.Get(part);
            if (t == null || t.parent == null || t.parent == Game.LevelRoot) return;
            t.SetParent(Game.LevelRoot, true);
            var side = MoveMath.Planar(t.position - transform.position).normalized;
            _falling.Add((t, side * 2.5f + Vector3.up * 4f, PartFallS));
            PartsLost++;
            Game.Audio.Play(Cue.PartFall, t.position);
        }

        protected override void Think(float dt)
        {
            base.Think(dt);
            if (Moves.Hop != null && !Moves.Busy && Sees() && PlayerDistance > 1.5f) Moves.HopTo(transform.position + ToPlayer * Mathf.Min(2f, PlayerDistance - 1f));
        }

        protected override void Update()
        {
            base.Update();
            for (var i = _falling.Count - 1; i >= 0; i--)
            {
                var (t, v, life) = _falling[i];
                life -= Time.deltaTime;
                if (t == null || life <= 0f) { if (t != null) Destroy(t.gameObject); _falling.RemoveAt(i); continue; }
                v += Vector3.down * PartGravity * Time.deltaTime;
                var next = t.position + v * Time.deltaTime;
                if (next.y < Home.y) { next.y = Home.y; v = Vector3.zero; }
                t.position = next;
                t.Rotate(200f * Time.deltaTime, 0f, 0f, Space.Self);
                _falling[i] = (t, v, life);
            }
        }

        protected override void Cleanup()
        {
            foreach (var f in _falling) if (f.t != null) Destroy(f.t.gameObject);
            _falling.Clear();
        }
    }
}
