using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Pistola de gelo: um raio reto que congela o vilão num bloco de gelo de pisar. Não tira vida.</summary>
    public sealed class IceRayTool : ToyTool
    {
        public const string Name = "icegun";
        public const float RangeM = 14f;
        private const float HitRadiusM = 0.8f;
        private const float BeamS = 0.25f;           // o raio fica à vista esse tempo
        private static readonly Color BeamColor = new Color(0.7f, 0.95f, 1f);
        private readonly List<Component> _buffer = new List<Component>();

        public override string Item => Name;
        protected override string Icon => "icegun";
        protected override float CooldownS => 1.5f;

        protected override void Use(Vector3 origin, Vector3 direction, Component target)
        {
            var end = origin + direction * RangeM;
            if (Physics.Raycast(origin, direction, out var wall, RangeM, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                end = wall.point;
            target ??= ToyTargets.AlongSegment(Game, origin, end, HitRadiusM, _buffer);
            if (target != null) end = ToyTargets.CenterOf(target);
            Game.Audio.Play(Cue.IceShot, origin);
            Beam(origin, end);
            if (target != null) ToyTargets.Apply(Game, target, Name, origin, direction);
            else ToyTargets.NothingHere(Game, end);   // errou: o raio some numa fumacinha
        }

        // Risco azul do cano até onde acertou, que some logo.
        private void Beam(Vector3 from, Vector3 to)
        {
            var go = new GameObject("IceBeam");
            go.transform.SetParent(Game.LevelRoot != null ? Game.LevelRoot : transform, true);
            var length = Vector3.Distance(from, to);
            go.transform.position = (from + to) * 0.5f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, (to - from).normalized);
            Art.Part(PrimitiveType.Cylinder, go.transform, Vector3.zero, new Vector3(0.12f, length * 0.5f, 0.12f), BeamColor);
            Sparkle.Play(go.transform.parent, to, 8);
            Destroy(go, BeamS);
        }
    }
}
