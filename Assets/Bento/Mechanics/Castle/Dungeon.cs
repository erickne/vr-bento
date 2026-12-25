using System;
using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Masmorra: andar de baixo de pedra escura, com escada descendo do piso de cima, corredor com tochas e seis celas
    /// cujas grades sobem com o sinal (ou com a alavanca do fim do corredor). Fica embaixo do salão no castelo grande;
    /// sozinha, ganha uma praça por cima com escada de fora. Dentro, o clima vira caverna.
    /// Args: w (16), d (12), roof=1, signal (padrão cells), mood (tema de dentro; none desliga), look (padrão dark).
    /// </summary>
    public sealed class Dungeon : CastlePiece
    {
        /// <summary>Meia largura do corredor, em metros.</summary>
        public const float CorridorHalfM = 1.5f;
        /// <summary>Onde começa a parte das celas (x local, m); a oeste dele fica a escada.</summary>
        public const float CellsFromX = -1.4f;
        private const int CellsPerSide = 3;
        private const float BarsRaiseSeconds = 1.5f;
        private const float BarsHeightM = 2.6f;
        private const float StairWM = 1.6f;   // m; a escada fica no lado sul do corredor e deixa um corredor livre ao norte

        private readonly List<Transform> _doors = new List<Transform>();
        private float _open;
        private bool _opening;
        private string _signal;
        private IDisposable _sub;

        /// <summary>As grades terminaram de subir.</summary>
        public bool CellsOpen => _open >= 1f;
        /// <summary>Quantas celas.</summary>
        public int Cells => _doors.Count;

        protected override string DefaultLook => "dark";

        protected override void Make(Params args)
        {
            var w = Mathf.Max(12f, args.GetFloat("w", 16f));
            var d = Mathf.Max(10f, args.GetFloat("d", 12f));
            var roof = args.GetBool("roof", true);
            _signal = args.GetString("signal", "cells");
            var hw = w * 0.5f; var hd = d * 0.5f;
            var t = Hall.WallTM;
            var iw = hw - t; var id = hd - t;
            var H = CastleKit.StoreyM;
            var g0 = Site.Group("Inside", Vector3.zero);
            var g1 = Site.Group("Ceiling", Vector3.up * H);
            Site.See().Add(g0, false);
            Site.See().Add(g1, true);

            CastleParts.Floor(Site, Vector3.zero, w - 0.2f, d - 0.2f, Style.Floor, g0, "", 0f, false);
            Site.Pad(Vector3.zero, iw * 2f, CorridorHalfM * 2f, "corridor");
            CastleParts.Wall(Site, new Vector3(-hw, 0f, -hd + t * 0.5f), new Vector3(hw, 0f, -hd + t * 0.5f), H, t, Style.Wall, g0, true);
            CastleParts.Wall(Site, new Vector3(hw, 0f, hd - t * 0.5f), new Vector3(-hw, 0f, hd - t * 0.5f), H, t, Style.Wall, g0, true);
            CastleParts.Wall(Site, new Vector3(hw - t * 0.5f, 0f, -id), new Vector3(hw - t * 0.5f, 0f, id), H, t, Style.Wall, g0, true);
            CastleParts.Wall(Site, new Vector3(-hw + t * 0.5f, 0f, id), new Vector3(-hw + t * 0.5f, 0f, -id), H, t, Style.Wall, g0, true);
            // Pedra maciça dos dois lados da escada.
            var blockW = CellsFromX + iw;
            foreach (var s in new[] { -1f, 1f })
                Site.Block(new Vector3((-iw + CellsFromX) * 0.5f, H * 0.5f, s * (CorridorHalfM + id) * 0.5f), new Vector3(blockW, H, id - CorridorHalfM), Style.Trim, 0f, g0);

            // A escada desce da praça até o fundo oeste. Ela ocupa só o lado sul: com a largura toda, o miolo maciço
            // dela fechava o corredor e as celas ficavam sem caminho (cartão 76). Quem desce volta pelo lado norte.
            var stairZ = -CorridorHalfM + StairWM * 0.5f;
            CastleParts.Stairs(Site, new Vector3(-iw + 0.3f, 0f, stairZ), 90f, H, StairWM, Style.Trim, g0);
            // Grade na beira de cima do vão do lado livre, para não cair da praça (ou do salão) no corredor.
            CastleParts.Rail(Site, new Vector3(CellsFromX, H, -CorridorHalfM + StairWM), new Vector3(CellsFromX, H, CorridorHalfM), H, g1, Style.Metal);

            // Celas: paredes entre elas, grades fixas e a porta de grade que sobe.
            var cellW = (iw - CellsFromX) / CellsPerSide;
            foreach (var s in new[] { -1f, 1f })
            {
                for (var i = 0; i < CellsPerSide; i++)
                {
                    var x0 = CellsFromX + i * cellW;
                    var cx = x0 + cellW * 0.5f;
                    if (i > 0)
                        Site.Block(new Vector3(x0, H * 0.5f, s * (CorridorHalfM + id) * 0.5f), new Vector3(0.3f, H, id - CorridorHalfM), Style.Wall, 0f, g0);
                    var front = s * CorridorHalfM;
                    for (var k = 0; k < 2; k++)
                    {
                        var side = k == 0 ? -1f : 1f;
                        var bx = cx + side * (cellW * 0.5f + 0.7f) * 0.5f;
                        var len = cellW * 0.5f - 0.7f;
                        Bars(new Vector3(bx, 0f, front), len, BarsHeightM, g0, true);
                    }
                    Site.Block(new Vector3(cx, (BarsHeightM + H) * 0.5f, front), new Vector3(cellW, H - BarsHeightM, 0.3f), Style.Trim, 0f, g0);
                    var door = new GameObject("CellDoor").transform;
                    door.SetParent(transform, false);
                    door.localPosition = new Vector3(cx, 0f, front);
                    Bars(Vector3.zero, 1.4f, BarsHeightM, door, false);
                    var box = door.gameObject.AddComponent<BoxCollider>();
                    box.center = new Vector3(0f, BarsHeightM * 0.5f, 0f);
                    box.size = new Vector3(1.4f, BarsHeightM, 0.2f);
                    door.gameObject.AddComponent<Rigidbody>().isKinematic = true;
                    Site.Colliders++;
                    _doors.Add(door);
                    var inside = new Vector3(cx, 0f, s * (CorridorHalfM + id) * 0.5f);
                    Site.Pad(inside, cellW - 0.4f, id - CorridorHalfM, "cell");
                    Site.Link(new Vector3(cx, 0f, s * (CorridorHalfM - 0.7f)), new Vector3(cx, 0f, s * (CorridorHalfM + 0.8f)), true, "cell", _signal);
                    // Palha e uma tigela: a cela é um bom lugar para esconder moedas.
                    Site.Cube(inside + new Vector3(-cellW * 0.25f, 0.06f, s * 0.8f), new Vector3(1.2f, 0.1f, 0.9f), new Color(0.9f, 0.8f, 0.4f), 15f, g0);
                }
            }

            // Tochas e correntes no corredor, alavanca no fim.
            for (var x = 0.2f; x < iw - 0.5f; x += 3f)
                Site.Torch(new Vector3(x, 2.4f, CorridorHalfM - 0.12f), 0f);
            Site.Torch(new Vector3(iw - 0.12f, 2.2f, 0f), 90f);
            for (var i = 0; i < 2; i++)
                Site.Cube(new Vector3(-iw + 0.3f, 2f, (i == 0 ? -1f : 1f) * (CorridorHalfM + 0.3f)), new Vector3(0.06f, 1.4f, 0.06f), Style.Metal);
            var lever = Child<CastleLever>("CastleLever", new Vector3(iw - 0.6f, 0f, -CorridorHalfM + 0.5f), 270f, "signal=" + _signal);
            lever.name = "CellsLever";
            for (var i = 0; i < 2; i++)
            {
                var at = new Vector3(iw - 0.7f, 0.5f, CorridorHalfM - 0.5f - i * 0.75f);
                Site.Shape(PrimitiveType.Cylinder, at, new Vector3(0.6f, 0.5f, 0.6f), Style.Wood);
                Site.Solid(at, new Vector3(0.5f, 1f, 0.5f));
            }

            if (roof) Plaza(w, d, iw, id, H, g1, args.GetString("access", "stairs") == "stairs");
            var mood = args.GetString("mood", "cave");
            if (mood != "none")
                Child<MoodZone>("Mood", Vector3.up * 0.05f, 0f, $"theme={mood};w={CastleKit.F(w - 0.6f)};d={CastleKit.F(d - 0.6f)};h={CastleKit.F(H - 0.1f)}");

            Site.Walk(new Vector3(1.2f, H, 0f));
            Site.Walk(new Vector3(-1.1f, H, -CorridorHalfM + StairWM * 0.5f));
            Site.Walk(new Vector3(-iw + 0.6f, 0f, -CorridorHalfM + StairWM * 0.5f));
            Site.Walk(new Vector3(-iw + 0.6f, 0f, StairWM * 0.5f));
            Site.Walk(new Vector3(CellsFromX + 0.5f, 0f, StairWM * 0.5f));
            Site.Walk(new Vector3(iw - 1.6f, 0f, 0.3f));
            _sub = Game.Events.Subscribe<Signal>(e =>
            {
                if (_opening || !string.Equals(e.Name, _signal, StringComparison.OrdinalIgnoreCase)) return;
                _opening = true;
                Game.Audio.Play(Cue.Clank, transform.position, 0.8f);   // as grades das celas destravam
            });
        }

        // Fileira de barras de ferro com travessas, centrada em at (local de g), ao longo de x.
        private void Bars(Vector3 at, float length, float h, Transform g, bool solid)
        {
            var n = Mathf.Max(2, Mathf.RoundToInt(length / 0.3f));
            for (var i = 0; i <= n; i++)
                Art.Part(PrimitiveType.Cube, g, at + new Vector3(-length * 0.5f + i * length / n, h * 0.5f, 0f), new Vector3(0.07f, h, 0.07f), Style.Metal);
            Art.Part(PrimitiveType.Cube, g, at + new Vector3(0f, h - 0.1f, 0f), new Vector3(length, 0.1f, 0.1f), Style.Metal);
            Art.Part(PrimitiveType.Cube, g, at + new Vector3(0f, 0.9f, 0f), new Vector3(length, 0.08f, 0.09f), Style.Metal);
            if (solid) Site.Solid(at + new Vector3(0f, h * 0.5f, 0f), new Vector3(length, h, 0.2f));
        }

        private void Plaza(float w, float d, float iw, float id, float h, Transform g, bool access)
        {
            var hw = w * 0.5f; var hd = d * 0.5f;
            var c = CorridorHalfM;
            CastleParts.Floor(Site, new Vector3(0f, h, (c + hd) * 0.5f), w, hd - c, Style.Floor, g, "plazaN");
            CastleParts.Floor(Site, new Vector3(0f, h, -(c + hd) * 0.5f), w, hd - c, Style.Floor, g, "plazaS");
            CastleParts.Floor(Site, new Vector3((CellsFromX + hw) * 0.5f, h, 0f), hw - CellsFromX, 2f * c, Style.Floor, g, "plaza");
            Site.Link(new Vector3(2f, h, 0f), new Vector3(2f, h, c + 1f), true, "plaza");
            Site.Link(new Vector3(2f, h, 0f), new Vector3(2f, h, -c - 1f), true, "plaza");
            CastleParts.Rail(Site, new Vector3(-iw - 0.1f, h, c + 0.05f), new Vector3(CellsFromX, h, c + 0.05f), h, g, Style.Metal);
            CastleParts.Rail(Site, new Vector3(-iw - 0.1f, h, -c - 0.05f), new Vector3(CellsFromX, h, -c - 0.05f), h, g, Style.Metal);
            CastleParts.Rail(Site, new Vector3(-iw - 0.1f, h, -c), new Vector3(-iw - 0.1f, h, c), h, g, Style.Metal);
            var px = hw - 0.2f; var pz = hd - 0.2f;
            CastleParts.Parapet(Site, new Vector3(px, h, -pz), new Vector3(px, h, pz), h, g, true, Style.Wall);
            CastleParts.Parapet(Site, new Vector3(px, h, pz), new Vector3(-px, h, pz), h, g, true, Style.Wall);
            CastleParts.Parapet(Site, new Vector3(-px, h, pz), new Vector3(-px, h, -pz), h, g, true, Style.Wall);
            if (access)
            {
                var run = Mathf.RoundToInt(h / CastleKit.StepRiseM) * CastleParts.TreadM;
                var bottom = new Vector3(hw - 0.2f - run, 0f, -hd - 0.75f);
                var top = CastleParts.Stairs(Site, bottom, 90f, h, 1.5f, Style.Trim, Site.Art);
                // Patamar maciço no alto: a escada corre por fora da praça e acabava no ar (cartão 76).
                Site.Block(top + Vector3.right * 0.6f - Vector3.up * (h * 0.5f), new Vector3(1.2f, h, 1.5f), Style.Trim, 0f, Site.Art);
                CastleParts.Parapet(Site, new Vector3(-px, h, -pz), new Vector3(top.x - 2.2f, h, -pz), h, g, true, Style.Wall);
                Site.Link(top, new Vector3(top.x - 1f, h, -hd + 1.2f), true, "plaza");
                Site.Walk(bottom + new Vector3(-1.5f, 0f, 0f));
                Site.Walk(top - new Vector3(0.5f, 0f, 0f));
                Site.Walk(new Vector3(top.x - 1.2f, h, -hd + 1.5f));
            }
            else CastleParts.Parapet(Site, new Vector3(-px, h, -pz), new Vector3(px, h, -pz), h, g, true, Style.Wall);
        }

        private void Update()
        {
            if (!_opening || _open >= 1f) return;
            _open = Mathf.MoveTowards(_open, 1f, Time.deltaTime / BarsRaiseSeconds);
            if (_open >= 1f) Game.Audio.Play(Cue.Clank, transform.position, 0.6f);   // e travam no alto
            var y = Mathf.SmoothStep(0f, BarsHeightM - 0.2f, _open);
            foreach (var door in _doors) door.localPosition = new Vector3(door.localPosition.x, y, door.localPosition.z);
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
