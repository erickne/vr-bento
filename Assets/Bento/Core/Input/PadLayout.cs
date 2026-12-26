using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Bento.Core
{
    /// <summary>Onde a letra A fica no controle: embaixo (Xbox, MFi) ou à direita (estilo Nintendo).</summary>
    public enum LabelLayout { AOnSouth, AOnEast }

    /// <summary>As letras dos quatro botões de rosto. O jogo é definido em letras: A pula e confirma, B interage e volta, X age, Y troca a ferramenta.</summary>
    public enum PadLabel { A, B, X, Y }

    /// <summary>As quatro posições dos botões de rosto, na ordem em que a tabela é guardada.</summary>
    public enum FacePos { South, East, West, North }

    /// <summary>
    /// Qual letra está em cada posição física do controle (tabela por posição). Imutável. Cada letra aparece uma vez,
    /// então nenhuma função se perde nem se repete. O código é de quatro letras na ordem baixo, direita, esquerda, cima:
    /// "ABXY" é o padrão Xbox/MFi (A embaixo) e "BAYX" o estilo Nintendo (A à direita).
    /// </summary>
    public sealed class PadMap
    {
        /// <summary>Código do padrão Xbox/MFi: A embaixo, B à direita, X à esquerda, Y em cima.</summary>
        public const string SouthCode = "ABXY";
        /// <summary>Código do estilo Nintendo: A à direita, B embaixo, X em cima, Y à esquerda.</summary>
        public const string EastCode = "BAYX";

        // Das letras do Xbox, no sentido anti-horário a partir do A: A, B, Y, X. Girar essa roda põe o A onde a criança apertou.
        private static readonly FacePos[] CounterClockwise = { FacePos.South, FacePos.East, FacePos.North, FacePos.West };
        private static readonly PadLabel[] XboxWheel = { PadLabel.A, PadLabel.B, PadLabel.Y, PadLabel.X };

        private readonly PadLabel[] _at = new PadLabel[4];

        private PadMap(PadLabel south, PadLabel east, PadLabel west, PadLabel north)
        {
            _at[(int)FacePos.South] = south; _at[(int)FacePos.East] = east;
            _at[(int)FacePos.West] = west; _at[(int)FacePos.North] = north;
        }

        /// <summary>A tabela do layout: A embaixo (Xbox, MFi) ou A à direita (Nintendo).</summary>
        public static PadMap FromLayout(LabelLayout layout) => layout == LabelLayout.AOnEast
            ? new PadMap(PadLabel.B, PadLabel.A, PadLabel.Y, PadLabel.X)
            : new PadMap(PadLabel.A, PadLabel.B, PadLabel.X, PadLabel.Y);

        /// <summary>
        /// A tabela que põe o A na posição apertada. Embaixo e à direita dão os dois layouts conhecidos; à esquerda
        /// e em cima giram a roda do Xbox (B, Y, X seguem o A no sentido anti-horário).
        /// </summary>
        public static PadMap FromA(FacePos a)
        {
            if (a == FacePos.South) return FromLayout(LabelLayout.AOnSouth);
            if (a == FacePos.East) return FromLayout(LabelLayout.AOnEast);
            var start = Array.IndexOf(CounterClockwise, a);
            var at = new PadLabel[4];
            for (var k = 0; k < 4; k++) at[(int)CounterClockwise[(start + k) % 4]] = XboxWheel[k];
            return new PadMap(at[(int)FacePos.South], at[(int)FacePos.East], at[(int)FacePos.West], at[(int)FacePos.North]);
        }

        /// <summary>Lê o código de quatro letras (ex.: "ABXY"). Falha se faltar ou repetir letra.</summary>
        public static bool TryParse(string code, out PadMap map)
        {
            map = null;
            if (string.IsNullOrEmpty(code) || code.Length != 4) return false;
            var at = new PadLabel[4];
            var seen = 0;
            for (var i = 0; i < 4; i++)
            {
                var index = "ABXY".IndexOf(char.ToUpperInvariant(code[i]));
                if (index < 0 || (seen & (1 << index)) != 0) return false;
                seen |= 1 << index;
                at[i] = (PadLabel)index;
            }
            map = new PadMap(at[(int)FacePos.South], at[(int)FacePos.East], at[(int)FacePos.West], at[(int)FacePos.North]);
            return true;
        }

        /// <summary>A letra que está nesta posição.</summary>
        public PadLabel LabelAt(FacePos position) => _at[(int)position];

        /// <summary>A posição onde esta letra está.</summary>
        public FacePos PositionOf(PadLabel label)
        {
            for (var i = 0; i < 4; i++) if (_at[i] == label) return (FacePos)i;
            return FacePos.South;
        }

        /// <summary>O botão do controle que tem esta letra.</summary>
        public ButtonControl Button(Gamepad pad, PadLabel label)
        {
            switch (PositionOf(label))
            {
                case FacePos.East: return pad.buttonEast;
                case FacePos.West: return pad.buttonWest;
                case FacePos.North: return pad.buttonNorth;
                default: return pad.buttonSouth;
            }
        }

        /// <summary>O código de quatro letras na ordem baixo, direita, esquerda, cima.</summary>
        public string Code => new string(new[] { Letter(_at[0]), Letter(_at[1]), Letter(_at[2]), Letter(_at[3]) });

        /// <summary>A letra A está embaixo?</summary>
        public bool ANorth => PositionOf(PadLabel.A) == FacePos.North;

        /// <summary>O layout conhecido desta tabela, ou nulo se ela é um arranjo próprio (calibrada em cima ou à esquerda).</summary>
        public LabelLayout? Layout => Code == SouthCode ? LabelLayout.AOnSouth : Code == EastCode ? LabelLayout.AOnEast : (LabelLayout?)null;

        /// <summary>Letra do rótulo.</summary>
        public static char Letter(PadLabel label) => "ABXY"[(int)label];

        /// <inheritdoc />
        public override string ToString() => Code;
    }

    /// <summary>
    /// Escolhe e guarda o layout das letras por aparelho. A ordem: o que os pais ou a calibração guardaram para este
    /// controle (PlayerPrefs, nunca no save) e, sem nada guardado, o que o nome e o tipo do aparelho sugerem.
    /// Sem controle conectado vale a entrada "default" (testes, fotos e o painel dos pais).
    /// </summary>
    public static class PadLayouts
    {
        private const string MapKey = "bento.pad.map.";
        private const string CalibrationKey = "bento.pad.cal.";
        /// <summary>Chave usada quando não há controle conectado.</summary>
        public const string DefaultKey = "default";
        /// <summary>Calibração nunca respondida.</summary>
        public const int CalibrationNone = 0;
        /// <summary>A criança (ou o pai) apertou o A e a tabela foi guardada.</summary>
        public const int CalibrationDone = 1;
        /// <summary>Pulada pelo toque: não pergunta de novo neste aparelho.</summary>
        public const int CalibrationSkipped = 2;

        private static Gamepad _cachedPad;
        private static int _cachedVersion = -1;
        private static PadMap _cached;

        /// <summary>Sobe a cada gravação: quem guarda a tabela em cache sabe quando reler.</summary>
        public static int Version { get; private set; }

        /// <summary>
        /// Adivinha o layout pelo tipo (layout do Input System), pelo nome e pelo produto. Nintendo, Switch, Pro Controller,
        /// Joy-Con e 8BitDo contam como A à direita; Xbox, DualShock, DualSense e MFi (iOS) como A embaixo.
        /// </summary>
        public static LabelLayout Detect(string layoutName, string name, string product)
        {
            var text = ((layoutName ?? "") + "|" + (name ?? "") + "|" + (product ?? "")).ToLowerInvariant();
            if (text.Contains("xinput") || text.Contains("dualshock") || text.Contains("dualsense") || text.Contains("ioscontroller")
                || text.Contains("iosgamecontroller") || text.Contains("xbox")) return LabelLayout.AOnSouth;
            foreach (var hint in new[] { "switch", "nintendo", "pro controller", "joy-con", "joycon", "8bitdo" })
                if (text.Contains(hint)) return LabelLayout.AOnEast;
            return LabelLayout.AOnSouth;
        }

        /// <summary>A chave deste aparelho nas preferências: tipo, produto e nome (o tipo sozinho é igual em muitos controles).</summary>
        public static string DeviceKey(InputDevice device)
        {
            if (device == null) return DefaultKey;
            var d = device.description;
            var raw = device.layout + "|" + (string.IsNullOrEmpty(d.product) ? device.name : d.product) + "|" + d.manufacturer;
            var chars = raw.ToCharArray();
            for (var i = 0; i < chars.Length; i++) if (!char.IsLetterOrDigit(chars[i])) chars[i] = '_';
            return new string(chars);
        }

        /// <summary>A tabela de agora: a guardada para o controle conectado, ou a que o aparelho sugere, ou a padrão sem controle.</summary>
        public static PadMap Current()
        {
            var pad = Gamepad.current;
            if (pad == _cachedPad && _cachedVersion == Version && _cached != null) return _cached;
            _cachedPad = pad;
            _cachedVersion = Version;
            _cached = Resolve(pad);
            return _cached;
        }

        /// <summary>A tabela de um controle (guardada ou adivinhada). Nulo vale "sem controle".</summary>
        public static PadMap Resolve(Gamepad pad)
        {
            var key = DeviceKey(pad);
            if (TryLoad(key, out var saved)) return saved;
            if (pad == null) return PadMap.FromLayout(LabelLayout.AOnSouth);
            return PadMap.FromLayout(Detect(pad.layout, pad.name, pad.description.product));
        }

        /// <summary>Há uma tabela guardada para esta chave?</summary>
        public static bool TryLoad(string key, out PadMap map)
        {
            map = null;
            return PlayerPrefs.HasKey(MapKey + key) && PadMap.TryParse(PlayerPrefs.GetString(MapKey + key), out map);
        }

        /// <summary>Guarda a tabela do controle de agora (ou a padrão, sem controle) e marca a calibração como feita.</summary>
        public static void SaveCurrent(PadMap map) => Save(DeviceKey(Gamepad.current), map, CalibrationDone);

        /// <summary>Guarda a tabela desta chave e o estado da calibração.</summary>
        public static void Save(string key, PadMap map, int calibration)
        {
            PlayerPrefs.SetString(MapKey + key, map.Code);
            PlayerPrefs.SetInt(CalibrationKey + key, calibration);
            PlayerPrefs.Save();
            Version++;
        }

        /// <summary>O estado da calibração deste controle (nunca, feita, pulada).</summary>
        public static int CalibrationState(Gamepad pad) => PlayerPrefs.GetInt(CalibrationKey + DeviceKey(pad), CalibrationNone);

        /// <summary>Marca a calibração do controle de agora como pulada (a tabela adivinhada continua valendo).</summary>
        public static void SkipCalibration()
        {
            PlayerPrefs.SetInt(CalibrationKey + DeviceKey(Gamepad.current), CalibrationSkipped);
            PlayerPrefs.Save();
            Version++;
        }

        /// <summary>Esquece a tabela e a calibração do controle de agora (volta a adivinhar e a perguntar).</summary>
        public static void ResetCurrent()
        {
            var key = DeviceKey(Gamepad.current);
            PlayerPrefs.DeleteKey(MapKey + key);
            PlayerPrefs.DeleteKey(CalibrationKey + key);
            Version++;
        }

        /// <summary>Um controle conectado que nunca foi calibrado nem teve o layout escolhido: hora de perguntar.</summary>
        public static bool NeedsCalibration(Gamepad pad) =>
            pad != null && CalibrationState(pad) == CalibrationNone && !PlayerPrefs.HasKey(MapKey + DeviceKey(pad));

        /// <summary>Troca entre A embaixo e A à direita (o botão dos pais). Um arranjo próprio volta para A embaixo.</summary>
        public static PadMap Toggle()
        {
            var next = Current().Layout == LabelLayout.AOnSouth ? LabelLayout.AOnEast : LabelLayout.AOnSouth;
            var map = PadMap.FromLayout(next);
            SaveCurrent(map);
            return map;
        }

        /// <summary>A linha do diário de depuração: nome, tipo, produto, o que se adivinhou e a tabela escolhida.</summary>
        public static string Describe(Gamepad pad)
        {
            if (pad == null) return "PadLayout: sem controle, tabela " + Current().Code;
            var guess = Detect(pad.layout, pad.name, pad.description.product);
            var map = Resolve(pad);
            return "PadLayout: nome='" + pad.name + "' tipo='" + pad.layout + "' produto='" + pad.description.product
                + "' adivinhado=" + guess + " escolhido=" + (map.Layout.HasValue ? map.Layout.Value.ToString() : "personalizado")
                + " tabela(baixo,direita,esquerda,cima)=" + map.Code + " calibracao=" + CalibrationState(pad);
        }
    }
}
