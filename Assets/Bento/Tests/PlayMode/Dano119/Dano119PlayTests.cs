using System.Collections;
using Bento.Core;
using Bento.Core.Testing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Cartão 119 (com quadros): o boneco pisca ao perder um coração e a calibração do joystick nunca abre sozinha.</summary>
    public class Dano119PlayTests
    {
        [UnityTest]
        public IEnumerator Dano119_o_boneco_pisca_por_dois_segundos_e_volta_inteiro()
        {
            var game = TestKit.Game(out var fake, out _);
            var floor = TestKit.Floor();
            var motor = PlayerMotor.Create(game, game.LevelRoot);
            motor.Teleport(new Vector3(0f, 0.05f, 0f), 0f);
            yield return null;
            Assert.IsFalse(motor.Blinking);

            game.Events.Publish(new PlayerHurt { By = "test", Position = motor.Body.position, Seconds = Lives.GraceSeconds });
            var hidden = 0;
            var shown = 0;
            var end = Time.time + Lives.GraceSeconds - 0.1f;
            while (Time.time < end)
            {
                yield return null;
                Assert.IsTrue(motor.Blinking);
                if (motor.Avatar.BlinkHidden) hidden++; else shown++;
            }
            Assert.Greater(hidden, 3, "some várias vezes");
            Assert.Greater(shown, 3, "e volta várias vezes");

            yield return new WaitForSeconds(0.4f);
            yield return null;
            Assert.IsFalse(motor.Blinking);
            Assert.IsFalse(motor.Avatar.BlinkHidden, "no fim o boneco está inteiro");

            Object.Destroy(motor.gameObject);
            Object.Destroy(fake.Body.gameObject);
            Object.Destroy(floor);
            Object.Destroy(game.LevelRoot.gameObject);
        }

        [UnityTest]
        public IEnumerator Dano119_a_calibracao_nunca_abre_sozinha_so_pelo_pedido()
        {
            var host = new GameObject("Dano119Host");
            var cal = PadCalibration.Create(host.transform);
            var pad = InputSystem.AddDevice<Gamepad>();
            PadLayouts.ResetCurrent();   // controle "novo": nunca calibrado, nunca com layout escolhido
            Assert.IsTrue(PadLayouts.NeedsCalibration(Gamepad.current), "o caso que antes abria a tela sozinha");
            for (var i = 0; i < 30; i++)
            {
                yield return null;
                Assert.IsFalse(cal.IsOpen, "controle novo conectado: a tela não abre");
            }
            var map = PadLayouts.Resolve(Gamepad.current).Code;
            cal.Open();   // o botão "recalibrar" do painel dos pais
            Assert.IsTrue(cal.IsOpen, "pelo pedido dos pais abre");
            cal.Skip();
            Assert.AreEqual(map, PadLayouts.Resolve(Gamepad.current).Code, "pular não mexe na tabela");

            PadLayouts.ResetCurrent();
            InputSystem.RemoveDevice(pad);
            Object.Destroy(host);
        }
    }
}
