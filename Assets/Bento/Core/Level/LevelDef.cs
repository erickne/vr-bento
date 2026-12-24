using System;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Um nível escrito em JSON (Resources/Stories/&lt;historinha&gt;/levels/&lt;id&gt;.json).
    /// Dois mapas de letras do mesmo tamanho: height dá o chão, things dá o que fica em cima.
    /// Linha 0 é o norte (z maior); coluna 0 é o oeste (x menor).
    /// </summary>
    [Serializable]
    public sealed class LevelDef
    {
        public string id;
        public string title;
        /// <summary>Tema visual: "forest", "cave", "lake", "mountain" ou "playground".</summary>
        public string theme = "playground";
        /// <summary>Para onde a criança olha ao nascer, em graus (0 = norte, 90 = leste).</summary>
        public float spawnYaw;
        /// <summary>Lado de cada célula, em metros.</summary>
        public float cell = 2f;
        /// <summary>Altura de cada degrau, em metros.</summary>
        public float step = 1f;
        /// <summary>Chão: '0'..'9' é a altura em degraus; '.' é buraco (cair leva ao respawn); '~' é água rasa na altura 0.</summary>
        public string[] height = Array.Empty<string>();
        /// <summary>Coisas: '.' é nada; 'S' é onde a criança começa; outras letras estão na legenda.</summary>
        public string[] things = Array.Empty<string>();
        public LegendDef[] legend = Array.Empty<LegendDef>();
        /// <summary>Entidades fora da grade, com posição em metros.</summary>
        public EntityDef[] entities = Array.Empty<EntityDef>();
        public MissionDef[] missions = Array.Empty<MissionDef>();
        /// <summary>Itens de uso que valem nesta fase, além da bolha ("jetpack", "icegun"...). Ausente = só a bolha.</summary>
        public string[] items = Array.Empty<string>();

        public static LevelDef FromJson(string json) => JsonUtility.FromJson<LevelDef>(json);

        public int Rows => height.Length;
        public int Columns => height.Length == 0 ? 0 : height[0].Length;

        /// <summary>Centro da célula no chão, em metros. O nível é centrado na origem.</summary>
        public Vector3 CellCenter(int row, int column)
        {
            var x = (column - (Columns - 1) * 0.5f) * cell;
            var z = ((Rows - 1) * 0.5f - row) * cell;
            return new Vector3(x, HeightAt(row, column) * step, z);
        }

        /// <summary>Quantos degraus uma parede '#' passa do chão mais alto do nível: mais que qualquer pulo.</summary>
        public const int WallAboveSteps = 5;
        [NonSerialized] private int _wallSteps = -1;

        /// <summary>Altura das paredes '#', em degraus: o chão mais alto do nível mais WallAboveSteps.</summary>
        public int WallSteps
        {
            get
            {
                if (_wallSteps >= 0) return _wallSteps;
                var top = 0;
                foreach (var row in height)
                    foreach (var c in row)
                        top = Mathf.Max(top, c >= 'a' && c <= 'z' ? 10 + (c - 'a') : c >= '0' && c <= '9' ? c - '0' : 0);
                return _wallSteps = top + WallAboveSteps;
            }
        }

        /// <summary>Altura em degraus ('0'..'9', 'a'..'z' = 10..35, '#' = parede); -1 para buraco ou fora do mapa; 0 para água.</summary>
        public int HeightAt(int row, int column)
        {
            if (row < 0 || row >= Rows || column < 0 || column >= height[row].Length) return -1;
            var c = height[row][column];
            if (c == '~') return 0;
            if (c == '#') return WallSteps;
            if (c >= 'a' && c <= 'z') return 10 + (c - 'a');
            return c >= '0' && c <= '9' ? c - '0' : -1;
        }

        public bool IsWater(int row, int column) =>
            row >= 0 && row < Rows && column >= 0 && column < height[row].Length && height[row][column] == '~';
    }

    [Serializable]
    public sealed class LegendDef
    {
        /// <summary>Uma letra do mapa things.</summary>
        public string key;
        /// <summary>Nome da mecânica registrada: "nut", "spring", "creature"...</summary>
        public string type;
        /// <summary>Argumentos "chave=valor;chave=valor" (ver Params).</summary>
        public string args;
    }

    [Serializable]
    public sealed class EntityDef
    {
        public string type;
        public float x, y, z;
        public float yaw;
        public string args;
    }

    [Serializable]
    public sealed class MissionDef
    {
        public string id;
        public StepDef[] steps = Array.Empty<StepDef>();
    }

    [Serializable]
    public sealed class StepDef
    {
        /// <summary>
        /// O que precisa acontecer: "collect:nut", "deliver:fox", "deliver:*", "zone:topo",
        /// "signal:porta", "ability:double_jump". '*' depois dos dois-pontos aceita qualquer um.
        /// </summary>
        public string goal;
        public int count = 1;
        /// <summary>Ícone mostrado pelo Bipe e pelo HUD (nome de um desenho em Icons).</summary>
        public string icon;
    }
}
