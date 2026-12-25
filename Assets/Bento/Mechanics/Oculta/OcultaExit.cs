using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "oexit": a porta de saída das salas amarelas, encostada numa parede (olha para +z). Uma porta clara e acesa com
    /// uma placa verde de porta em cima; andar para dentro dela publica o sinal de sair. Vale quantas vezes for.
    /// </summary>
    public sealed class OcultaExit : MechanicBehaviour
    {
        private const float WideM = 1.6f, HighM = 2.6f, ThickM = 0.14f;
        private const float PostM = 0.22f;
        private const float EnterM = 1f;             // m do meio da porta: perto assim, saiu
        private const float ArmM = 2.4f;             // m: só volta a valer depois que a criança se afasta isto
        private const float GlowM = 6f;              // m de alcance da luz da porta
        private static readonly Color Bright = new Color(1f, 1f, 0.92f);

        /// <summary>Pronta para deixar a criança sair.</summary>
        public bool Armed { get; private set; }

        public override bool Answers(string goal) => goal == "signal:" + OcultaKit.ExitSignal;

        protected override void OnInit(Params args)
        {
            OcultaKit.Turn(transform, args);
            var art = new GameObject("Art").transform;
            art.SetParent(transform, false);
            OcultaKit.Box(art, new Vector3(0f, HighM * 0.5f, ThickM * 0.5f), new Vector3(WideM, HighM, ThickM), Bright, false, true, 0.06f);
            foreach (var side in new[] { -1f, 1f })
                OcultaKit.Box(art, new Vector3(side * (WideM + PostM) * 0.5f, (HighM + PostM) * 0.5f, ThickM * 0.5f + 0.03f), new Vector3(PostM, HighM + PostM, ThickM + 0.1f), OcultaKit.WoodDark, false, false, 0.05f);
            OcultaKit.Box(art, new Vector3(0f, HighM + PostM * 0.5f, ThickM * 0.5f + 0.03f), new Vector3(WideM + PostM * 2f, PostM, ThickM + 0.1f), OcultaKit.WoodDark, false, false, 0.05f);
            // Placa verde com o desenho de uma porta aberta e uma seta (sem letra).
            var sign = new Vector3(0f, HighM + 0.75f, 0.1f);
            OcultaKit.Box(art, sign, new Vector3(1.2f, 0.6f, 0.12f), OcultaKit.Green, false, true, 0.06f);
            OcultaKit.Box(art, sign + new Vector3(0.3f, 0f, 0.07f), new Vector3(0.28f, 0.42f, 0.03f), Color.white, false, true, 0.01f);
            OcultaKit.Box(art, sign + new Vector3(-0.2f, 0f, 0.07f), new Vector3(0.44f, 0.1f, 0.03f), Color.white, false, true, 0.01f);
            foreach (var side in new[] { -1f, 1f })
            {
                var tip = OcultaKit.Box(art, sign + new Vector3(-0.04f, side * 0.07f, 0.07f), new Vector3(0.24f, 0.1f, 0.03f), Color.white, false, true, 0.01f);
                tip.transform.localRotation = Quaternion.Euler(0f, 0f, side * -40f);
            }
            Art.Merge(art);
            GlowSource.Add(transform, new Vector3(0f, 1.6f, 1.2f), GlowM, new Color(1.0f, 1.1f, 0.85f), 0f);
        }

        private Vector3 Middle => transform.TransformPoint(new Vector3(0f, 1f, ThickM));

        private void Update()
        {
            if (Player == null) return;
            if (!Armed) { Armed = !PlayerWithin(Middle, ArmM); return; }
            if (!PlayerWithin(Middle, EnterM)) return;
            Armed = false;
            Game.Audio.Play(Cue.Door, Middle);
            Game.Events.Publish(new Signal { Name = OcultaKit.ExitSignal });
        }
    }
}
