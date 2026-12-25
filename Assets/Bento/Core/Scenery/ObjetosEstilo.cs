using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Jeito de cada bioma nos objetos com volume (cartão 98): a parede (basalto, arenito, gelo, nuvem), o chão de
    /// andar (ondas de areia, manchas úmidas) e o material de cenário. Tudo sai do ThemeDef, sem citar tema pelo nome.
    /// </summary>
    public static class ObjetosEstilo
    {
        private static readonly int BaseId = Shader.PropertyToID("_ObBase"), AId = Shader.PropertyToID("_ObA"), BId = Shader.PropertyToID("_ObB");
        private static readonly int TintId = Shader.PropertyToID("_ObTint"), SizeId = Shader.PropertyToID("_ObSize");
        private static readonly int GroundId = Shader.PropertyToID("_ObGround");
        private static readonly int EmitId = Shader.PropertyToID("_Emit"), NoFogId = Shader.PropertyToID("_NoFog");
        private static readonly Color IceDeep = new Color(0.20f, 0.46f, 0.88f);     // fundo de cada bloco de gelo
        private static readonly Color CloudShade = new Color(0.80f, 0.82f, 1.00f);  // sombra entre os gomos da nuvem

        private static readonly Dictionary<(Mesh, int), Mesh> Marked = new Dictionary<(Mesh, int), Mesh>();
        private static readonly HashSet<string> Styled = new HashSet<string>();

        /// <summary>Qual desenho de parede o tema pede.</summary>
        public enum Wall { None, Moss, Sandstone, Ice, Wet, Basalt, Cloud, Roots, Granite }

        /// <summary>O desenho de parede do tema, pelo que o ThemeDef diz dele.</summary>
        public static Wall WallOf(string themeName)
        {
            var def = ThemeRegistry.Get((themeName ?? "").ToLowerInvariant());
            if (def.Border.Puffy) return Wall.Cloud;
            if (def.Ground.Veins > 0f && def.Border.Vein.HasValue) return Wall.Basalt;
            if (def.Ground.Gloss > 0f) return Wall.Ice;
            if (Palette.For(themeName).Underground) return Wall.Wet;
            if (def.Border.Mesa) return Wall.Sandstone;
            if (def.Border.Trees) return Wall.Roots;
            if (def.Border.Cap.HasValue) return Wall.Granite;
            Color.RGBToHSV(def.Look.Top, out var h, out var s, out _);
            return h > 0.18f && h < 0.45f && s > 0.3f ? Wall.Moss : Wall.None;
        }

        /// <summary>Põe no material do paredão e no do chão do tema os números do bioma (uma vez por tema).</summary>
        public static void Theme(string themeName)
        {
            var key = (themeName ?? "").ToLowerInvariant();
            var rock = TerrenoRock.Material(key);
            var ground = Art.Ground(key);
            // O material pode ter sido refeito (troca de cena nos testes): sem a marca, pinta de novo.
            if (Styled.Contains(key) && rock.GetVector(BaseId).w > 0.5f && ground.GetVector(GroundId).sqrMagnitude > 0f) return;
            Styled.Add(key);
            var def = ThemeRegistry.Get(key);
            var wall = WallOf(key);
            // base = rachadura, camadas, relevo; a = basalto, arenito, gelo, molhado; b = nuvem, raízes, granito, musgo.
            Vector4 @base = new Vector4(1f, 0.6f, 0.8f, 0f), a = Vector4.zero, b = Vector4.zero, size = new Vector4(2.6f, 1.9f, 0.9f, 1f);
            var tint = Color.white;
            // chão = tom largo, ondas de areia, brilho de neve, manchas úmidas.
            var floor = new Vector4(1f, 0f, 0f, 0f);
            switch (wall)
            {
                case Wall.Cloud:
                    @base = new Vector4(0f, 0f, 0f, 1f); b.x = 1f; size = new Vector4(1.7f, 1.25f, 0.9f, 0f);   // w = 0: sem textura de pedra
                    tint = Color.Lerp(def.Look.Side, CloudShade, 0.55f); floor = new Vector4(0.6f, 0f, 0f, 0f);
                    break;
                case Wall.Basalt:
                    @base = new Vector4(0.35f, 0.12f, 0.9f, 1f); a.x = 1f; size.z = 0.95f; floor = new Vector4(1f, 0f, 0f, 0.35f);
                    break;
                case Wall.Ice:
                    // Menos rachadura e menos camada que antes: o gelo estava agitado demais.
                    @base = new Vector4(0.06f, 0.05f, 0.10f, 1f); a.z = 1f; size = new Vector4(2.8f, 2.0f, 0.9f, 0.22f);
                    tint = IceDeep; floor = new Vector4(0.55f, 0f, 1f, 0f);
                    break;
                case Wall.Wet:
                    @base = new Vector4(0.18f, 0.25f, 0.55f, 1f); a.w = 1f; size.w = 0.5f;   // quase sem rachadura: as camadas finas são do shader floor = new Vector4(0.8f, 0f, 0f, 1f);
                    break;
                case Wall.Sandstone:
                    @base = new Vector4(0.3f, 0.2f, 0.7f, 1f); a.y = 1f; tint = def.Border.Band; floor = new Vector4(0.8f, 1f, 0f, 0f);
                    break;
                case Wall.Roots:
                    @base = new Vector4(0.10f, 0.25f, 0.28f, 1f); b.y = 1f; size.w = 0.35f; b.w = 0.5f; tint = def.Border.Trunk * 1.5f; floor = new Vector4(1f, 0f, 0f, 0.8f);
                    break;
                case Wall.Granite:
                    @base = new Vector4(0.28f, 0.18f, 1.0f, 1f); b.z = 1f; size = new Vector4(3.4f, 2.4f, 0.9f, 0.8f); floor = new Vector4(0.55f, 0f, 1f, 0f);
                    break;
                case Wall.Moss:
                    @base = new Vector4(0.9f, 0.8f, 0.9f, 1f); b.w = 1f;
                    break;
            }
            rock.SetVector(BaseId, @base); rock.SetVector(AId, a); rock.SetVector(BId, b); rock.SetVector(SizeId, size);
            tint.a = 1f;
            rock.SetColor(TintId, tint);
            ground.SetVector(GroundId, floor);
        }

        /// <summary>Verdadeiro se o material é do estilo e ganha a cor de cenário (não brilha sozinho, entra na névoa).</summary>
        public static bool Paints(Material source) =>
            source != null && source.shader != null && source.shader.name == "Bento/Toy"
            && source.GetFloat(EmitId) < 0.5f && source.GetFloat(NoFogId) < 0.5f;

        /// <summary>Canal de UV da marca de cenário (o quarto: TEXCOORD3 no shader).</summary>
        public const int MarkChannel = 3;

        /// <summary>
        /// Cópia da malha marcada como cenário (quarto UV, x = 1) nos vértices das sub-malhas de submeshMask. O shader
        /// lê a marca; o material fica o mesmo (nenhum material novo). Em cache; devolve source se não dá para ler.
        /// </summary>
        public static Mesh Scenery(Mesh source, int submeshMask)
        {
            if (source == null || !source.isReadable || submeshMask == 0) return source;
            if (Marked.TryGetValue((source, submeshMask), out var made) && made != null) return made;
            made = Object.Instantiate(source);
            made.name = "cenario_" + source.name;
            made.hideFlags = HideFlags.HideAndDontSave;
            var marks = Marks(made);
            for (var sub = 0; sub < made.subMeshCount && sub < 31; sub++)
            {
                if ((submeshMask & (1 << sub)) == 0) continue;
                foreach (var index in made.GetTriangles(sub)) { var m = marks[index]; m.x = 1f; marks[index] = m; }
            }
            made.SetUVs(MarkChannel, marks);
            Marked[(source, submeshMask)] = made;
            return made;
        }

        /// <summary>Marca como cenário, no lugar, uma malha feita por este cartão (copa, pedra redonda).</summary>
        public static void Mark(Mesh mesh)
        {
            var marks = Marks(mesh);
            for (var i = 0; i < marks.Count; i++) { var m = marks[i]; m.x = 1f; marks[i] = m; }
            mesh.SetUVs(MarkChannel, marks);
        }

        // A marca que a malha já tem (y, z, w são do movimento, ver Vida), ou zeros.
        private static List<Vector4> Marks(Mesh mesh)
        {
            var marks = new List<Vector4>();
            mesh.GetUVs(MarkChannel, marks);
            if (marks.Count == mesh.vertexCount) return marks;
            marks.Clear();
            for (var i = 0; i < mesh.vertexCount; i++) marks.Add(Vector4.zero);
            return marks;
        }
    }
}
