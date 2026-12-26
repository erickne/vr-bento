using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Pilares de alturas diferentes ("pillars") em fila ao longo de +z: um pulo de um para o outro. As alturas vêm de
    /// heights= (m, uma por pilar) ou sobem e descem sozinhas de rise em rise; nenhum degrau passa de 1 m.
    /// </summary>
    public sealed class Pillars : Challenge
    {
        private const float MaxStep = 1f;             // m entre dois pilares vizinhos (o pulo sobe 2,2 m: folga)
        private const float TopSize = 1.4f;           // m de lado do topo

        private static readonly Color[] Tops =
        {
            new Color(0.95f, 0.45f, 0.4f), new Color(1f, 0.75f, 0.3f), new Color(0.45f, 0.8f, 0.5f), new Color(0.45f, 0.65f, 1f),
        };

        /// <summary>Altura (m) do topo de cada pilar.</summary>
        public float[] Heights { get; private set; }

        protected override void Build(Params args)
        {
            var n = Mathf.Clamp(args.GetInt("n", 6), 2, 16);
            var gap = Mathf.Clamp(args.GetFloat("gap", 2.2f), 1.6f, 3.2f);
            var rise = Mathf.Clamp(args.GetFloat("rise", 0.6f), 0f, MaxStep);
            var list = args.GetString("heights", "");
            Heights = new float[n];
            var given = list != "" ? BiomeArt.List(list, n) : null;
            for (var i = 0; i < n; i++)
            {
                // Sobe dois, desce um: o caminho fica mais alto no fim, com descansos no meio.
                var h = given != null ? given[i] : 0.4f + rise * (i - 2 * (i / 3));
                if (i > 0) h = Mathf.Clamp(h, Heights[i - 1] - MaxStep * 2f, Heights[i - 1] + MaxStep);
                Heights[i] = Mathf.Max(0.2f, h);
                var top = new Vector3(0f, Heights[i], (i + 0.5f) * gap);
                Round(AddPad(transform, top, new Vector3(TopSize, Heights[i] + 2f, TopSize), false, "Pillar" + i), TopSize * 0.575f);   // coluna redonda até a borda do topo
                Art.Part(PrimitiveType.Cylinder, transform, new Vector3(0f, (Heights[i] - 2f) * 0.5f, top.z), new Vector3(TopSize * 1.05f, (Heights[i] + 2f) * 0.5f, TopSize * 1.05f), i % 2 == 0 ? ChallengeArt.Stone : ChallengeArt.StoneDark);
                Art.Part(PrimitiveType.Cylinder, transform, top + Vector3.down * 0.04f, new Vector3(TopSize * 1.15f, 0.06f, TopSize * 1.15f), Tops[i % Tops.Length]);
                // Uma estrelinha de pedra no topo: o lugar de pisar.
                ChallengeArt.Disc(transform, top + Vector3.up * 0.005f, 0.3f, Color.Lerp(Tops[i % Tops.Length], Color.white, 0.5f));
            }
        }

        protected override void Tick(float dt) { }
    }
}
