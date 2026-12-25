using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "oprop": móvel ou enfeite das salas amarelas, pelo argumento kind: desk (mesa com monitor), shelf (estante,
    /// h=altura), cabinet (arquivo), plant (vaso), cooler (bebedouro), vent (grade de ar na parede) e arrow (placa de
    /// seta acesa, sem letra). Mesa, estante e arquivo seguram a criança: dá para subir e pular de um para o outro.
    /// </summary>
    public sealed class OcultaProp : MechanicBehaviour
    {
        private const float DeskWideM = 1.8f, DeskDeepM = 0.9f, DeskHighM = 0.9f;
        private const float ShelfWideM = 1.9f, ShelfDeepM = 0.7f;
        private const float CabinetWideM = 0.9f, CabinetDeepM = 0.8f, CabinetHighM = 1.4f;
        private const float BoardM = 0.1f;            // m de grossura de tampo e prateleira
        private static readonly Color Leaf = new Color(0.30f, 0.62f, 0.34f);
        private static readonly Color Pot = new Color(0.78f, 0.45f, 0.30f);
        private static readonly Color Screen = new Color(0.55f, 0.85f, 0.95f);

        /// <summary>O tipo montado (desk, shelf...).</summary>
        public string Kind { get; private set; }

        protected override void OnInit(Params args)
        {
            OcultaKit.Turn(transform, args);
            Kind = args.GetString("kind", "desk").ToLowerInvariant();
            var art = new GameObject("Art").transform;
            art.SetParent(transform, false);
            switch (Kind)
            {
                case "shelf": Shelf(art, Mathf.Clamp(args.GetFloat("h", 2f), 1f, 3.2f)); break;
                case "cabinet": Cabinet(art); break;
                case "plant": Plant(art); break;
                case "cooler": Cooler(art); break;
                case "vent": Vent(art); break;
                case "arrow": Arrow(art); break;
                default: Kind = "desk"; Desk(art); break;
            }
            // Planta balança e seta é acesa: ficam fora da malha junta.
            if (Kind != "plant") Art.Merge(art);
        }

        private void Solid(Vector3 center, Vector3 size)
        {
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        private void Desk(Transform art)
        {
            OcultaKit.Box(art, new Vector3(0f, DeskHighM - BoardM * 0.5f, 0f), new Vector3(DeskWideM, BoardM, DeskDeepM), OcultaKit.Wood, false);
            foreach (var side in new[] { -1f, 1f })
                OcultaKit.Box(art, new Vector3(side * (DeskWideM * 0.5f - 0.08f), (DeskHighM - BoardM) * 0.5f, 0f), new Vector3(0.1f, DeskHighM - BoardM, DeskDeepM - 0.1f), OcultaKit.WoodDark, false, false, 0.04f);
            OcultaKit.Box(art, new Vector3(0f, DeskHighM * 0.55f, -DeskDeepM * 0.5f + 0.06f), new Vector3(DeskWideM - 0.2f, DeskHighM * 0.6f, 0.06f), OcultaKit.WoodDark, false, false, 0.02f);
            // Monitor de tubo e teclado: só enfeite, baixinhos, no fundo do tampo.
            OcultaKit.Box(art, new Vector3(-0.4f, DeskHighM + 0.24f, -0.15f), new Vector3(0.5f, 0.42f, 0.4f), OcultaKit.Ceiling, false, false, 0.08f);
            OcultaKit.Box(art, new Vector3(-0.4f, DeskHighM + 0.26f, 0.055f), new Vector3(0.38f, 0.28f, 0.02f), Screen, false, true, 0.01f);
            OcultaKit.Box(art, new Vector3(-0.4f, DeskHighM + 0.02f, 0.25f), new Vector3(0.46f, 0.04f, 0.16f), OcultaKit.Ceiling, false, false, 0.02f);
            Solid(new Vector3(0f, DeskHighM * 0.5f, 0f), new Vector3(DeskWideM, DeskHighM, DeskDeepM));
        }

        private void Shelf(Transform art, float high)
        {
            foreach (var side in new[] { -1f, 1f })
                OcultaKit.Box(art, new Vector3(side * (ShelfWideM * 0.5f - 0.05f), high * 0.5f, 0f), new Vector3(BoardM, high, ShelfDeepM), OcultaKit.WoodDark, false, false, 0.04f);
            OcultaKit.Box(art, new Vector3(0f, high * 0.5f, -ShelfDeepM * 0.5f + 0.03f), new Vector3(ShelfWideM - 0.1f, high, 0.06f), OcultaKit.WoodDark, false, false, 0.02f);
            var boards = Mathf.Max(2, Mathf.RoundToInt(high / 0.7f));
            for (var i = 0; i <= boards; i++)
            {
                var y = Mathf.Lerp(BoardM * 0.5f, high - BoardM * 0.5f, i / (float)boards);
                OcultaKit.Box(art, new Vector3(0f, y, 0f), new Vector3(ShelfWideM, BoardM, ShelfDeepM), OcultaKit.Wood, false, false, 0.04f);
                if (i == boards) break;
                // Pastas e caixas em cada prateleira, de cores calmas.
                for (var k = 0; k < 3; k++)
                {
                    var tone = CastleKit.Hash(i * 7 + k, Mathf.RoundToInt(transform.position.x * 3f + transform.position.z));
                    var color = Color.Lerp(tone < 0.5f ? OcultaKit.Water : OcultaKit.Red, OcultaKit.Ceiling, 0.55f);
                    OcultaKit.Box(art, new Vector3(-0.55f + k * 0.55f, y + BoardM * 0.5f + 0.17f, 0.02f), new Vector3(0.36f, 0.34f, ShelfDeepM - 0.25f), color, false, false, 0.05f);
                }
            }
            Solid(new Vector3(0f, high * 0.5f, 0f), new Vector3(ShelfWideM, high, ShelfDeepM));
        }

        private void Cabinet(Transform art)
        {
            OcultaKit.Box(art, new Vector3(0f, CabinetHighM * 0.5f, 0f), new Vector3(CabinetWideM, CabinetHighM, CabinetDeepM), OcultaKit.Metal, false);
            for (var i = 0; i < 3; i++)
            {
                var y = CabinetHighM * (0.2f + 0.3f * i);
                OcultaKit.Box(art, new Vector3(0f, y, CabinetDeepM * 0.5f), new Vector3(CabinetWideM - 0.12f, CabinetHighM * 0.26f, 0.04f), OcultaKit.Frame, false, false, 0.02f);
                OcultaKit.Box(art, new Vector3(0f, y, CabinetDeepM * 0.5f + 0.04f), new Vector3(0.3f, 0.06f, 0.05f), OcultaKit.Dark, false, false, 0.02f);
            }
            Solid(new Vector3(0f, CabinetHighM * 0.5f, 0f), new Vector3(CabinetWideM, CabinetHighM, CabinetDeepM));
        }

        private void Plant(Transform art)
        {
            OcultaKit.Box(art, new Vector3(0f, 0.25f, 0f), new Vector3(0.6f, 0.5f, 0.6f), Pot, false, false, 0.14f);
            for (var i = 0; i < 5; i++)
            {
                var a = i * Mathf.PI * 2f / 5f;
                var leaf = OcultaKit.Box(art, new Vector3(Mathf.Cos(a) * 0.22f, 0.95f + 0.12f * (i % 2), Mathf.Sin(a) * 0.22f), new Vector3(0.34f, 0.9f, 0.34f), Leaf, false, false, 0.16f);
                leaf.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * 16f, 0f, -Mathf.Cos(a) * 16f);
                Vida.Mark(leaf, Vida.Kind.Sway, 0.05f, 0.6f);
            }
            Solid(new Vector3(0f, 0.3f, 0f), new Vector3(0.6f, 0.6f, 0.6f));
        }

        private void Cooler(Transform art)
        {
            OcultaKit.Box(art, new Vector3(0f, 0.55f, 0f), new Vector3(0.55f, 1.1f, 0.55f), OcultaKit.Ceiling, false, false, 0.08f);
            OcultaKit.Box(art, new Vector3(0f, 1.42f, 0f), new Vector3(0.44f, 0.62f, 0.44f), OcultaKit.Water, false, false, 0.18f);
            OcultaKit.Box(art, new Vector3(0f, 0.8f, 0.3f), new Vector3(0.3f, 0.12f, 0.1f), OcultaKit.Dark, false, false, 0.03f);
            Solid(new Vector3(0f, 0.85f, 0f), new Vector3(0.55f, 1.7f, 0.55f));
        }

        // Grade de ar encostada na parede de trás (a peça olha para +z): sem colisor.
        private static void Vent(Transform art)
        {
            OcultaKit.Box(art, Vector3.zero, new Vector3(1.2f, 0.7f, 0.08f), OcultaKit.Metal, false, false, 0.04f);
            for (var i = 0; i < 4; i++)
                OcultaKit.Box(art, new Vector3(0f, -0.24f + i * 0.16f, 0.05f), new Vector3(1.0f, 0.05f, 0.04f), OcultaKit.Dark, false, false, 0.015f);
        }

        // Placa verde acesa com uma seta branca apontando para a direita de quem olha (sem letra nenhuma).
        private static void Arrow(Transform art)
        {
            OcultaKit.Box(art, Vector3.zero, new Vector3(1.3f, 0.6f, 0.1f), OcultaKit.Green, false, true, 0.06f);
            OcultaKit.Box(art, new Vector3(0.1f, 0f, 0.06f), new Vector3(0.7f, 0.14f, 0.03f), Color.white, false, true, 0.01f);
            foreach (var side in new[] { -1f, 1f })
            {
                var tip = OcultaKit.Box(art, new Vector3(-0.3f, side * 0.1f, 0.06f), new Vector3(0.4f, 0.14f, 0.03f), Color.white, false, true, 0.01f);
                tip.transform.localRotation = Quaternion.Euler(0f, 0f, side * 40f);
            }
        }
    }
}
