using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Vida nas peças (cartão 98, terceira volta): o movimento é feito no shader (Bento/Toy) a partir de uma marca
    /// na malha, sem script por peça, sem material novo e sem mexer no colisor. A marca vai no quarto UV, o mesmo
    /// da marca de cenário: y = tipo de movimento, z = tamanho, w = velocidade. Desligado no nível Off e com
    /// BENTO_OBJETOS=0 (o shader olha o global _VrFxObjetos).
    /// </summary>
    public static class Vida
    {
        /// <summary>Tipo de movimento. O tamanho (amount) de cada um está entre parênteses.</summary>
        public enum Kind
        {
            /// <summary>Parado.</summary>
            None = 0,
            /// <summary>Balança com o vento, mais no alto e nada no pé (metros no topo): moita, placa, poste fino.</summary>
            Sway = 1,
            /// <summary>Pano que ondula a partir do lado preso (metros na ponta solta): use com RoundMesh.Cloth.</summary>
            Cloth = 2,
            /// <summary>Respira: incha e desincha devagar (fração do tamanho, 0.03 = 3%): bichos, balão.</summary>
            Breathe = 3,
            /// <summary>Gira em volta do eixo y da peça e sobe e desce (metros de sobe e desce): coletáveis.</summary>
            SpinBob = 4,
            /// <summary>Treme feito gelatina, mais no alto (metros no topo): antena, gelatina, mola parada.</summary>
            Wobble = 5,
        }

        /// <summary>Canal de UV da marca (o mesmo de ObjetosEstilo.MarkChannel).</summary>
        public const int MarkChannel = 3;

        private const float AmountQuantum = 1000f;   // passos do cache por metro (1 mm)
        private const float SpeedQuantum = 100f;

        private static readonly Dictionary<(Mesh, Kind, int, int), Mesh> Marked = new Dictionary<(Mesh, Kind, int, int), Mesh>();

        /// <summary>
        /// Verdadeiro quando as formas novas e a vida valem: gráfico ligado e BENTO_OBJETOS diferente de 0. Quem monta
        /// peça nova pergunta aqui e, se for falso, monta a peça de antes (é o "antes" das fotos e o nível Off).
        /// </summary>
        public static bool On => !Objetos.Off && !ToyLook.Off && Grafico.Tier != Grafico.Level.Off;

        /// <summary>
        /// Cópia da malha com a marca de movimento em todos os vértices. Em cache por malha, tipo, tamanho e velocidade;
        /// devolve a própria malha se a vida está desligada, se o tipo é None ou se não dá para ler a malha.
        /// </summary>
        public static Mesh Mark(Mesh source, Kind kind, float amount, float speed = 1f)
        {
            if (source == null || kind == Kind.None || !On || !source.isReadable) return source;
            var key = (source, kind, Mathf.RoundToInt(amount * AmountQuantum), Mathf.RoundToInt(speed * SpeedQuantum));
            if (Marked.TryGetValue(key, out var made) && made != null) return made;
            made = Object.Instantiate(source);
            made.name = "vida_" + source.name;
            made.hideFlags = HideFlags.HideAndDontSave;
            var marks = new List<Vector4>();
            made.GetUVs(MarkChannel, marks);
            var scenery = marks.Count == made.vertexCount;
            if (!scenery) { marks.Clear(); for (var i = 0; i < made.vertexCount; i++) marks.Add(Vector4.zero); }
            for (var i = 0; i < marks.Count; i++) marks[i] = new Vector4(scenery ? marks[i].x : 0f, (float)kind, amount, speed);
            made.SetUVs(MarkChannel, marks);
            Marked[key] = made;
            return made;
        }

        /// <summary>Troca a malha da peça pela cópia marcada. A peça continua com o mesmo material e sem script.</summary>
        public static void Mark(GameObject part, Kind kind, float amount, float speed = 1f)
        {
            var filter = part != null ? part.GetComponent<MeshFilter>() : null;
            if (filter != null) filter.sharedMesh = Mark(filter.sharedMesh, kind, amount, speed);
        }
    }
}
