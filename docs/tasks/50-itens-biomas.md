# Cartão 50: itens de guarda-roupa dos cinco biomas novos

## Arquivos (só estes)

- `Assets/Bento/Core/Cosmetics/Cosmetic.cs`, `Core/Cosmetics/CosmeticCatalog.cs`, `Assets/Bento/App/WardrobeScreen.cs`, testes em `Tests/EditMode/Wardrobe/` e `Tests/PlayMode/Wardrobe/` (ajuste os que contam 4 mundos ou 24 itens).

## O que faz

As fases dos biomas novos escondem um item por fase (peça `secret` com `item=<id>`). Esses ids ainda não existem no catálogo, então o presente aparece vazio. Crie os 15 itens, 3 por mundo, com estes ids exatos:

- `deserto` (mundo novo `CosmeticWorld.Desert = "deserto"`): `deserto_turbante` (cabeça), `deserto_capa` (costas, capa cor de areia), `deserto_sandalias` (pés)
- `vulcao`: `vulcao_capacete` (cabeça, capacete de bombeiro com viseira), `vulcao_botas` (pés, botas vermelhas com sola grossa), `vulcao_coroa` (cabeça, coroa de chamas)
- `gelo`: `gelo_gorro` (cabeça, gorro com pompom azul), `gelo_patins` (pés, patins de gelo), `gelo_cachecol` (costas, cachecol comprido que balança)
- `pantano`: `pantano_chapeu` (cabeça, chapéu de sapo com dois olhos), `pantano_capa` (costas, capa de folha), `pantano_botas` (pés, galochas amarelas)
- `nuvens`: `nuvens_aureola` (cabeça), `nuvens_asas` (costas, asinhas brancas), `nuvens_arcoiris` (rastro colorido)

- Desenhe cada um por código como os atuais (leia os 24 que existem e siga o mesmo jeito, tamanho e pontos de encaixe). Reaproveite um desenho existente só quando mudar cor e detalhe o bastante para parecer outro item.
- `CosmeticWorld.All` passa a ter 9 mundos; os 4 antigos continuam com 6 itens, os 5 novos têm 3.
- `WardrobeScreen`: leia inteira. Ela mostra contadores por mundo e a grade de itens achados e pendentes. Com 9 mundos e 39 itens tudo tem de caber e continuar tocável num iPad (4:3) sem texto: se não couber, pagine por mundo com setas grandes. Cada mundo novo precisa de ícone e cor próprios nos contadores (veja as funções que hoje escolhem ícone e cor por mundo; use ícones que já existem em `Icons`).
- Testes: os 15 ids existem, cada um no mundo e no encaixe certos; cada mundo novo tem 3 itens; a tela mostra os 9 mundos; vestir um item novo funciona.

## Como conferir o visual

`tools/shot.sh floresta-1 /private/tmp/claude-501/s/229449644801/scratchpad/50` deixa na pasta um `floresta-1.ppm.wardrobe.ppm` (a tela do guarda-roupa; converta com `magick <arquivo> saida.png` para olhar). Ele espera a vez se outro Unity estiver rodando. Para ver os itens vestidos, monte num teste temporário um robô com cada item e capture, ou descreva no relatório o que não conseguiu ver. Fotografe antes e depois.

Regras: leia `CLAUDE.md`. Não edite `GameApp.cs`. `tools/check.sh` a cada passo, `tools/test.sh` no fim, commit no seu ramo com os `.meta`, sem push. Relatório curto: o que mudou, as últimas linhas do teste, o que viu nas fotos (inclusive o que não ficou bom) e o que não conferiu.
