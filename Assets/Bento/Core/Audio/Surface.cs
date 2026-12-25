using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>O tipo de chão debaixo do pé, para escolher o som do passo.</summary>
    public enum Surface { Grass, Stone, Wood, Sand, Snow, Metal, Water }

    /// <summary>Adivinha o chão pela cor da peça (tudo é pintado por código) ou pelo lugar. Lógica pura.</summary>
    public static class SurfaceSense
    {
        /// <summary>Quanto desce o raio que procura o chão do pé (m), a partir de 0,3 m acima dele.</summary>
        public const float ProbeM = 1.2f;

        /// <summary>O que se sabe de uma peça de chão (guardado por colisor): o tipo, se é o terreno e se é líquido.</summary>
        public struct Kind { public Surface Surface; public bool Terrain; public bool Liquid; }

        /// <summary>O chão achado debaixo de um ponto: o tipo da peça mais o ponto e a normal do raio.</summary>
        public struct Footing
        {
            /// <summary>Verdadeiro se o raio achou chão.</summary>
            public bool Hit;
            /// <summary>Tipo, terreno e líquido da peça.</summary>
            public Kind Kind;
            /// <summary>Onde o raio tocou e a normal da superfície nesse ponto.</summary>
            public Vector3 Point, Normal;
            /// <summary>A peça tocada (nula se não achou).</summary>
            public Collider Collider;
        }

        /// <summary>
        /// O chão debaixo de at, uma função só para o som do passo e para os rastros do pé: cor da peça (o terreno é o
        /// chão do lugar, place) e shader de água. cache guarda a conta por colisor.
        /// </summary>
        public static Footing Probe(Vector3 at, Surface place, Dictionary<int, Kind> cache)
        {
            var result = new Footing { Kind = new Kind { Surface = place }, Normal = Vector3.up, Point = at };
            if (!Physics.Raycast(at + Vector3.up * 0.3f, Vector3.down, out var hit, ProbeM, ~0, QueryTriggerInteraction.Ignore)) return result;
            result.Hit = true; result.Point = hit.point; result.Normal = hit.normal; result.Collider = hit.collider;
            var id = hit.collider.GetInstanceID();
            if (cache != null && cache.TryGetValue(id, out var known)) { result.Kind = known; return result; }
            var kind = new Kind { Surface = place };
            var r = hit.collider.GetComponent<Renderer>();
            if (r == null) r = hit.collider.GetComponentInParent<Renderer>();
            var mat = r != null ? r.sharedMaterial : null;
            if (mat != null && mat.shader != null)
            {
                var shader = mat.shader.name;
                if (shader.Contains("Water")) { kind.Surface = Surface.Water; kind.Liquid = true; }
                else if (shader.Contains("Terrain")) kind.Terrain = true;
                else if (mat.HasProperty("_Color")) kind.Surface = FromColor(mat.color, place);
            }
            if (cache != null) cache[id] = kind;
            result.Kind = kind;
            return result;
        }

        /// <summary>O chão padrão de cada som de lugar (o terreno do nível).</summary>
        public static Surface ForPlace(string ambience)
        {
            switch (ambience)
            {
                case "cave": case "volcano": case "mountain": return Surface.Stone;
                case "desert": case "mars": return Surface.Sand;
                case "ice": return Surface.Snow;
                case "space": return Surface.Metal;
                case "swamp": return Surface.Water;
                default: return Surface.Grass;
            }
        }

        /// <summary>
        /// Pela cor: verde é grama, marrom é madeira, bege claro é areia, quase branco é neve, cinza é pedra
        /// (cinza azulado e brilhante é metal). fallback quando a cor não diz nada.
        /// </summary>
        public static Surface FromColor(Color c, Surface fallback)
        {
            Color.RGBToHSV(c, out var h, out var s, out var v);
            float hue = h * 360f;
            if (s < 0.12f)
            {
                if (v > 0.88f) return Surface.Snow;
                return Surface.Stone;
            }
            if (hue >= 75f && hue <= 170f && s > 0.25f) return Surface.Grass;
            if (hue >= 15f && hue <= 50f)
            {
                if (v > 0.72f && s < 0.55f) return Surface.Sand;
                if (v < 0.7f && s > 0.3f) return Surface.Wood;
            }
            if (hue >= 190f && hue <= 240f && s < 0.3f && v > 0.5f) return Surface.Metal;
            if (hue >= 180f && hue <= 220f && s > 0.4f) return Surface.Water;
            return fallback;
        }
    }
}
