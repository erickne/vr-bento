using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Soprador: um vento em cone que empurra vilões e coisas leves para longe, para armadilhas ou para fora da plataforma.</summary>
    public sealed class BlowerTool : ToyTool
    {
        public const string Name = "blower";
        public const float RangeM = 7f;
        public const float ConeDeg = 35f;
        private const float LightPushMps = 8f;       // coisas leves com física
        private const float GustPuffS = 0.8f;           // quanto tempo cada nuvem de vento fica à vista
        private const float LightMassKg = 5f;        // até esse peso o vento leva
        private static readonly Color AirColor = new Color(0.9f, 0.97f, 1f);
        private readonly List<Component> _buffer = new List<Component>();
        private readonly Collider[] _near = new Collider[32];

        public override string Item => Name;
        protected override string Icon => "blower";
        protected override float CooldownS => 1.8f;

        protected override void Use(Vector3 origin, Vector3 direction, Component target)
        {
            var center = Game.Player.Center;
            var flat = direction; flat.y = 0f;
            if (flat.sqrMagnitude < 0.001f) flat = Game.Player.Body.forward;
            flat.Normalize();
            Game.Audio.Play(Cue.BlowerGust, center);
            for (var i = 1; i <= 4; i++)
                Burst.Play(Game.LevelRoot, center + flat * (i * 1.4f), AirColor, 8, 3f, GustPuffS, 0.35f, 0f, true);   // nuvens grandes que duram: dão para ver o vento
            var moved = false;
            foreach (var t in ToyTargets.All(Game, _buffer))
            {
                var to = ToyTargets.CenterOf(t) - center;
                to.y = 0f;
                if (to.magnitude > RangeM || Vector3.Angle(flat, to) > ConeDeg) continue;
                ToyTargets.Apply(Game, t, Name, center, flat);
                moved = true;
            }
            // Coisas leves (com física e soltas) também voam.
            var count = Physics.OverlapSphereNonAlloc(center, RangeM, _near, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var body = _near[i].attachedRigidbody;
                if (body == null || body.isKinematic || body.mass > LightMassKg) continue;
                var to = body.position - center; to.y = 0f;
                if (Vector3.Angle(flat, to) > ConeDeg) continue;
                body.AddForce((flat + Vector3.up * 0.3f) * LightPushMps, ForceMode.VelocityChange);
                moved = true;
            }
            if (!moved) ToyTargets.NothingHere(Game, center + flat * 2f);   // só vento: a fumacinha avisa que não pegou em nada
        }
    }
}
