# Changes from the original / Mudanças em relação ao original

[English](#english) | [Português](#português)

## English

This compares the Unity port with the Java source it comes from: [Scrambled Net 5.0.4](https://github.com/SilentServices/Scrambled-Net), commit `9ebb0a6`. Later versions of the original app are not covered, because their source is not in that repository.

### Kept from the original

- The rules: a tree of cables grown from the server, tiles turned by quarter turns, and victory when every terminal is connected, even with tiles to spare.
- The five levels, with the same limits: Master and Insane wrap around the edges, and Insane hides tiles with three or more cables.
- How clicks are counted: turning the same tile several times in a row is one click.
- Locking a tile with a 650 ms press, the pulses that run along the cables, the automatic solver, pause, and the three sound modes with the six original sounds.
- The keys: arrows, Enter, Z, N, X, M, Space and P.

### Added or changed

| Subject | Original | This port |
|---|---|---|
| Platforms | Android | Android, Windows, Linux (built, not yet tried on Linux) and web |
| Board size | Chosen by the app from five tables, according to the screen. The player cannot change it | Each level uses the table for the largest screens, and the player can choose any size from 4 x 4 up to what fits the screen, 40 x 40 at most |
| Records | Fewest clicks and shortest time for each level | The same two for each level **and board size**. 10 x 5 and 5 x 10 share a record |
| Daily challenge | None | Five new boards a day, one for each level, the same for everyone. They change at midnight UTC. Only the first result on each one counts, and one made without a connection can be replaced once by a result on the real board. The other games wait meanwhile. The game keeps the results of the last 30 days and counts the days in a row. An optional ranking, not online yet, shows the nickname, the country and the place of each player. It blocks offensive nicknames, lets the players report the others, and erases everything about who leaves. On Android, an optional reminder tells about the new boards, once a day at most |
| Game in progress | Kept only while Android keeps the state of the app | Saved on the device, and reopened paused after the app is closed |
| Rotating the screen | The board turns with the device | The same, plus a lock in the menu. On a computer the board follows the shape of the window |
| Solver | One turn every 0.8 s | The same, but faster on huge boards, so they take about a minute and a half |
| Mouse | None | The right button also locks a tile |
| Instructions | A long user's manual (*Help*) | One screen, *How to play*, with drawings made of the tiles. It shows only the controls that the device has |
| Keyboard | Arrows and the keys above | Also WASD, and Esc for the menu. The player can change every key, except Esc, in Menu > Keys. The number keys 0, 4, 6 and 9 were left out |
| Languages | English and Chinese (Simplified and Traditional), following the device | 40: English, Portuguese, Spanish, French, Italian, German, Dutch, Swedish, Danish, Norwegian, Finnish, Estonian, Latvian, Lithuanian, Polish, Czech, Slovak, Slovenian, Croatian, Serbian, Macedonian, Bulgarian, Hungarian, Romanian, Greek, Russian, Ukrainian, Turkish, Catalan, Galician, Afrikaans, Indonesian, Malay, Filipino, Vietnamese, Hindi, Japanese, Korean, and Simplified and Traditional Chinese. The first screen confirms the language, and the menu changes it |
| Images | Tiles of 64 x 64 pixels | 256 x 256, rendered from the original SVG files. Tile backgrounds and pulses were redrawn |
| Themes | One look | Ten, chosen the first time the game opens or later in the menu: the classic images, one made of text characters, and a modern drawing in eight sets of colors, among them two of high contrast, one in orange and blue for color blindness, and two that imitate old monitors. The player can also start from any of them, except the classic, and change the color of each of its 23 parts |
| Data in the cables | Pulses, and a flash at the terminal | The same, with small sparks along the way. The option of the menu turns everything off |
| Logo | An icon and a background picture | A logo drawn for this port, with tiles and a cable, and another icon |
| Opening | None | The XUTI logo is a scrambled network that four turns connect. See the README about this logo |
| Menus | Android menus | Menus that fill the screen or window on every device, and stay clear of the front camera on phones |

### Not ported

- The full user's manual (*Help*). Two of its hints are in *How to play*.
- The original Chinese texts. The Chinese of this version was written again.
- The date of each record.

### For developers

- The rules are in `Assets/ScrambledNet/Core`, plain C# that does not use Unity. The original keeps rules, drawing and input together in `BoardView.java` and `Cell.java`.
- `Assets/ScrambledNet/Tests` has the automated tests. The original repository has none for the game.
- The same seed, level and board size always give the same board.
- The images of the modern themes are white, and the `SpriteRenderer` paints them. A new theme is only a list of colors: an asset of the type `Theme` in `Assets/ScrambledNet/View/Themes`, added to the list of `GameScreens`, and its name in the text table.
- `Assets/ScrambledNet/DevConsole` is a scene where the rules can be tried as text.

## Português

Esta é a comparação do port para Unity com o código Java de onde ele vem: [Scrambled Net 5.0.4](https://github.com/SilentServices/Scrambled-Net), commit `9ebb0a6`. As versões seguintes do app original ficam de fora, porque o código delas não está naquele repositório.

### Mantido do original

- As regras: uma árvore de cabos que cresce a partir do servidor, peças que giram em quartos de volta e vitória quando todos os terminais estão ligados, mesmo que sobrem peças.
- Os cinco níveis, com os mesmos limites: Mestre e Insano ligam as bordas opostas, e o Insano esconde as peças com três ou mais cabos.
- A contagem de cliques: girar a mesma peça várias vezes seguidas vale um clique.
- Travar uma peça segurando por 650 ms, os pulsos que correm pelos cabos, o resolvedor automático, a pausa e os três modos de som, com os seis sons originais.
- As teclas: setas, Enter, Z, N, X, M, Espaço e P.

### Acrescentado ou alterado

| Assunto | Original | Este port |
|---|---|---|
| Plataformas | Android | Android, Windows, Linux (gerada, ainda não experimentada em um Linux) e web |
| Tamanho do tabuleiro | Escolhido pelo app entre cinco tabelas, conforme a tela. O jogador não pode mudar | Cada nível usa a tabela das telas maiores, e o jogador pode escolher de 4 x 4 até o que couber na tela, no máximo 40 x 40 |
| Recordes | Menos cliques e menor tempo de cada nível | Os mesmos dois para cada nível **e tamanho de tabuleiro**. 10 x 5 e 5 x 10 dividem o mesmo recorde |
| Desafio do dia | Não havia | Cinco tabuleiros novos por dia, um em cada nível, iguais para todos. Eles mudam à meia-noite UTC. Só o primeiro resultado em cada um vale, e um feito sem conexão pode dar lugar, uma vez, a um resultado no tabuleiro oficial. As outras partidas esperam enquanto isso. O jogo guarda os resultados dos últimos 30 dias e conta os dias seguidos. Um ranking opcional, ainda fora do ar, mostra o apelido, o país e a posição de cada jogador. Ele barra apelidos ofensivos, permite denunciar os outros e apaga tudo de quem sai. No Android, um aviso opcional conta que há tabuleiros novos, no máximo uma vez por dia |
| Partida em andamento | Guardada só enquanto o Android mantém o estado do app | Salva no aparelho e reaberta em pausa depois de fechar o app |
| Girar a tela | O tabuleiro gira com o aparelho | Igual, com uma trava no menu. No computador, o tabuleiro acompanha a forma da janela |
| Resolvedor | Um giro a cada 0,8 s | Igual, porém mais rápido em tabuleiros enormes, que levam cerca de um minuto e meio |
| Mouse | Não havia | O botão direito também trava uma peça |
| Instruções | Um manual longo (*Help*) | Uma tela, *Como jogar*, com desenhos feitos das peças. Ela mostra só os controles que o aparelho tem |
| Teclado | Setas e as teclas acima | Também WASD, e Esc para o menu. O jogador pode trocar todas as teclas, menos Esc, em Menu > Teclas. As teclas 0, 4, 6 e 9 ficaram de fora |
| Idiomas | Inglês e chinês (simplificado e tradicional), conforme o aparelho | 40: inglês, português, espanhol, francês, italiano, alemão, holandês, sueco, dinamarquês, norueguês, finlandês, estoniano, letão, lituano, polonês, tcheco, eslovaco, esloveno, croata, sérvio, macedônio, búlgaro, húngaro, romeno, grego, russo, ucraniano, turco, catalão, galego, africâner, indonésio, malaio, filipino, vietnamita, hindi, japonês, coreano e chinês simplificado e tradicional. A primeira tela confirma o idioma, e o menu o troca |
| Imagens | Peças de 64 x 64 pixels | 256 x 256, geradas dos SVGs originais. Fundos das peças e pulsos foram redesenhados |
| Temas | Um visual só | Dez, escolhidos na primeira abertura ou depois, no menu: as imagens clássicas, um feito de caracteres de texto e um desenho moderno em oito jogos de cores, entre eles dois de alto contraste, um em laranja e azul para daltonismo e dois que imitam monitores antigos. O jogador também pode partir de qualquer um deles, menos o clássico, e mudar a cor de cada uma das 23 partes |
| Dados nos cabos | Pulsos e um clarão no terminal | O mesmo, com pequenas faíscas pelo caminho. A opção do menu desliga tudo |
| Logotipo | Um ícone e uma imagem de fundo | Um logotipo desenhado para este port, com peças e um cabo, e outro ícone |
| Abertura | Nenhuma | O logotipo da XUTI é uma rede embaralhada que quatro giros conectam. Veja no README o aviso sobre esse logotipo |
| Menus | Menus do Android | Menus que ocupam a tela ou a janela toda em qualquer aparelho e, no celular, ficam longe da câmera frontal |

### Não trazido

- O manual completo do usuário (*Help*). Duas das dicas dele estão em *Como jogar*.
- Os textos originais em chinês. O chinês desta versão foi escrito de novo.
- A data de cada recorde.

### Para desenvolvedores

- As regras ficam em `Assets/ScrambledNet/Core`, em C# puro, sem usar a Unity. O original mantém regras, desenho e entrada juntos em `BoardView.java` e `Cell.java`.
- `Assets/ScrambledNet/Tests` tem os testes automáticos. O repositório original não tem testes do jogo.
- A mesma semente, com o mesmo nível e tamanho, dá sempre o mesmo tabuleiro.
- As imagens dos temas modernos são brancas, e o `SpriteRenderer` as pinta. Um tema novo é só uma lista de cores: um asset do tipo `Theme` em `Assets/ScrambledNet/View/Themes`, incluído na lista do `GameScreens`, e o nome dele na tabela de textos.
- `Assets/ScrambledNet/DevConsole` é uma cena para experimentar as regras em modo texto.
