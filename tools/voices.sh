#!/bin/sh
# Gera as falas do Bipe com a voz em português do macOS.
set -e
out="$(dirname "$0")/../Assets/VrBento/Resources/Voice"
mkdir -p "$out"
speak() {
  say -v Luciana -r 165 -o "$out/tmp.aiff" "$2"
  afconvert -f WAVE -d LEI16@22050 -c 1 "$out/tmp.aiff" "$out/$1.wav"
  rm "$out/tmp.aiff"
}
speak intro_floresta "Oi! Eu sou o Bipe. Minha nave caiu, e eu perdi umas peças. Os bichos da floresta guardaram o motor. Siga os sons para encontrar cada um deles!"
speak intro_caverna "Muito bem! Agora falta a bateria. Ela está na caverna escura. Siga os sons dos bichinhos que brilham!"
speak intro_lago "Uau, a nave já tem motor e bateria! Agora vamos ao lago. A antena caiu na água, e os bichos do lago sabem onde ela está."
speak intro_montanha "Só faltam as asas da nave! Elas estão na montanha de neve. Está frio, mas os bichinhos vão ajudar."
speak lancamento "A nave está pronta! Segure firme. Três, dois, um... decolar! Vamos para o espaço!"
speak intro_lua "Estamos na Lua! Os alienzinhos perderam os cristais de energia. Siga os sons e ajude eles!"
speak intro_deserto "Agora o Planeta Vermelho. A nave precisa de combustível, e os bichos do deserto guardam as pedras de fogo."
speak intro_doces "Que lugar doce! Este é o Planeta dos Doces. Ache os doces mágicos para voltarmos para casa!"
speak fim "Voltamos para casa! Obrigado por ajudar o Bipe. Quer viver tudo de novo?"
speak achou "Você achou! Agora pegue a peça."
speak peca "Boa! Mais uma peça."
speak completo "Incrível! Você achou todas as peças. Você é um ótimo ajudante!"
