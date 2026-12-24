using System;
using System.Collections.Generic;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>
    /// O disco voador das fases de hoje agora aguenta a criança em pé. Confere que subir nele não abre atalho:
    /// do topo do disco, o pulo mais alto não alcança chão que do chão embaixo dele não se alcançaria.
    /// </summary>
    public class ItensSaucerShortcutTests
    {
        private const float HoverM = 2.2f + 0.15f;   // altura do disco + balanço (Saucer)
        private const float TopAboveCenterM = 0.225f;
        private const float GroundJumpM = 2.2f + 1.7f; // pulo + pulo duplo (MotorSettings)
        private const float LookAroundM = 8f;        // até onde a criança cai pulando do disco

        private static IEnumerable<string> Levels()
        {
            foreach (var story in ContentStories.Stories)
                foreach (var id in LevelLoader.Levels(story)) yield return story + "/" + id;
        }

        [Test]
        public void ItensSaucer_em_pe_no_disco_nao_abre_atalho([ValueSource(nameof(Levels))] string storyLevel)
        {
            var slash = storyLevel.IndexOf('/');
            var def = LevelLoader.Load(storyLevel.Substring(0, slash), storyLevel.Substring(slash + 1));
            foreach (var at in Saucers(def))
            {
                var top = at.y + HoverM + TopAboveCenterM;
                // Chão mais alto que dá para alcançar sem o disco, a partir do chão embaixo dele.
                var ground = at.y;
                var reachedWithout = ground + GroundJumpM;
                var reachedWith = top + GroundJumpM;
                for (var r = 0; r < def.Rows; r++)
                for (var c = 0; c < def.Columns; c++)
                {
                    var h = def.HeightAt(r, c);
                    if (h < 0 || h >= def.WallSteps) continue;
                    var cell = def.CellCenter(r, c);
                    if (new Vector2(cell.x - at.x, cell.z - at.z).magnitude > LookAroundM) continue;
                    var y = h * def.step;
                    // Disco que nem dá para alcançar (alto demais) não leva ninguém a lugar nenhum.
                    if (top > reachedWithout && top > MaxNear(def, at) + GroundJumpM) continue;
                    if (y > reachedWithout && y <= reachedWith)
                        Assert.Fail($"{storyLevel}: do disco em {at} a criança alcança o chão {y} m na célula {r},{c}");
                }
            }
        }

        private static float MaxNear(LevelDef def, Vector3 at)
        {
            var best = 0f;
            for (var r = 0; r < def.Rows; r++)
            for (var c = 0; c < def.Columns; c++)
            {
                var h = def.HeightAt(r, c);
                if (h < 0 || h >= def.WallSteps) continue;
                var cell = def.CellCenter(r, c);
                if (new Vector2(cell.x - at.x, cell.z - at.z).magnitude > LookAroundM) continue;
                best = Mathf.Max(best, h * def.step);
            }
            return best;
        }

        private static List<Vector3> Saucers(LevelDef def)
        {
            var list = new List<Vector3>();
            for (var r = 0; r < def.Rows; r++)
            for (var c = 0; c < def.things[r].Length; c++)
            {
                var legend = Array.Find(def.legend, l => l.key.Length == 1 && l.key[0] == def.things[r][c]);
                if (legend != null && legend.type == "saucer") list.Add(def.CellCenter(r, c));
            }
            foreach (var e in def.entities)
                if (e.type == "saucer") list.Add(new Vector3(e.x, e.y, e.z));
            return list;
        }
    }
}
