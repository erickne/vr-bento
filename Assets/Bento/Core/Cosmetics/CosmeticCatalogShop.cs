using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Uma coisa à venda na lojinha: o item de personalização e o preço (porcas e/ou engrenagens).</summary>
    public sealed class ShopGood
    {
        /// <summary>O item que a criança ganha (mesmo sistema do guarda-roupa).</summary>
        public readonly Cosmetic Item;
        /// <summary>Preço em porcas (a moeda comum). Zero se só custa engrenagens.</summary>
        public readonly int Nuts;
        /// <summary>Preço em engrenagens (a moeda rara). Zero se só custa porcas.</summary>
        public readonly int Gears;

        public ShopGood(Cosmetic item, int nuts, int gears) { Item = item; Nuts = nuts; Gears = gears; }

        /// <summary>Id do item.</summary>
        public string Id => Item.Id;
        /// <summary>Slot do item (aba da lojinha).</summary>
        public string Slot => Item.Slot;
    }

    /// <summary>
    /// A lojinha da tela inicial (cartão 116): uma só tabela de preços, só com moedas do jogo (porcas comuns, engrenagens raras).
    /// Os itens são novos e não são os escondidos nas fases; desenhados por código com os mesmos moldes e materiais dos outros.
    /// </summary>
    public static partial class CosmeticCatalog
    {
        /// <summary>O "mundo" dos itens da lojinha (não entra nos contadores do guarda-roupa).</summary>
        public const string ShopWorld = "loja";
        /// <summary>Contador do inventário que marca a dica da lojinha como vista (como as outras dicas tip:).</summary>
        public const string ShopTipKind = "tip:shop";
        /// <summary>Chave do inventário das porcas e das engrenagens.</summary>
        public const string NutKind = "nut", GearKind = "gear";

        private static readonly Color ShRose = new Color(1f, 0.55f, 0.72f);
        private static readonly Color ShRed = new Color(0.9f, 0.22f, 0.28f);
        private static readonly Color ShGold = new Color(1f, 0.8f, 0.22f);
        private static readonly Color ShPlum = new Color(0.45f, 0.22f, 0.7f);
        private static readonly Color ShMint = new Color(0.45f, 0.9f, 0.7f);
        private static readonly Color ShNavy = new Color(0.12f, 0.16f, 0.4f);
        private static readonly Color ShGreen = new Color(0.3f, 0.75f, 0.4f);
        private static readonly Color ShBrown = new Color(0.52f, 0.3f, 0.15f);
        private static readonly Color ShMagenta = new Color(0.95f, 0.25f, 0.75f);
        private static readonly Color ShSky = new Color(0.4f, 0.8f, 1f);

        private static List<ShopGood> _shopGoods;
        private static List<Cosmetic> _shopCosmetics;

        /// <summary>Tudo que a lojinha vende, em ordem fixa (por aba, do mais barato ao mais caro).</summary>
        public static IReadOnlyList<ShopGood> ShopGoods => _shopGoods ?? Shop();

        /// <summary>Só os itens da lojinha (para o guarda-roupa e o título acharem).</summary>
        public static IReadOnlyList<Cosmetic> ShopItems { get { if (_shopCosmetics == null) Shop(); return _shopCosmetics; } }

        /// <summary>O produto com esse id, ou null.</summary>
        public static ShopGood FindGood(string id)
        {
            if (id == null) return null;
            foreach (var g in ShopGoods) if (g.Id == id) return g;
            return null;
        }

        /// <summary>Os produtos de uma aba (slot), do mais barato ao mais caro.</summary>
        public static List<ShopGood> GoodsForSlot(string slot) => new List<ShopGood>(ShopGoods).FindAll(g => g.Slot == slot);

        private static ShopGood G(string id, string slot, int nuts, int gears, System.Action<Transform> build, Color main = default, Color accent = default) =>
            new ShopGood(new Cosmetic(id, slot, ShopWorld, build, main, accent), nuts, gears);

        // Montada na primeira vez que alguém pergunta: assim não depende da ordem em que as cores estáticas dos outros arquivos nascem.
        private static List<ShopGood> Shop()
        {
            if (_shopGoods != null) return _shopGoods;
            var h = CosmeticSlot.Head; var b = CosmeticSlot.Back; var f = CosmeticSlot.Feet; var o = CosmeticSlot.Body; var t = CosmeticSlot.Trail;
            var goods = new List<ShopGood>
            {
                // cabeça: chapéus, óculos e enfeites de antena (barato primeiro)
                G("loja_boina", h, 20, 0, Beret),
                G("loja_laco", h, 30, 0, BowTop),
                G("loja_orelhas", h, 45, 0, BunnyEars),
                G("loja_antena_bola", h, 50, 0, BallAntenna),
                G("loja_antena_flor", h, 60, 0, FlowerAntenna),
                G("loja_oculos_sol", h, 100, 0, Sunglasses),
                G("loja_cartola", h, 120, 0, TopHat),
                G("loja_oculos_coracao", h, 140, 0, HeartGlasses),
                G("loja_viseira", h, 220, 0, NeonVisor),
                G("loja_coroa", h, 280, 3, GoldCrown),
                G("loja_mago", h, 0, 8, WizardHat),
                // costas
                G("loja_mochila", b, 45, 0, SchoolPack),
                G("loja_cauda", b, 100, 0, DinoSpikes),
                G("loja_capa", b, 160, 0, StarCape),
                G("loja_asas_fada", b, 240, 0, FairyWings),
                G("loja_jato", b, 0, 14, RainbowJet),
                // pés
                G("loja_tenis", f, 25, 0, Sneakers),
                G("loja_pantufa", f, 60, 0, BunnySlippers),
                G("loja_cowboy", f, 130, 0, CowboyBoots),
                G("loja_botas_foguete", f, 100, 5, RocketBoots),
                // cor do macacão
                G("loja_rosa", o, 30, 0, null, ShRose, Cream),
                G("loja_roxo", o, 60, 0, null, ShPlum, new Color(1f, 0.9f, 0.3f)),
                G("loja_tigre", o, 200, 0, null, new Color(1f, 0.58f, 0.15f), Black),
                G("loja_ouro", o, 0, 12, null, ShGold, new Color(1f, 0.97f, 0.85f)),
                G("loja_galaxia", o, 150, 4, null, ShNavy, ShMagenta),
                // rastros
                G("loja_trilha_estrelas", t, 100, 0, ShStarTrail),
                G("loja_trilha_coracoes", t, 110, 0, ShHeartTrail),
                G("loja_trilha_confete", t, 180, 0, ConfettiTrail),
                G("loja_trilha_ouro", t, 0, 15, CoinTrail),
            };
            _shopCosmetics = new List<Cosmetic>(goods.Count);
            foreach (var g in goods) _shopCosmetics.Add(g.Item);
            _shopGoods = goods;
            return goods;
        }

        // Peça que brilha sozinha (visor, lâmpada): material emissivo do brinquedo.
        private static GameObject ShGlow(Transform t, Mesh mesh, float x, float y, float z, Color c, float rx = 0f, float ry = 0f, float rz = 0f)
        {
            var go = S(t, mesh, x, y, z, c, rx, ry, rz);
            go.GetComponent<MeshRenderer>().sharedMaterial = ToyLook.Paint(c, ToyLook.Finish.Emissive);
            return go;
        }

        // Coração pequeno de bolas macias (duas bolas e uma ponta): x,y,z é o meio dele, size o tamanho em metros.
        private static void MiniHeart(Transform t, float x, float y, float z, float size, Color c)
        {
            Ball(t, size * 0.32f, x - size * 0.2f, y + size * 0.12f, z, c);
            Ball(t, size * 0.32f, x + size * 0.2f, y + size * 0.12f, z, c);
            S(t, RoundMesh.SoftBox(new Vector3(size * 0.5f, size * 0.5f, size * 0.4f), size * 0.1f), x, y - size * 0.1f, z, c, 0, 0, 45f);
        }

        // ---- cabeça (encaixe no centro da cabeça, raio 0,24) ----
        private static void Beret(Transform b)
        {
            // Boina francesa: disco macio caído de lado e um cabinho no topo.
            S(b, RoundMesh.Dome(0.27f, 0.12f), 0.01f, 0.11f, 0, ShRed);
            var cap = S(b, Disc(0.31f, 0.05f), 0.03f, 0.2f, -0.01f, ShRed, 0, 0, 7f);
            cap.transform.localScale = new Vector3(1f, 1f, 0.95f);
            S(b, RoundMesh.Torus(0.255f, 0.02f, 14, 6), 0, 0.11f, 0, Black);
            Ball(b, 0.03f, 0.02f, 0.27f, 0, Black);
        }

        private static void BowTop(Transform b)
        {
            // Laço grande em cima da cabeça: duas voltas, nó e duas pontas; pintinhas brancas.
            for (var s = -1; s <= 1; s += 2)
            {
                var loop = S(b, RoundMesh.Capsule(0.075f, 0.26f), s * 0.03f, 0.29f, 0, ShRose, 0, 0, -s * 62f);
                Vida.Mark(loop, Vida.Kind.Breathe, 0.04f, 1.3f);
                Ball(b, 0.026f, s * 0.15f, 0.355f, 0.07f, White);
                S(b, RoundMesh.Capsule(0.04f, 0.14f), s * 0.03f, 0.27f, 0, ShRose, 0, 0, s * 12f);
            }
            Ball(b, 0.06f, 0, 0.3f, 0, ShMagenta);
            S(b, RoundMesh.Torus(0.24f, 0.018f, 14, 6), 0, 0.12f, 0, ShMagenta);
        }

        private static void BunnyEars(Transform b)
        {
            // Tiara com duas orelhas compridas que balançam, com o dentro rosa.
            S(b, RoundMesh.Torus(0.235f, 0.03f, 14, 6), 0, 0.15f, 0, White);
            for (var s = -1; s <= 1; s += 2)
            {
                var ear = S(b, RoundMesh.Capsule(0.06f, 0.42f), s * 0.1f, 0.22f, -0.02f, White, 0, 0, -s * 9f);
                Vida.Mark(ear, Vida.Kind.Wobble, 0.05f, 1.4f);
                S(b, RoundMesh.Capsule(0.032f, 0.3f), s * 0.1f - s * 0.012f, 0.26f, 0.025f, ShRose, 0, 0, -s * 9f);
            }
        }

        private static void BallAntenna(Transform b)
        {
            // Bolinha vermelha na ponta de uma haste fina que treme, com a base prateada.
            S(b, RoundMesh.Torus(0.08f, 0.026f, 12, 6), 0, 0.24f, 0, Metal);
            var stem = S(b, RoundMesh.Capsule(0.014f, 0.2f), 0, 0.24f, 0, Metal);
            Vida.Mark(stem, Vida.Kind.Wobble, 0.03f, 1.8f);
            var tip = Ball(b, 0.065f, 0, 0.5f, 0, ShRed);
            Vida.Mark(tip, Vida.Kind.SpinBob, 0.02f, 1.8f);
            Ball(b, 0.018f, -0.02f, 0.52f, 0.05f, White);
        }

        private static void FlowerAntenna(Transform b)
        {
            // Flor de seis pétalas rosa na ponta de uma haste verde com uma folha.
            var stem = S(b, RoundMesh.Capsule(0.015f, 0.26f), 0, 0.24f, 0, ShGreen);
            Vida.Mark(stem, Vida.Kind.Wobble, 0.04f, 1.5f);
            S(b, RoundMesh.Capsule(0.03f, 0.1f), 0.05f, 0.33f, 0, ShGreen, 0, 0, -55f);
            for (var i = 0; i < 6; i++)
            {
                var a = i * Mathf.PI / 3f;
                var petal = Ball(b, 0.045f, Mathf.Cos(a) * 0.075f, 0.53f + Mathf.Sin(a) * 0.075f, 0, ShRose);
                Vida.Mark(petal, Vida.Kind.Breathe, 0.1f, 1.2f + i * 0.1f);
            }
            Ball(b, 0.05f, 0, 0.53f, 0.02f, Yellow);
        }

        private static void Sunglasses(Transform b)
        {
            // Óculos escuros redondinhos de aro dourado, com um brilho branco em cada lente.
            S(b, RoundMesh.Torus(0.25f, 0.022f, 14, 6), 0, 0.05f, 0, Black);
            for (var s = -1; s <= 1; s += 2)
            {
                S(b, RoundMesh.Dome(0.085f, 0.04f), s * 0.108f, 0.05f, 0.232f, Black, 90f);
                S(b, RoundMesh.Torus(0.088f, 0.015f, 14, 6), s * 0.108f, 0.05f, 0.236f, ShGold, 90f);
                Ball(b, 0.016f, s * 0.108f - 0.03f, 0.08f, 0.285f, White);
            }
            S(b, RoundMesh.SoftBox(new Vector3(0.05f, 0.02f, 0.02f), 0.008f), 0, 0.06f, 0.246f, ShGold);
        }

        private static void TopHat(Transform b)
        {
            // Cartola preta com fita roxa e uma fivela dourada; a aba é um disco macio.
            S(b, Disc(0.33f, 0.02f), 0, 0.19f, 0, Black);
            S(b, RoundMesh.Lathe(new[]
            {
                new Vector2(0f, 0f), new Vector2(0.2f, 0f), new Vector2(0.2f, 0.3f), new Vector2(0.18f, 0.325f), new Vector2(0f, 0.325f),
            }), 0, 0.2f, 0, Black);
            S(b, RoundMesh.Torus(0.205f, 0.03f, 16, 6), 0, 0.26f, 0, ShPlum);
            S(b, RoundMesh.SoftBox(new Vector3(0.07f, 0.07f, 0.03f), 0.015f), 0, 0.26f, 0.21f, ShGold);
        }

        private static void HeartGlasses(Transform b)
        {
            // Óculos de coração rosa com lentes claras e uma tira em volta da cabeça.
            S(b, RoundMesh.Torus(0.25f, 0.022f, 14, 6), 0, 0.06f, 0, ShMagenta);
            for (var s = -1; s <= 1; s += 2) MiniHeart(b, s * 0.115f, 0.06f, 0.245f, 0.16f, ShRose);
            for (var s = -1; s <= 1; s += 2) MiniHeart(b, s * 0.115f, 0.06f, 0.262f, 0.09f, Ice);
            S(b, RoundMesh.SoftBox(new Vector3(0.05f, 0.02f, 0.02f), 0.008f), 0, 0.09f, 0.25f, ShMagenta);
        }

        private static void NeonVisor(Transform b)
        {
            // Visor de herói: faixa escura em volta da cabeça e uma tela de neon azul que brilha, com luzinhas nas pontas.
            S(b, RoundMesh.Torus(0.255f, 0.04f, 16, 6), 0, 0.05f, 0, Black);
            ShGlow(b, RoundMesh.SoftBox(new Vector3(0.38f, 0.1f, 0.05f), 0.04f), 0, 0.05f, 0.235f, ShSky);
            S(b, RoundMesh.SoftBox(new Vector3(0.44f, 0.14f, 0.03f), 0.05f), 0, 0.05f, 0.222f, Black);
            for (var s = -1; s <= 1; s += 2) ShGlow(b, RoundMesh.Capsule(0.025f, 0.05f), s * 0.25f, 0.03f, 0.07f, ShMagenta);
        }

        private static void GoldCrown(Transform b)
        {
            // Coroa de ouro com cinco pontas macias, uma bolinha na ponta de cada e uma joia vermelha na frente.
            S(b, RoundMesh.Torus(0.205f, 0.04f, 18, 6), 0, 0.2f, 0, ShGold);
            var gems = new[] { ShRed, ShSky, ShMint, ShMagenta, ShSky };
            for (var i = 0; i < 5; i++)
            {
                var a = i * Mathf.PI * 2f / 5f + Mathf.PI / 2f;
                var x = Mathf.Cos(a) * 0.2f; var z = Mathf.Sin(a) * 0.2f;
                S(b, RoundMesh.Capsule(0.04f, 0.18f), x, 0.2f, z, ShGold);
                Ball(b, 0.035f, x, 0.4f, z, gems[i]);
            }
            Ball(b, 0.04f, 0, 0.2f, 0.215f, ShRed);
        }

        private static void WizardHat(Transform b)
        {
            // Chapéu de mago roxo e alto com aba larga, fita dourada e três estrelinhas amarelas que giram em volta.
            S(b, Disc(0.38f, 0.02f), 0, 0.18f, 0, ShPlum);
            S(b, RoundMesh.Lathe(new[]
            {
                new Vector2(0f, 0f), new Vector2(0.25f, 0f), new Vector2(0.2f, 0.12f), new Vector2(0.12f, 0.3f), new Vector2(0.06f, 0.5f), new Vector2(0f, 0.6f),
            }), 0, 0.19f, 0, ShPlum);
            S(b, RoundMesh.Torus(0.24f, 0.028f, 16, 6), 0, 0.23f, 0, ShGold);
            for (var i = 0; i < 3; i++)
            {
                var a = i * Mathf.PI * 2f / 3f;
                var star = Ball(b, 0.03f, Mathf.Cos(a) * 0.17f, 0.45f + i * 0.08f, Mathf.Sin(a) * 0.17f, Yellow);
                Vida.Mark(star, Vida.Kind.SpinBob, 0.03f, 1.3f + i * 0.4f);
            }
        }

        // ---- costas (encaixe atrás do boneco) ----
        private static void SchoolPack(Transform b)
        {
            // Mochila verde com bolso amarelo, zíper e alça de mão.
            S(b, RoundMesh.SoftBox(new Vector3(0.32f, 0.38f, 0.15f), 0.06f), 0, -0.02f, -0.2f, ShGreen);
            S(b, RoundMesh.SoftBox(new Vector3(0.24f, 0.14f, 0.05f), 0.03f), 0, -0.1f, -0.29f, Yellow);
            S(b, RoundMesh.Capsule(0.012f, 0.22f), 0, 0.05f, -0.285f, ShBrown, 0, 0, 90f);
            S(b, RoundMesh.Torus(0.05f, 0.012f, 12, 6), 0, 0.2f, -0.2f, ShBrown, 90f);
            Ball(b, 0.022f, 0, -0.05f, -0.295f, Metal);
        }

        private static void DinoSpikes(Transform b)
        {
            // Fileira de espinhos de dinossauro pelas costas, do maior ao menor, com pontas laranja.
            for (var i = 0; i < 5; i++)
            {
                var k = i / 4f;
                var spike = S(b, RoundMesh.Dome(0.075f - k * 0.02f, 0.2f - k * 0.07f), 0, 0.14f - i * 0.1f, -0.2f - k * 0.02f, ShGreen, -90f);
                Ball(b, 0.022f, 0, 0.14f - i * 0.1f, -0.2f - (0.2f - k * 0.07f) - k * 0.02f, Orange);
                Vida.Mark(spike, Vida.Kind.Breathe, 0.04f, 1.1f + i * 0.2f);
            }
        }

        private static void StarCape(Transform b)
        {
            // Capa azul-escura com gola e uma estrela dourada de quatro pontas nas costas.
            S(b, RoundMesh.SoftBox(new Vector3(0.5f, 0.74f, 0.04f), 0.02f), 0, -0.1f, -0.17f, ShNavy, -6f);
            S(b, RoundMesh.Torus(0.14f, 0.045f, 14, 6), 0, 0.25f, -0.06f, ShRed, 90f);
            S(b, RoundMesh.SoftBox(new Vector3(0.24f, 0.07f, 0.03f), 0.03f), 0, -0.05f, -0.2f, Yellow, 0, 0, 0f);
            S(b, RoundMesh.SoftBox(new Vector3(0.07f, 0.24f, 0.03f), 0.03f), 0, -0.05f, -0.2f, Yellow);
            Ball(b, 0.035f, 0, -0.05f, -0.215f, ShGold);
            S(b, RoundMesh.SoftBox(new Vector3(0.5f, 0.05f, 0.05f), 0.02f), 0, -0.45f, -0.215f, ShRed, -6f);
        }

        private static void FairyWings(Transform b)
        {
            // Asas de fada de brilho azul e rosa que batem devagar, com faíscas que sobem e descem.
            for (var s = -1; s <= 1; s += 2)
            {
                var upper = S(b, Disc(0.22f, 0.012f), s * 0.26f, 0.15f, -0.21f, ShSky, 90f, 0, s * 22f);
                upper.transform.localScale = new Vector3(1.2f, 1f, 1f);
                Vida.Mark(upper, Vida.Kind.Breathe, 0.08f, 1.8f);
                var lower = S(b, Disc(0.15f, 0.012f), s * 0.2f, -0.13f, -0.21f, ShRose, 90f, 0, -s * 22f);
                Vida.Mark(lower, Vida.Kind.Breathe, 0.08f, 1.8f);
                var spark = Ball(b, 0.025f, s * 0.38f, 0.28f - s * 0.03f, -0.22f, White);
                Vida.Mark(spark, Vida.Kind.SpinBob, 0.05f, 1.6f + s * 0.3f);
            }
            S(b, RoundMesh.Capsule(0.03f, 0.3f), 0, -0.14f, -0.2f, Cream);
        }

        private static void RainbowJet(Transform b)
        {
            // Mochila a jato de dois tanques prateados com faixas coloridas e chamas de arco-íris que soltam bolinhas.
            var bands = new[] { ShRed, Orange, Yellow, ShSky };
            for (var s = -1; s <= 1; s += 2)
            {
                S(b, RoundMesh.Capsule(0.075f, 0.36f), s * 0.1f, -0.2f, -0.22f, Metal);
                for (var i = 0; i < 3; i++) S(b, RoundMesh.Torus(0.078f, 0.014f, 14, 6), s * 0.1f, -0.1f + i * 0.08f, -0.22f, bands[i]);
                Ball(b, 0.07f, s * 0.1f, 0.17f, -0.22f, Metal);
                for (var i = 0; i < 4; i++)
                {
                    var flame = Ball(b, 0.06f - i * 0.009f, s * 0.1f, -0.27f - i * 0.1f, -0.22f, bands[i]);
                    Vida.Mark(flame, Vida.Kind.SpinBob, 0.04f, 2f + i * 0.4f);
                }
            }
            S(b, RoundMesh.SoftBox(new Vector3(0.2f, 0.05f, 0.05f), 0.02f), 0, 0.02f, -0.22f, Metal);
        }

        // ---- pés (encaixe no chão entre os pés; cada pé fica em x = ±0,1) ----
        private static void Sneakers(Transform b)
        {
            // Tênis vermelho de bico branco, sola branca, cadarço amarelo e uma estrela no lado.
            for (var s = -1; s <= 1; s += 2)
            {
                S(b, RoundMesh.SoftBox(new Vector3(0.2f, 0.035f, 0.35f), 0.015f), s * 0.1f, 0.018f, 0.04f, White);
                S(b, RoundMesh.SoftBox(new Vector3(0.185f, 0.12f, 0.32f), 0.055f), s * 0.1f, 0.09f, 0.04f, ShRed);
                S(b, RoundMesh.SoftBox(new Vector3(0.17f, 0.09f, 0.1f), 0.04f), s * 0.1f, 0.075f, 0.17f, White);
                S(b, RoundMesh.Capsule(0.085f, 0.2f), s * 0.1f, 0.06f, -0.05f, ShRed);
                S(b, RoundMesh.Torus(0.085f, 0.022f, 12, 6), s * 0.1f, 0.24f, -0.05f, White);
                for (var i = 0; i < 3; i++) S(b, RoundMesh.SoftBox(new Vector3(0.1f, 0.014f, 0.016f), 0.006f), s * 0.1f, 0.158f, 0.02f + i * 0.045f, Yellow);
            }
        }

        private static void BunnySlippers(Transform b)
        {
            // Pantufas fofas de coelhinho: pé rosa macio, nariz e duas orelhas que balançam em cada uma.
            for (var s = -1; s <= 1; s += 2)
            {
                S(b, RoundMesh.SoftBox(new Vector3(0.21f, 0.13f, 0.36f), 0.065f), s * 0.1f, 0.08f, 0.04f, ShRose);
                S(b, RoundMesh.Capsule(0.085f, 0.18f), s * 0.1f, 0.04f, -0.06f, ShRose);
                Ball(b, 0.03f, s * 0.1f, 0.1f, 0.225f, ShMagenta);
                for (var e = -1; e <= 1; e += 2)
                {
                    var ear = S(b, RoundMesh.Capsule(0.032f, 0.2f), s * 0.1f + e * 0.045f, 0.12f, 0.1f, White, 0, 0, -e * 12f);
                    Vida.Mark(ear, Vida.Kind.Wobble, 0.03f, 1.5f + e * 0.2f);
                }
            }
        }

        private static void CowboyBoots(Transform b)
        {
            // Botas de vaqueiro marrons de cano alto, bico fino, salto e uma espora prateada em forma de estrela.
            for (var s = -1; s <= 1; s += 2)
            {
                S(b, RoundMesh.SoftBox(new Vector3(0.19f, 0.03f, 0.35f), 0.012f), s * 0.1f, 0.016f, 0.04f, Black);
                S(b, RoundMesh.SoftBox(new Vector3(0.18f, 0.13f, 0.34f), 0.06f), s * 0.1f, 0.09f, 0.045f, ShBrown);
                S(b, RoundMesh.Capsule(0.088f, 0.3f), s * 0.1f, 0.06f, -0.04f, ShBrown);
                S(b, RoundMesh.Torus(0.09f, 0.022f, 12, 6), s * 0.1f, 0.35f, -0.04f, ShGold);
                S(b, RoundMesh.SoftBox(new Vector3(0.08f, 0.1f, 0.025f), 0.01f), s * 0.1f, 0.22f, 0.047f, Tan, 0, 0, 0f);
                Ball(b, 0.03f, s * 0.1f, 0.08f, -0.14f, Metal);
            }
        }

        private static void RocketBoots(Transform b)
        {
            // Botas de foguete prateadas com bico vermelho, listras e uma chama alaranjada que pulsa embaixo.
            for (var s = -1; s <= 1; s += 2)
            {
                S(b, RoundMesh.SoftBox(new Vector3(0.19f, 0.13f, 0.32f), 0.06f), s * 0.1f, 0.09f, 0.04f, Metal);
                S(b, RoundMesh.Capsule(0.088f, 0.26f), s * 0.1f, 0.06f, -0.04f, Metal);
                S(b, RoundMesh.Torus(0.09f, 0.02f, 12, 6), s * 0.1f, 0.3f, -0.04f, ShRed);
                S(b, RoundMesh.Torus(0.09f, 0.016f, 12, 6), s * 0.1f, 0.2f, -0.04f, ShSky);
                S(b, RoundMesh.Dome(0.06f, 0.1f), s * 0.1f, 0.075f, 0.2f, ShRed, 90f);
                var flame = Ball(b, 0.055f, s * 0.1f, -0.03f, -0.12f, Orange);
                Vida.Mark(flame, Vida.Kind.Breathe, 0.25f, 3f + s * 0.4f);
                Ball(b, 0.03f, s * 0.1f, -0.03f, -0.12f, Yellow);
            }
        }

        // ---- rastros (atrás dos pés) ----
        private static void ShStarTrail(Transform b)
        {
            // Estrelinhas de ouro que piscam, uma atrás da outra, cada vez menores.
            for (var i = 0; i < 6; i++)
            {
                var k = i / 6f;
                var x = i % 2 == 0 ? -0.1f : 0.1f;
                var r = 0.06f - k * 0.03f;
                var star = S(b, RoundMesh.SoftBox(new Vector3(r * 2.6f, r * 0.9f, r * 0.9f), r * 0.3f), x, 0.12f + k * 0.3f, -0.3f - k * 0.6f, ShGold);
                S(b, RoundMesh.SoftBox(new Vector3(r * 0.9f, r * 2.6f, r * 0.9f), r * 0.3f), x, 0.12f + k * 0.3f, -0.3f - k * 0.6f, ShGold);
                Ball(b, r * 0.6f, x, 0.12f + k * 0.3f, -0.3f - k * 0.6f - r * 0.5f, White);
                Vida.Mark(star, Vida.Kind.SpinBob, 0.03f, 1.5f + i * 0.3f);
            }
        }

        private static void ShHeartTrail(Transform b)
        {
            // Corações rosa e vermelhos que sobem atrás dos pés, do maior ao menor.
            for (var i = 0; i < 5; i++)
            {
                var k = i / 5f;
                MiniHeart(b, i % 2 == 0 ? -0.1f : 0.1f, 0.14f + k * 0.34f, -0.3f - k * 0.6f, 0.17f - k * 0.07f, i % 2 == 0 ? ShRose : ShRed);
            }
        }

        private static void ConfettiTrail(Transform b)
        {
            // Confete de todas as cores, folhinhas pequenas que giram atrás dos pés.
            var colors = new[] { ShRed, Yellow, ShSky, ShMint, ShMagenta, Orange, ShSky, Yellow };
            for (var i = 0; i < colors.Length; i++)
            {
                var k = i / (float)colors.Length;
                var x = Mathf.Sin(i * 2.1f) * 0.14f;
                var piece = S(b, RoundMesh.SoftBox(new Vector3(0.07f, 0.012f, 0.045f), 0.005f), x, 0.1f + k * 0.4f, -0.28f - k * 0.7f, colors[i], i * 40f, i * 70f, i * 25f);
                Vida.Mark(piece, Vida.Kind.SpinBob, 0.035f, 1.2f + i * 0.25f);
            }
        }

        private static void CoinTrail(Transform b)
        {
            // Moedas de ouro em pé, brilhando, uma depois da outra.
            for (var i = 0; i < 5; i++)
            {
                var k = i / 5f;
                var side = i % 2 == 0 ? -0.1f : 0.1f;
                var r = 0.09f - k * 0.03f;
                var coin = S(b, Disc(r, 0.012f), side, 0.16f + k * 0.3f, -0.3f - k * 0.65f, ShGold, 90f);
                S(b, RoundMesh.Torus(r * 0.62f, 0.008f, 14, 5), side, 0.16f + k * 0.3f, -0.3f - k * 0.65f - 0.014f, new Color(0.85f, 0.58f, 0.1f), 90f);
                Vida.Mark(coin, Vida.Kind.SpinBob, 0.03f, 1.3f + i * 0.3f);
            }
        }
    }
}
