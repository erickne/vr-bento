using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Caverna pronta, montada com pedaços (cavepart): boca, corredor, salão central e galhos para o salão de cristais (pequena),
    /// o lago subterrâneo (média) e a chaminé que sai lá no alto (grande). Entra-se por -z. Cada pedaço muda o clima.
    /// Args: size=small|medium|large, look (padrão rock).
    /// </summary>
    public sealed class Cave : CastlePiece
    {
        /// <summary>Tamanho pedido.</summary>
        public string Size { get; private set; }
        /// <summary>Ponto de fora, na frente da boca (no mundo).</summary>
        public Vector3 Outside { get; private set; }

        protected override string DefaultLook => "rock";

        protected override void Make(Params args)
        {
            Size = args.GetString("size", "small").Trim().ToLowerInvariant();
            if (Size != "medium" && Size != "large") Size = "small";
            var look = "look=" + Style.Name;
            var medium = Size != "small";
            var large = Size == "large";
            Part("mouth", new Vector3(0f, 0f, 4f), 0f, "open=s,n", look);
            Part("tunnel", new Vector3(0f, 0f, 12f), 0f, "d=8", look);
            Part("chamber", new Vector3(0f, 0f, 22f), 0f, "open=s,e" + (medium ? ",w" : "") + (large ? ",n" : ""), look);
            Part("tunnel", new Vector3(9f, 0f, 22f), 90f, "d=6", look);
            Part("crystal", new Vector3(18f, 0f, 22f), 0f, "open=w", look);
            if (medium)
            {
                Part("tunnel", new Vector3(-9f, 0f, 22f), 90f, "d=6", look);
                Part("lake", new Vector3(-19f, 0f, 22f), 0f, "open=e", look);
            }
            if (large)
            {
                Part("tunnel", new Vector3(0f, 0f, 31f), 0f, "d=6", look);
                Part("chimney", new Vector3(0f, 0f, 37.5f), 0f, "open=s;w=7;d=7", look);
            }
            Outside = transform.TransformPoint(new Vector3(0f, 0f, -1.8f));
            Site.Walk(new Vector3(0f, 0f, -1.8f));
            Site.Walk(new Vector3(0f, 0f, 22f));
            Site.Walk(new Vector3(18f, 0f, 22f));
        }

        private void Part(string kind, Vector3 at, float yaw, string args, string look) =>
            Child<CavePart>("Cave_" + kind, at, yaw, $"kind={kind};{args};{look}");
    }
}
