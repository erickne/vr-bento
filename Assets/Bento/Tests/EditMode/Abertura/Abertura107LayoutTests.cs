using Bento.App;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Cartão 107: as telas fora do jogo usam a largura toda, de 4:3 a 21:9. Contas de layout, sem cena.</summary>
    public sealed class Abertura107LayoutTests
    {
        private const float Height = MenuKit.ReferenceHeightPx;

        [Test]
        public void Album_mais_colunas_em_tela_larga()
        {
            AlbumScreen.ColumnsFor(16, 1440f - 112f, 800f, out var narrowScale);
            var wide = AlbumScreen.ColumnsFor(16, 2340f - 112f, 800f, out var wideScale);
            var narrow = AlbumScreen.ColumnsFor(16, 1440f - 112f, 800f, out _);
            Assert.GreaterOrEqual(wide, narrow);
            Assert.GreaterOrEqual(wideScale, narrowScale);
        }

        [Test]
        public void Album_grade_cabe_na_area()
        {
            foreach (var width in new[] { 1440f, 1920f, 2340f })
            {
                var availW = width - 2f * MenuKit.MarginPx;
                var columns = AlbumScreen.ColumnsFor(16, availW, 800f, out var scale);
                var rows = (16 + columns - 1) / columns;
                Assert.LessOrEqual((columns * 260f + (columns - 1) * 36f) * scale, availW + 0.5f);
                Assert.LessOrEqual((rows * 260f + (rows - 1) * 36f) * scale, 800f + 0.5f);
            }
        }

        [Test]
        public void Guarda_roupa_colunas_crescem_com_a_largura_e_ficam_entre_3_e_6()
        {
            var a = WardrobeScreen.ColumnsFor(1440f);
            var b = WardrobeScreen.ColumnsFor(2340f);
            Assert.AreEqual(3, a);
            Assert.GreaterOrEqual(b, a);
            Assert.LessOrEqual(b, 6);
        }

        [Test]
        public void Tamanho_do_canvas_tem_altura_fixa_e_largura_do_aparelho()
        {
            var size = MenuKit.CanvasSize();
            Assert.AreEqual(Height, size.y);
            Assert.GreaterOrEqual(size.x, Height);
        }

        [Test]
        public void Alvos_de_toque_do_conjunto_tem_pelo_menos_88_px()
        {
            Assert.GreaterOrEqual(MenuKit.OrbPx, MenuKit.TouchMinPx);
            Assert.GreaterOrEqual(MenuKit.OrbBigPx, MenuKit.TouchMinPx);
        }
    }
}
