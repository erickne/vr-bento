using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "boss_duo": os irmãos de concha, dois chefões que se revezam. Um luta (raspa o pé e corre) enquanto o outro
    /// descansa fechado na concha, onde nada entra. Quem correu fica cansado: a janela. Depois trocam de lugar.
    /// Fase 2: quem luta joga uma noz antes de correr. Fase 3: ganham o super salto.
    /// </summary>
    public sealed class DuoKings : Boss
    {
        private Transform _a, _b, _shellA, _shellB, _resting;
        private bool _aActive = true;
        private bool _wasWeak;

        /// <summary>0: o azul luta; 1: o laranja luta.</summary>
        public int Active => _aActive ? 0 : 1;
        /// <summary>Onde está o irmão que descansa na concha.</summary>
        public Vector3 RestingPosition => _resting != null ? _resting.position : transform.position;
        public int Swaps { get; private set; }

        protected override string Look => "duo";
        protected override Color Tint => new Color(0.3f, 0.6f, 0.95f);
        protected override string Voice => "duo";
        protected override float DefaultScale => 1.5f;
        protected override float Width => 1.2f;

        protected override void Configure(MoveKit kit, Params args)
        {
            _a = Body.Get("Left");
            _b = Body.Get("Right");
            _shellA = Body.Get("Shell0");
            _shellB = Body.Get("Shell1");
            kit.Sprint ??= new SprintMove(Pace);
            _a.localPosition = Vector3.zero;
            Rest(_b, _shellB, transform.position - transform.right * 3f);
        }

        // Tira o irmão do corpo que anda e o deixa parado no mundo, fechado na concha.
        private void Rest(Transform body, Transform shell, Vector3 at)
        {
            body.SetParent(transform.parent, true);
            body.position = at;
            shell.gameObject.SetActive(true);
            _resting = body;
        }

        protected override void OnPhase(int phase)
        {
            if (phase == 2) Moves.Shoot ??= new ShootMove(Pace, "nut", false, 3f, ShotWeakS);
            if (phase == 3) Moves.SuperJump ??= new SuperJumpMove(Pace);
        }

        protected override void Think(float dt)
        {
            base.Think(dt);
            var weak = Moves.Weak;
            if (_wasWeak && !weak && State == BaddieState.Active) Swap();
            _wasWeak = weak;
        }

        // Troca: quem descansava acorda no lugar dele, quem lutou fecha a concha onde está.
        private void Swap()
        {
            var tired = _aActive ? _a : _b;
            var tiredShell = _aActive ? _shellA : _shellB;
            var fresh = _aActive ? _b : _a;
            var freshShell = _aActive ? _shellB : _shellA;
            var here = transform.position;
            var there = fresh.position;
            transform.position = new Vector3(there.x, transform.position.y, there.z);
            fresh.SetParent(Model, false);
            fresh.localPosition = Vector3.zero;
            fresh.localRotation = Quaternion.identity;
            freshShell.gameObject.SetActive(false);
            Rest(tired, tiredShell, here);
            _aActive = !_aActive;
            Swaps++;
            Game.Audio.Play(Cue.ShellBlock, here);
        }

        protected override void Woke() { if (!Moves.Weak && _wasWeak) Swap(); _wasWeak = false; }

        protected override void Cleanup()
        {
            if (_resting != null && _resting.parent != Model) Destroy(_resting.gameObject);
        }
    }
}
