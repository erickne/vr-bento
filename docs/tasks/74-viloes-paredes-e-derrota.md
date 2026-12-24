# Cartão 74: vilões respeitam paredes, e dá para vencer cada um

O dono jogou a versão de 24/12 e relatou: (a) não conseguiu vencer o caranguejo (`crab`, `Mechanics/Villains/Types/Crab.cs`: tem casco); (b) o caranguejo atravessou a parede do farol e entrou sem passar pela porta.

## O que fazer
1. Movimento: todo vilão que anda (`Baddie` e tipos, `Villain`, `Thief`, chefes) deve respeitar paredes, portas, degraus e bordas: não atravessa colisor sólido, não entra em construção pela parede, não sobe degrau alto, não sai do chão. Ache como eles se movem hoje (provavelmente por posição direta, sem checar colisão) e corrija na base, uma vez, para todos: varredura de cápsula ou raio antes de cada passo, deslizar ao longo da parede, desistir e voltar quando o caminho fecha. Voadores respeitam paredes e teto. Empurrões (soprador, pisão) também não atravessam parede.
2. Derrota: para cada tipo de vilão e cada chefe, conferir com teste que dá para vencer com o que a criança tem na fase onde ele aparece primeiro (bolha, pisão, e as armas quando o tipo exige), que a vida desce a cada golpe válido, que os pontos de vida aparecem, e que existe um sinal claro, sem texto, de como vencer quando o jeito não é óbvio (casco, escudo, janela de fraqueza): por exemplo o lado fraco piscando, o casco abrindo de tempos em tempos, ou a seta/ícone do golpe certo. Comece pelo caranguejo: descubra por que uma criança de 6 anos não consegue (lado do casco, janela curta, vida alta com dificuldade no máximo?) e deixe justo: no máximo 3 golpes, com abertura frequente e bem visível.
3. Dificuldade mais alta (3 estrelas) deixa os vilões 20% mais rápidos: confira que nenhum tipo fica impossível nesse modo.

## Limites
Só `Mechanics/Villains` (regras e movimento), testes e documentação. Outro agente está trocando a aparência dos vilões (`BaddieLook*`) para o sistema de animação novo: não mexa no visual além do sinal de fraqueza, e faça esse sinal por um ponto único que sobreviva à troca do visual. Outro agente revisa a colisão das construções (cartão 73): não mexa em `Mechanics/Castle`.

## Como terminar
`tools/check.sh` a cada mudança. Aqui pode rodar o Unity, só com os seus testes (filtro), uma rodada por vez (trava em /private/tmp/bento-unity.lock, espere a vez; nunca pare um Unity que não é seu). Commits em etapas. Sem push. Relatório: a causa do caranguejo, a lista dos tipos e como se vence cada um, quantos atravessavam parede, o que foi corrigido, e a saída real da última rodada dos seus testes.
