using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Enfeite da casinha (cartão 98, grupo 1): telhas, cumeeira, fumaça, cantos roliços, vigas, moldura e folhas
    /// da porta, janelas e a placa pendurada. É só desenho: nada aqui tem colisor, e tudo fica rente ao que já é
    /// firme (parede, laje do telhado) ou acima da cabeça do robô. A House esconde o grupo enquanto a parede ou o
    /// telhado dele está transparente.
    /// </summary>
    internal static class HouseTrim
    {
        private const float HeadM = 1.2f;            // m, altura do robô: braço e placa ficam acima disto
        private const int ShingleRows = 6;           // fileiras de telha por água
        private const float ShingleGapM = 0.01f;     // m da laje até a telha, para as duas não brigarem no desenho
        private const float RidgeM = 0.28f;          // m de largura da cumeeira
        private const float CapOverM = 0.08f;        // m que o chapéu da chaminé passa de cada lado
        private const float PostRadiusM = 0.19f;     // m do canto roliço (a parede tem 0,25: passa 6 cm para fora)
        private const int PostSides = 8;
        private const float BeamM = 0.2f;            // m de altura da viga no alto da parede
        private const float ProudM = 0.05f;          // m que viga e moldura saem da parede, de cada lado
        private const float JambM = 0.14f;           // m de largura do batente
        private const float LeafM = 0.07f;           // m de grossura da folha da porta, aberta e encostada na parede
        private const float LeafMinM = 0.3f;         // m: parede mais curta que isto ao lado da porta fica sem folha
        private const float WindowM = 0.8f;          // m do vidro (quadrado)
        private const float WindowMinWallM = 2f;     // m: parede mais curta fica sem janela
        private const float SignArmM = 0.8f;         // m que o braço da placa sai da parede
        private const float SignDropM = 0.48f;       // m do braço até a ponta de baixo da placa
        private const float SignMaxArmM = 2.7f;      // m do chão até o braço, no máximo
        private const float SignSwingDeg = 6f;       // graus de balanço da placa
        private const float SignSwingHz = 0.4f;
        private const float SmokeScale = 1.7f;       // tamanho da fumaça (1 = chaminé de enfeite; esta é de casa de verdade)
        private const float SmokeStrength = 0.8f;    // nuvens por segundo, relativo ao padrão do kit
        private const float SmokeAlpha = 0.8f;       // opacidade: clara e cheia, para aparecer contra o paredão cinza
        private const float FlueM = 0.42f;           // m de lado da boca de fogão na parede
        private const float FlueOutM = 0.3f;         // m que ela sai da parede
        private const float FlagWaveM = 0.06f;       // m de onda na ponta da bandeira da tenda

        private static readonly Color Wood = new Color(0.45f, 0.3f, 0.18f);
        private static readonly Color Pane = new Color(0.99f, 0.86f, 0.45f);
        private static readonly Color Leaf = new Color(0.3f, 0.52f, 0.68f);
        private static readonly Color Gold = new Color(0.98f, 0.8f, 0.25f);
        private static readonly Color RidgeRed = new Color(0.55f, 0.18f, 0.15f);
        private static readonly Color SmokeGrey = new Color(0.97f, 0.97f, 0.98f);
        private static readonly Color FlagRed = new Color(0.85f, 0.3f, 0.25f);

        /// <summary>
        /// Telhas por cima das duas lajes (mesmo beiral: não passa um dedo do que já é firme), cumeeira, chapéu da
        /// chaminé e a fumaça. half = meia largura com beiral, slabM = grossura da laje.
        /// </summary>
        internal static GameObject Roof(Transform roof, float half, float rise, float depth, float slabM, Color tile)
        {
            var group = StructureMechanics.Group(roof, "Enfeite", Vector3.zero);
            // A telha fica em cima da face de cima da laje: sobe meia grossura, medida na direção da água.
            var up = slabM * 0.5f * Mathf.Sqrt(half * half + rise * rise) / half + ShingleGapM;
            Art.Soft(DecorSoft.Shingles(half * 2f, rise, depth, ShingleRows, false), group, new Vector3(0f, up, 0f), tile);
            Art.Soft(RoundMesh.SoftBox(new Vector3(RidgeM, RidgeM * 0.45f, depth + 0.06f), 0.05f, 1), group, new Vector3(0f, rise + up, 0f), RidgeRed);
            return group.gameObject;
        }

        /// <summary>Chapéu e fumaça em cima da chaminé firme (top = meio do topo dela, no espaço do telhado).</summary>
        internal static void ChimneyTop(Transform roofTrim, Vector3 top, float chimneyM, Color stone)
        {
            var cap = chimneyM + 2f * CapOverM;
            Art.Soft(RoundMesh.SoftBox(new Vector3(cap, 0.1f, cap), 0.03f, 1), roofTrim, top + Vector3.up * 0.03f, stone);
            Fx.Smoke(roofTrim, top + Vector3.up * 0.12f, SmokeGrey, SmokeScale, SmokeStrength, SmokeAlpha);
        }

        /// <summary>
        /// Casa sem canto livre no telhado: em vez da chaminé firme, uma boca de fogão só de desenho na parede de
        /// trás, acima da cabeça do robô, com a fumaça saindo dela.
        /// </summary>
        internal static void Flue(Transform wallTrim, float w, float d, float wallHeight, string door, float wallT, Color stone)
        {
            var normal = door == "n" ? Vector3.back : door == "l" ? Vector3.left : door == "o" ? Vector3.right : Vector3.forward;
            var depth = Mathf.Abs(normal.z) > 0.5f ? d : w;
            var flue = StructureMechanics.Group(wallTrim, "Fogao", normal * (depth * 0.5f));
            flue.localRotation = Quaternion.LookRotation(normal);
            var y = Mathf.Max(wallHeight - BeamM - FlueM * 0.5f - 0.1f, HeadM + 0.3f + FlueM * 0.5f);
            Box(flue, new Vector3(FlueM, FlueM, FlueOutM), new Vector3(0f, y, FlueOutM * 0.5f), stone, 0.04f);
            Box(flue, new Vector3(FlueM + 0.12f, 0.08f, FlueOutM + 0.08f), new Vector3(0f, y + FlueM * 0.5f + 0.03f, FlueOutM * 0.5f), stone, 0.02f);
            Art.Merge(flue);
            Fx.Smoke(flue, new Vector3(0f, y + FlueM * 0.5f + 0.1f, FlueOutM + 0.15f), SmokeGrey, SmokeScale * 0.7f, SmokeStrength, SmokeAlpha);
        }

        /// <summary>Mastro com bandeira de pano na ponta da tenda.</summary>
        internal static GameObject Tent(Transform roof, float apexY)
        {
            var group = StructureMechanics.Group(roof, "Enfeite", Vector3.zero);
            Art.Soft(Post(0.04f, 1f), group, new Vector3(0f, apexY - 0.15f, 0f), Wood);
            var flag = Art.Soft(RoundMesh.Cloth(0.7f, 0.32f, 6, 2), group, new Vector3(0.03f, apexY + 0.64f, 0f), FlagRed);
            Vida.Mark(flag, Vida.Kind.Cloth, FlagWaveM);
            return group.gameObject;
        }

        /// <summary>
        /// Enfeite das quatro paredes num grupo só (uma malha por cor, fora a placa que balança). floorH = altura de
        /// um andar; wallT, doorW e doorH são as medidas da House.
        /// </summary>
        internal static GameObject Walls(Transform house, float w, float d, float wallHeight, float floorH, int floors, string door, bool tent,
            float wallT, float doorW, float doorH)
        {
            var group = StructureMechanics.Group(house, "Enfeite", Vector3.zero);
            var innerD = d - 2f * wallT;
            Side(group, new Vector3(0f, 0f, -d * 0.5f + wallT * 0.5f), Vector3.back, w, true, door == "s", wallHeight, floorH, floors, tent, wallT, doorW, doorH);
            Side(group, new Vector3(0f, 0f, d * 0.5f - wallT * 0.5f), Vector3.forward, w, true, door == "n", wallHeight, floorH, floors, tent, wallT, doorW, doorH);
            Side(group, new Vector3(w * 0.5f - wallT * 0.5f, 0f, 0f), Vector3.right, innerD, false, door == "l", wallHeight, floorH, floors, tent, wallT, doorW, doorH);
            Side(group, new Vector3(-w * 0.5f + wallT * 0.5f, 0f, 0f), Vector3.left, innerD, false, door == "o", wallHeight, floorH, floors, tent, wallT, doorW, doorH);
            Art.Merge(group);
            return group.gameObject;
        }

        // Um lado, no lugar da parede: x ao longo dela, z para fora (a face de fora fica em z = wallT / 2).
        // O lado +x é o da lanterna da House; a placa vai no outro.
        private const float BeamLiftM = 0.02f;

        private static void Side(Transform group, Vector3 center, Vector3 normal, float length, bool corners, bool hasDoor, float wallHeight,
            float floorH, int floors, bool tent, float wallT, float doorW, float doorH)
        {
            var side = StructureMechanics.Group(group, "Lado", center);
            side.localRotation = Quaternion.LookRotation(normal);
            var thick = wallT + 2f * ProudM;
            Box(side, new Vector3(length + 0.04f, BeamM, thick), new Vector3(0f, wallHeight - BeamM * 0.5f + BeamLiftM, 0f), Wood);   // cartão 114: viga 2 cm acima do topo da parede, para não brigar com ele
            if (corners)
                for (var s = -1; s <= 1; s += 2)
                    Art.Soft(Post(PostRadiusM, wallHeight + 0.03f), side, new Vector3(s * (length * 0.5f - wallT * 0.5f), 0f, 0f), Wood);
            if (hasDoor)
            {
                Door(side, length, wallHeight, tent, wallT, doorW, doorH, thick);
                // Com dois andares, a janela de cima fica sobre a porta.
                for (var floor = 1; floor < floors && !tent; floor++) Window(side, floor * floorH + Mathf.Min(1.6f, floorH * 0.55f), wallT);
                return;
            }
            if (tent || length < WindowMinWallM) return;
            for (var floor = 0; floor < floors; floor++) Window(side, floor * floorH + Mathf.Min(1.6f, floorH * 0.55f), wallT);
        }

        private static void Door(Transform side, float length, float wallHeight, bool tent, float wallT, float doorW, float doorH, float thick)
        {
            // Batentes do lado de fora do vão (a passagem continua com a largura toda) e a verga por cima.
            for (var s = -1; s <= 1; s += 2)
                Box(side, new Vector3(JambM, doorH, thick), new Vector3(s * (doorW + JambM) * 0.5f, doorH * 0.5f, 0f), Wood);
            Box(side, new Vector3(doorW + 2f * JambM, 0.2f, thick), new Vector3(0f, doorH + 0.1f, 0f), Wood);   // cartão 114: verga 4 cm mais alta: o topo dela caía na altura do topo da parede
            if (tent) return;
            // Porta de duas folhas, abertas e encostadas na parede por fora: 8 cm de desenho, nada no caminho.
            var leaf = Mathf.Min(doorW * 0.5f, (length - doorW) * 0.5f - JambM - 0.05f);
            var face = wallT * 0.5f;
            if (leaf >= LeafMinM)
                for (var s = -1; s <= 1; s += 2)
                {
                    var x = s * (doorW * 0.5f + JambM + leaf * 0.5f);
                    Box(side, new Vector3(leaf, doorH - 0.06f, LeafM), new Vector3(x, doorH * 0.5f, face + LeafM * 0.5f + 0.01f), Leaf, 0.03f);
                    Box(side, new Vector3(leaf - 0.12f, 0.07f, 0.03f), new Vector3(x, doorH * 0.78f, face + LeafM + 0.02f), Wood, 0.012f);
                    Box(side, new Vector3(leaf - 0.12f, 0.07f, 0.03f), new Vector3(x, doorH * 0.22f, face + LeafM + 0.02f), Wood, 0.012f);
                    Box(side, new Vector3(0.09f, 0.09f, 0.06f), new Vector3(x + s * (leaf * 0.5f - 0.12f), 1.05f, face + LeafM + 0.03f), Gold, 0.03f);
                }
            Sign(side, -Mathf.Min(doorW * 0.5f + JambM + 0.55f, length * 0.5f - 0.25f), wallHeight, face);
        }

        // Placa de loja: braço saindo da parede acima da cabeça e a tábua pendurada, que balança de lado.
        private static void Sign(Transform side, float x, float wallHeight, float face)
        {
            var arm = Mathf.Min(wallHeight - BeamM - 0.25f, SignMaxArmM);
            if (arm - SignDropM < HeadM + 0.2f) return;   // parede baixa demais: sem placa, para ninguém bater a cabeça
            Box(side, new Vector3(0.07f, 0.07f, SignArmM), new Vector3(x, arm, face + SignArmM * 0.5f), Wood, 0.02f);
            // "Live": a tábua balança sozinha, como as coisas vivas das construções (não segura ninguém).
            var hang = StructureMechanics.Group(side, "Live", new Vector3(x, arm - 0.035f, face + SignArmM * 0.58f));
            Box(hang, new Vector3(0.05f, SignDropM - 0.06f, 0.56f), new Vector3(0f, -(SignDropM + 0.02f) * 0.5f, 0f), Wood, 0.02f);
            for (var s = -1; s <= 1; s += 2)
            {
                Box(hang, new Vector3(0.025f, 0.22f, 0.22f), new Vector3(s * 0.03f, -(SignDropM + 0.02f) * 0.5f, 0f), Gold, 0.1f, 2);
                Box(hang, new Vector3(0.02f, 0.07f, 0.02f), new Vector3(0f, -0.02f, s * 0.2f), Wood, 0.005f);
            }
            Art.Merge(hang);
            var swing = hang.gameObject.AddComponent<SceneryMotion>();
            swing.Mode = SceneryMotion.Kind.Sway; swing.Amount = SignSwingDeg; swing.Speed = SignSwingHz; swing.Axis = Vector3.forward;
        }

        // Janela acesa: moldura, vidro que aparece dos dois lados da parede, cruz e peitoril.
        private static void Window(Transform side, float y, float wallT)
        {
            Box(side, new Vector3(WindowM + 0.2f, WindowM + 0.2f, wallT + 0.08f), new Vector3(0f, y, 0f), Wood);
            Box(side, new Vector3(WindowM, WindowM, wallT + 0.12f), new Vector3(0f, y, 0f), Pane, 0.02f);
            Box(side, new Vector3(0.06f, WindowM + 0.04f, wallT + 0.15f), new Vector3(0f, y, 0f), Wood, 0.01f);   // cartão 114: a cruz passa 2 cm das bordas do vidro
            Box(side, new Vector3(WindowM + 0.04f, 0.06f, wallT + 0.15f), new Vector3(0f, y, 0f), Wood, 0.01f);
            Box(side, new Vector3(WindowM + 0.36f, 0.08f, wallT + 0.28f), new Vector3(0f, y - WindowM * 0.5f - 0.14f, 0f), Wood, 0.03f);
        }

        private static void Box(Transform parent, Vector3 size, Vector3 at, Color color, float bevel = 0.03f, int steps = 1) =>
            Art.Soft(RoundMesh.SoftBox(size, bevel, steps), parent, at, color);

        // Poste roliço de poucos lados, pé em y = 0 e a cabeça um pouco mais fina.
        private static Mesh Post(float radius, float height) =>
            RoundMesh.Lathe(new[] { new Vector2(0f, 0f), new Vector2(radius, 0f), new Vector2(radius, 0f), new Vector2(radius, height - radius * 0.5f),
                new Vector2(radius * 0.7f, height), new Vector2(0f, height) }, PostSides);
    }
}
