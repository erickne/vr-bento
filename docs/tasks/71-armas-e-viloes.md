# Cartão 71: ligar armas, movimentos e danças aos vilões

Os cartões 61 e 66 (vilões com vida, `Mechanics/Villains`), 62 (armas de brinquedo, `Mechanics/Tools`, `ToyTargets`/`ToyStatus`/`IToyTarget`) e 65 (movimentos e danças, `Core/Player`) foram feitos em paralelo e hoje se falam pouco. Leia os quatro cartões em `docs/tasks/`, as seções deles em `docs/level-design.md` e `docs/guia-de-criacao.md`, e o código.

## O que fazer
1. `Baddie` (e os vilões antigos `Villain`, `Thief`) implementam `IToyTarget`: cada arma tem efeito próprio e coerente com a vida. Bumerangue tira 1 de vida (no último ponto só atordoa: a captura continua sendo por bolha ou pisão); raio de gelo congela sem tirar vida e o bloco serve de degrau; tinta cega e faz vagar; soprador empurra (inclusive para fora de plataforma, voltando atordoado ao lugar de origem) e desfaz o vento do `blower`; ímã arranca escudo/casco/peça roubada (`knight`, `crab`, `thief`, `gull` e outros que tenham algo para arrancar) e, em quem não tem, só atordoa.
2. Forte e fraco por tipo de vilão, usando o visual/tipo (tabela única, fácil de ler e de ajustar, com padrão 1): por exemplo gelo forte contra os de lava e fraco contra os de gelo; soprador forte contra voadores e leves, fraco contra grandes; tinta forte contra os que miram e atiram; ímã forte contra os de metal e com escudo. Chefes: armas nunca pulam fase nem tiram mais de 1 de vida por janela de fraqueza; fora da janela só o efeito visual fraco.
3. Movimentos do cartão 65: a rasteira (`ActionMove.Kind == "slide"`) derruba e atordoa vilões pequenos por perto e não faz nada aos grandes; o mergulho e a barrigada forte contam como pisão quando acertam por cima (confira o que já vale).
4. Danças: vilões comuns num raio curto param e olham (distraídos) enquanto a criança dança, e voltam ao normal quando ela para, com um teto de tempo para não virar invencibilidade; chefes ignoram.
5. O vilão que rouba a arma por alguns segundos (ficou de fora do cartão 66): tipo novo `pickpocket`, com aviso claro, que tira o item da mão por uns 6 s (o cinto volta para a bolha) e devolve ao ser atingido ou ao fim do tempo; nunca tira a bolha.
6. Sombra do disco voador de pilotar (`ridesaucer`): hoje é um disco preto chapado; deixe suave e translúcida como a sombra do robô.

## Limites
Só `Mechanics/Villains`, `Mechanics/Tools`, `Mechanics/Night/` (disco), testes e documentação. Não mude a aparência dos vilões (outro agente vai trocar a animação deles depois), nem fases, nem `Core/Player`, nem o HUD. Confira o registro antes de criar o nome novo.

## Como terminar
Regra do dono: **não rode `tools/test.sh`**; só `tools/check.sh` (precisa dar CHECK OK). Escreva os testes PlayMode de cada item (eles rodam na consolidação) com cuidado redobrado, já que não serão executados agora. Documentação nas mesmas seções. Commit final `feat(viloes): armas, rasteira e danças ligadas aos vilões`. Sem push. Relatório curto: o que ficou pronto, a tabela de forte e fraco, e o que não foi conferido (diga que os testes foram escritos e compilados, não rodados).
