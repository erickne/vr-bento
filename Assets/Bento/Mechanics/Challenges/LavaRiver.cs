using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Rio de lava com pedras que boiam ("lavariver"): o rio tem width metros ao longo de +z e span de lado; em cada
    /// faixa, pedras-jangada descem a correnteza (faixas vizinhas em sentidos opostos) e voltam pelo outro lado.
    /// Quem está numa pedra é levado junto. Pisar na lava custa um coração e volta para a margem de partida.
    /// </summary>
    public sealed class LavaRiver : Challenge
    {
        private const float LaneMeters = 1.8f;        // m entre faixas (um pulo curto)
        private const float RaftRadius = 0.8f;        // m de cada pedra
        private const float Sink = 0.45f;             // m que a lava fica abaixo das margens
        private const float RaftsPerLane = 3f;        // pedras em cada faixa

        private float _width = 5.4f, _span = 10f, _drift = 1.2f, _clock;
        private Pad[][] _rafts;
        private Pad _bed;
        private float[] _dir;
        private int _lanes;

        /// <summary>Faixas de pedras.</summary>
        public int Lanes => _lanes;
        /// <summary>Posição (local) da pedra k da faixa i.</summary>
        public Vector3 Raft(int lane, int k) => _rafts[lane][k].T.position;

        protected override void Build(Params args)
        {
            _lanes = Mathf.Clamp(args.GetInt("lanes", 3), 1, 8);
            Game.Audio.Loop("lavapool", transform, 0.7f);   // o rio borbulha de perto
            _width = (_lanes + 1) * LaneMeters;
            _span = Mathf.Clamp(args.GetFloat("span", 10f), 6f, 20f);
            _drift = Mathf.Clamp(args.GetFloat("drift", 1.2f), 0.3f, 3f);
            _clock = args.GetFloat("offset", 0f);
            var center = new Vector3(0f, -Sink, _width * 0.5f);
            ChallengeArt.LavaSheet(transform, center, new Vector2(_span, _width));
            ChallengeArt.Embers(transform, center, new Vector2(_span, _width), 6f);
            // Fundo invisível: quem cai fica na lava (e volta) em vez de despencar.
            _bed = AddPad(transform, center + Vector3.down * 0.3f, new Vector3(_span, 1f, _width), false, "Bed");
            // Barrancos de pedra escura nas duas margens, para o rio ter borda.
            for (var e = 0; e < 2; e++)
                Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, -0.27f, e * _width + (e == 0 ? -0.15f : 0.15f)), new Vector3(_span, 0.6f, 0.36f), ChallengeArt.LavaCrust);
            _rafts = new Pad[_lanes][];
            _dir = new float[_lanes];
            for (var i = 0; i < _lanes; i++)
            {
                _dir[i] = i % 2 == 0 ? 1f : -1f;
                _rafts[i] = new Pad[(int)RaftsPerLane];
                for (var k = 0; k < RaftsPerLane; k++)
                {
                    var pad = AddPad(transform, new Vector3(0f, 0f, (i + 1) * LaneMeters), new Vector3(RaftRadius * 1.7f, 0.5f, RaftRadius * 1.7f), true, "Raft" + i + "_" + k);
                    Round(pad, RaftRadius);   // a jangada redonda segura até a borda
                    Art.Part(PrimitiveType.Cylinder, pad.T, new Vector3(0f, -0.25f, 0f), new Vector3(RaftRadius * 2f, 0.25f, RaftRadius * 2f), ChallengeArt.StoneDark);
                    Art.Part(PrimitiveType.Cylinder, pad.T, new Vector3(0f, 0.005f, 0f), new Vector3(RaftRadius * 1.6f, 0.01f, RaftRadius * 1.6f), ChallengeArt.Stone);
                    // Brilho alaranjado na borda: a pedra está "quente por baixo", mas o topo é seguro.
                    BiomeArt.Glowing(Art.Part(PrimitiveType.Cylinder, pad.T, new Vector3(0f, -0.42f, 0f), new Vector3(RaftRadius * 2.1f, 0.04f, RaftRadius * 2.1f), ChallengeArt.LavaBright));
                    _rafts[i][k] = pad;
                }
            }
            Pose();
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            Pose();
            if (Player == null) return;
            var local = transform.InverseTransformPoint(Player.Body.position);
            if (local.z < 0f) SafePoint(Player.Body.position);
            // Caiu na lava: dentro do rio e abaixo do nível das pedras.
            if ((Riding == null || Riding == _bed) && Mathf.Abs(local.x) < _span * 0.5f && local.z > 0.1f && local.z < _width - 0.1f && local.y < -0.2f) Hurt(ChallengeArt.LavaBright);
        }

        private void Pose()
        {
            var loop = _span + RaftRadius * 2f;
            for (var i = 0; i < _lanes; i++)
            for (var k = 0; k < _rafts[i].Length; k++)
            {
                var x = Mathf.Repeat(_clock * _drift * _dir[i] + k * loop / RaftsPerLane + i * 1.3f, loop) - loop * 0.5f;
                var pad = _rafts[i][k];
                var bob = Mathf.Sin(_clock * 2f + i + k) * 0.04f;
                // Nas pontas do rio a pedra afunda e encolhe até sumir, sem passar da margem (cartão 91: entrava nela),
                // para voltar do outro lado sem "teleportar" à vista.
                var edge = Mathf.InverseLerp(_span * 0.5f - 0.5f, _span * 0.5f + RaftRadius, Mathf.Abs(x));
                var inside = _span * 0.5f - RaftRadius * Mathf.Max(0.05f, 1f - edge);
                pad.T.localPosition = new Vector3(Mathf.Clamp(x, -inside, inside), bob - edge * 0.8f, (i + 1) * LaneMeters);
                pad.T.localScale = Vector3.one * Mathf.Max(0.05f, 1f - edge);
                pad.Solid = edge < 0.6f;
            }
        }
    }
}
