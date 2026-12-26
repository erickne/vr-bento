using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Tabelas de letras do joystick (cartão 118): nenhuma função se perde ou se repete, detecção e calibração.</summary>
    public class Botoes118PadTests
    {
        [Test]
        public void Botoes118_cada_layout_mapeia_cada_letra_uma_vez()
        {
            foreach (var layout in new[] { LabelLayout.AOnSouth, LabelLayout.AOnEast })
                AssertEveryLabelOnce(PadMap.FromLayout(layout));
        }

        [Test]
        public void Botoes118_calibracao_em_qualquer_posicao_mapeia_cada_letra_uma_vez()
        {
            foreach (FacePos a in System.Enum.GetValues(typeof(FacePos)))
            {
                var map = PadMap.FromA(a);
                AssertEveryLabelOnce(map);
                Assert.AreEqual(a, map.PositionOf(PadLabel.A));
            }
        }

        [Test]
        public void Botoes118_embaixo_e_direita_dao_os_dois_layouts()
        {
            Assert.AreEqual(LabelLayout.AOnSouth, PadMap.FromA(FacePos.South).Layout);
            Assert.AreEqual(LabelLayout.AOnEast, PadMap.FromA(FacePos.East).Layout);
            Assert.IsNull(PadMap.FromA(FacePos.West).Layout);
            Assert.IsNull(PadMap.FromA(FacePos.North).Layout);
        }

        [Test]
        public void Botoes118_tabelas_dos_layouts()
        {
            var south = PadMap.FromLayout(LabelLayout.AOnSouth);
            Assert.AreEqual(FacePos.South, south.PositionOf(PadLabel.A));
            Assert.AreEqual(FacePos.East, south.PositionOf(PadLabel.B));
            Assert.AreEqual(FacePos.West, south.PositionOf(PadLabel.X));
            Assert.AreEqual(FacePos.North, south.PositionOf(PadLabel.Y));
            var east = PadMap.FromLayout(LabelLayout.AOnEast);
            Assert.AreEqual(FacePos.East, east.PositionOf(PadLabel.A));
            Assert.AreEqual(FacePos.South, east.PositionOf(PadLabel.B));
            Assert.AreEqual(FacePos.North, east.PositionOf(PadLabel.X));
            Assert.AreEqual(FacePos.West, east.PositionOf(PadLabel.Y));
        }

        [Test]
        public void Botoes118_codigo_ida_e_volta_e_recusa_repetidas()
        {
            Assert.IsTrue(PadMap.TryParse("BAYX", out var map));
            Assert.AreEqual(LabelLayout.AOnEast, map.Layout);
            Assert.IsFalse(PadMap.TryParse("AAXY", out _));
            Assert.IsFalse(PadMap.TryParse("ABX", out _));
        }

        [Test]
        public void Botoes118_detecta_nintendo_e_xbox()
        {
            Assert.AreEqual(LabelLayout.AOnEast, PadLayouts.Detect("SwitchProControllerHID", "Pro Controller", ""));
            Assert.AreEqual(LabelLayout.AOnEast, PadLayouts.Detect("Gamepad", "Joy-Con (L)", ""));
            Assert.AreEqual(LabelLayout.AOnEast, PadLayouts.Detect("Gamepad", "8BitDo Pro 2", ""));
            Assert.AreEqual(LabelLayout.AOnSouth, PadLayouts.Detect("XInputController", "Xbox Controller", ""));
            Assert.AreEqual(LabelLayout.AOnSouth, PadLayouts.Detect("DualShockGamepad", "Wireless Controller", ""));
            Assert.AreEqual(LabelLayout.AOnSouth, PadLayouts.Detect("iOSGameController", "Controller", ""));
            Assert.AreEqual(LabelLayout.AOnSouth, PadLayouts.Detect("Gamepad", "Generic", ""));
        }

        [Test]
        public void Botoes118_guardar_e_ler_por_aparelho()
        {
            const string key = "teste118";
            PadLayouts.Save(key, PadMap.FromA(FacePos.West), PadLayouts.CalibrationDone);
            Assert.IsTrue(PadLayouts.TryLoad(key, out var map));
            Assert.AreEqual(FacePos.West, map.PositionOf(PadLabel.A));
            PlayerPrefs.DeleteKey("bento.pad.map." + key);
            PlayerPrefs.DeleteKey("bento.pad.cal." + key);
        }

        private static void AssertEveryLabelOnce(PadMap map)
        {
            var seen = new System.Collections.Generic.HashSet<PadLabel>();
            foreach (FacePos p in System.Enum.GetValues(typeof(FacePos))) Assert.IsTrue(seen.Add(map.LabelAt(p)), map.Code);
            Assert.AreEqual(4, seen.Count);
        }
    }
}
