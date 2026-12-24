# Validação do relatório do Gemini

Data: 2026-12-24. Relatório: `engenharia-software-scrambled-net.md` (cópia sem alterações).
Comparado com o código de https://github.com/SilentServices/Scrambled-Net, commit `9ebb0a6` (13/11/2014, app 5.0.4), e com a página da Aptoide. A página do soft112 respondeu erro 429 e não foi lida.

## Correto

- Licença GPL-2.0, autoria (Ian Cameron Smith, depois Silent Services) e Android 2.2 como mínimo.
- Máscara de 4 bits por célula: cima 8, direita 4, baixo 2, esquerda 1. A fórmula de rotação horária confere.
- Busca em largura a partir do servidor para saber quem está conectado (`BoardView.updateConnections`).
- Cinco níveis de dificuldade; bitmap de apoio no desenho.
- Temas de outono, Halloween e Natal e a data da v5.2 (13/01/2017) constam na Aptoide.

## Errado

| O relatório diz | O código faz |
|---|---|
| O tabuleiro é uma Árvore Geradora Mínima | Não há pesos nem MST. A árvore cresce ao acaso a partir do servidor (`createNet`, `addRandomDir`) |
| Solução sempre única | Não é garantida. Reproduzi o gerador e contei as soluções completas: mais de uma em 8 de 300 (6x7), 21 de 200 (8x11) e 10 de 60 (6x8 com bordas ligadas) |
| Vitória exige que não haja cabos voltados para bordas inválidas | Basta todo terminal estar conectado (`isSolved`). Podem sobrar peças, e o jogo informa quantas |
| Verifica a vitória a cada clique | A conexão é recalculada no clique, mas a vitória só é testada quando a rotação termina |
| *HermitAndroid* é um usuário que fez o commit inicial | É uma pasta: a biblioteca Android do autor original. Os commits são de SilentServices e c0rnholio |
| O estado é gravado em disco instantaneamente | Usa `onSaveInstanceState` do Android. Só recordes e preferências são gravados pelo próprio jogo |

## O que o relatório não menciona

- Master e Insane ligam as bordas opostas do tabuleiro. No Insane, peças com 3 ou 4 conexões ficam invisíveis.
- O tamanho do tabuleiro depende do nível e da tela (de 6x4 a 17x10).
- Toque longo (650 ms) trava a peça. Girar a mesma peça várias vezes seguidas conta como um clique.
- "Solve it!" resolve sozinho; usar isso anula o recorde.
- Pelo menos 85% das células devem ser usadas; o gerador tenta até 10 vezes.

## Não confirmado

- Versões 5.2.6, 5.3 e 5.4, preço de US$ 2,49 e tamanho da versão Premium (a fonte seria o soft112 e o andro.io).

## Consequências para o port

- O repositório é a base 5.0.4. Temas e menu por deslize não estão nele e teriam de ser refeitos.
- Decidido em 2026-12-24: este port adota a mesma licença do original (GPL-2.0) e credita os autores (ver `README.md`). Ao distribuir o jogo, é preciso oferecer o código-fonte. Ainda em aberto: a compatibilidade da GPL com o motor fechado da Unity, a resolver antes de publicar.
