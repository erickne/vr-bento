using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Telhado andável: casa de pedra (bloco com porta e janelas de enfeite) com teto plano, ameias, chaminé que solta
    /// fumaça e escada de mão do lado de fora. Args: w, d, h (m), ladder=1, base=0 (só o teto, para pôr em cima de outra peça), look.
    /// </summary>
    public sealed class CastleRoof : CastlePiece
    {
        protected override void Make(Params args)
        {
            var w = Mathf.Max(4f, args.GetFloat("w", 8f));
            var d = Mathf.Max(4f, args.GetFloat("d", 6f));
            var h = Mathf.Max(2f, args.GetFloat("h", CastleKit.StoreyM));
            var g = Site.Group("Roof", Vector3.zero);
            Site.See().Add(g, false);
            if (args.GetBool("base", true))
            {
                Site.Block(new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), Style.Wall, 0f, g);
                Site.Cube(new Vector3(0f, 1.3f, -d * 0.5f - 0.03f), new Vector3(1.4f, 2.6f, 0.06f), Style.Wood, 0f, g);
                for (var i = -1; i <= 1; i += 2)
                    Site.Cube(new Vector3(i * w * 0.3f, h * 0.55f, -d * 0.5f - 0.03f), new Vector3(0.8f, 0.9f, 0.06f), Style.Window, 0f, g);
            }
            CastleParts.Floor(Site, new Vector3(0f, h, 0f), w, d, Style.Floor, g, "roof");
            Site.Cube(new Vector3(0f, h - 0.2f, 0f), new Vector3(w + 0.3f, 0.3f, d + 0.3f), Style.Trim, 0f, g);
            var hw = w * 0.5f - 0.2f;
            var hd = d * 0.5f - 0.2f;
            CastleParts.Parapet(Site, new Vector3(-hw, h, -hd), new Vector3(hw, h, -hd), h, g, true, Style.Wall);
            CastleParts.Parapet(Site, new Vector3(hw, h, -hd), new Vector3(hw, h, hd), h, g, true, Style.Wall);
            CastleParts.Parapet(Site, new Vector3(-hw, h, hd), new Vector3(-hw, h, -hd), h, g, true, Style.Wall);
            var ladder = args.GetBool("ladder", true);
            if (ladder)
            {
                CastleParts.Parapet(Site, new Vector3(hw, h, hd), new Vector3(0.9f, h, hd), h, g, true, Style.Wall);
                CastleParts.Parapet(Site, new Vector3(-0.9f, h, hd), new Vector3(-hw, h, hd), h, g, true, Style.Wall);
                CastleParts.Ladder(Site, new Vector3(0f, 0f, d * 0.5f + 0.05f), 180f, h);
            }
            else CastleParts.Parapet(Site, new Vector3(hw, h, hd), new Vector3(-hw, h, hd), h, g, true, Style.Wall);
            // Chaminé com fumaça.
            var chimney = new Vector3(w * 0.25f, h, -d * 0.15f);
            Site.Block(chimney + Vector3.up * 0.9f, new Vector3(1f, 1.8f, 1f), Style.Trim, 0f, g);
            Site.Cube(chimney + Vector3.up * 1.85f, new Vector3(1.2f, 0.15f, 1.2f), Style.Wall, 0f, g);
            var smoke = new GameObject("Smoke").transform;
            smoke.SetParent(Site.Live, false);
            smoke.localPosition = chimney + Vector3.up * 2f;
            smoke.gameObject.AddComponent<CastleSmoke>().Build(new Color(0.6f, 0.6f, 0.65f));
            Site.Walk(new Vector3(0f, 0f, d * 0.5f + 1.5f));
            Site.Walk(new Vector3(0f, h, 0f));
        }
    }
}
