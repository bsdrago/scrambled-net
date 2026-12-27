# Scrambled Net (Unity)

[English](#english) | [Português](#português)

## English

A Unity port of the puzzle game **Scrambled Net**, targeting Android, Windows, Linux and WebGL. The player rotates the tiles of a scrambled network until every terminal is connected to the server.

### Play

- **Browser, Windows and Linux:** [itch.io](https://xuti.itch.io/scrambled-net)
- **Android:** [Google Play](https://play.google.com/store/apps/details?id=net.xuti.scramblednet)
- **Windows, Linux and web files:** [GitHub Releases](https://github.com/bsdrago/scrambled-net/releases/latest)
- **MSX2 computers:** [Scrambled Net MSX](https://github.com/bsdrago/scrambled-net-msx), a separate project

Status: version 1.1 released. The rules of the game are done and tested, and the game can be played from start to victory with touch, mouse and keyboard, in 40 languages, with sounds, ten visual themes, and keys and a board size of your choice. The game in progress, the settings and the records of each level and board size are saved. The daily challenge gives everyone the same new boards, one for each level. The automatic solver can finish a board for you, and a *How to play* screen explains the rules. The menus fill the screen or window and, on phones, stay clear of the front camera. The Windows, web, Android and Linux versions have been tested (Linux on Ubuntu 26.04).

What is different from the original game: [CHANGES.md](CHANGES.md#english). What this code does with data: [PRIVACY.md](PRIVACY.md#english).

### Origin and credits

This project is a derivative work of:

- **Scrambled Net** for Android, in Java: https://github.com/SilentServices/Scrambled-Net (based on commit `9ebb0a6`, version 5.0.4)
  - © 2007-2010 Ian Cameron Smith
  - © 2014 Michael Mueller (Silent Services)
- The original is an implementation of the KDE game **KNetWalk**, by Andi Peredri, Thomas Nagy and Reinhold Kainhofer.

Unity port, in C#: © 2026 Bruno Drago. Work started on 24 December 2026.

The cable, computer and server images are rendered at a higher resolution from the original SVG files, kept in `ArtSource/svg`. The tile backgrounds and the pulses were redrawn in the same style by `ArtSource/make_art.py`. The modern themes and the logo are new drawings, made by `ArtSource/make_modern_art.py` and `ArtSource/make_ascii_art.py`. The scene `Assets/ScrambledNet/Showcase/Showcase.unity` shows all the themes side by side, without Play. The sounds are the original files. The Liberation Sans and Noto Sans fonts have their own license, the SIL Open Font License, kept beside them. The Noto Sans ones only hold the characters that the game uses, and are made by `ArtSource/make_fonts.py`. The names of the countries come from Unicode CLDR (Unicode License v3), through `ArtSource/make_countries.mjs`.

Languages: English, Portuguese, Spanish, French, Italian, German, Dutch, Swedish, Danish, Norwegian, Finnish, Estonian, Latvian, Lithuanian, Polish, Czech, Slovak, Slovenian, Croatian, Serbian, Macedonian, Bulgarian, Hungarian, Romanian, Greek, Russian, Ukrainian, Turkish, Catalan, Galician, Afrikaans, Indonesian, Malay, Filipino, Vietnamese, Hindi, Japanese, Korean, and Simplified and Traditional Chinese. Only the Portuguese texts were reviewed by a native speaker, so corrections are welcome: the texts are in `Assets/ScrambledNet/Localization`.

The game is made with the Unity engine, which is not open source.

**The XUTI.NET name and logo belong to their owners and are not covered by the license of this project.** If you build your own version of the game, please delete the opening scene, which shows the logo: remove the folder `Assets/ScrambledNet/Opening` and the script `ArtSource/make_opening_art.py`. Nothing else depends on them, and the game then starts at the board.

This port is unofficial and is not affiliated with the original authors.

### License

GNU General Public License, version 2, the same as the original. Full text in [LICENSE](LICENSE).

This program is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.

The license does not cover the Unity engine, its packages or the Unity template files, which are subject to Unity's own terms.

### How to open

Unity `7000.0.0b2`, with the Android, Linux and Web modules to build for those platforms (menu *Scrambled Net > Build*).

### Ranking server

`Server` holds a small .NET 10 program for the ranking of the daily challenge. It plays each game again with the same rules as the app (the files in `Assets/ScrambledNet/Core`), refuses the ones that are not possible, and writes the leaderboards. It works with a folder, for trying it, or with Cloud Firestore (`--firestore`):

```
dotnet test Server/ScrambledNet.Server.Tests
dotnet run --project Server/ScrambledNet.Server -- --folder Server/data
```

`Server/Firestore` has the access rules of the database, with tests that run in the local emulator (`npm install` and `npm test`, with Node 24 and Java 25). The app connects to it with its own small REST client, and only when `Assets/ScrambledNet/View/Resources/ranking.json` exists, with the `project` and the `key` of a Firebase project. That file is not in the repository: without it the game never uses the network, and the daily board comes from the date. `npm run test:server` runs the tests of the server there too; without the emulator, the ones that need it are skipped.

Nicknames with words from `Assets/ScrambledNet/View/BlockedWords.txt` do not appear in the ranking (that file has offensive words, because it exists to keep them out; corrections are welcome). The reports of the players become documents in `reviews`, and only a person decides: when that person changes `hide` to `true`, the next visit of the server hides the nicknames of that player. Who leaves the ranking has the games, the results, the reports and the login erased. Results, leaderboards and refused games are erased after 12 months.

## Português

Port para Unity do quebra-cabeça **Scrambled Net**, com Android, Windows, Linux e WebGL como plataformas-alvo. O jogador gira as peças de uma rede embaralhada até conectar todos os terminais ao servidor.

### Jogar

- **Navegador, Windows e Linux:** [itch.io](https://xuti.itch.io/scrambled-net)
- **Android:** [Google Play](https://play.google.com/store/apps/details?id=net.xuti.scramblednet)
- **Arquivos para Windows, Linux e web:** [Releases do GitHub](https://github.com/bsdrago/scrambled-net/releases/latest)
- **Computadores MSX2:** [Scrambled Net MSX](https://github.com/bsdrago/scrambled-net-msx), um projeto à parte

Situação: versão 1.1 lançada. As regras do jogo estão prontas e testadas, e já dá para jogar do início à vitória com toque, mouse e teclado, em 40 idiomas, com sons, dez temas visuais, e as teclas e o tamanho de tabuleiro que você escolher. A partida, as opções e os recordes de cada nível e tamanho ficam salvos. O desafio do dia traz os mesmos tabuleiros novos para todos, um em cada nível. O resolvedor automático termina um tabuleiro para você, e a tela *Como jogar* explica as regras. Os menus ocupam a tela ou a janela toda e, no celular, ficam longe da câmera frontal. As versões Windows, web, Android e Linux foram testadas (Linux no Ubuntu 26.04).

O que mudou em relação ao jogo original: [CHANGES.md](CHANGES.md#português). O que este código faz com os dados: [PRIVACY.md](PRIVACY.md#português).

### Origem e créditos

Este projeto é um trabalho derivado de:

- **Scrambled Net** para Android, em Java: https://github.com/SilentServices/Scrambled-Net (base: commit `9ebb0a6`, versão 5.0.4)
  - © 2007-2010 Ian Cameron Smith
  - © 2014 Michael Mueller (Silent Services)
- O original é uma implementação do jogo **KNetWalk**, do KDE, de Andi Peredri, Thomas Nagy e Reinhold Kainhofer.

Port para Unity, em C#: © 2026 Bruno Drago. Trabalho iniciado em 24/12/2026.

As imagens dos cabos, computadores e servidor são geradas em resolução maior a partir dos SVGs originais, guardados em `ArtSource/svg`. Os fundos das peças e os pulsos foram redesenhados no mesmo estilo por `ArtSource/make_art.py`. Os temas modernos e o logotipo são desenhos novos, feitos por `ArtSource/make_modern_art.py` e `ArtSource/make_ascii_art.py`. A cena `Assets/ScrambledNet/Showcase/Showcase.unity` mostra todos os temas lado a lado, sem Play. Os sons são os arquivos originais. As fontes Liberation Sans e Noto Sans têm licença própria, a SIL Open Font License, guardada ao lado delas. As Noto Sans só têm os caracteres que o jogo usa e são feitas por `ArtSource/make_fonts.py`. Os nomes dos países vêm do Unicode CLDR (licença Unicode v3), por meio de `ArtSource/make_countries.mjs`.

Idiomas: inglês, português, espanhol, francês, italiano, alemão, holandês, sueco, dinamarquês, norueguês, finlandês, estoniano, letão, lituano, polonês, tcheco, eslovaco, esloveno, croata, sérvio, macedônio, búlgaro, húngaro, romeno, grego, russo, ucraniano, turco, catalão, galego, africâner, indonésio, malaio, filipino, vietnamita, hindi, japonês, coreano e chinês simplificado e tradicional. Só os textos em português foram revisados por um falante nativo, então correções são bem-vindas: os textos ficam em `Assets/ScrambledNet/Localization`.

O jogo é feito com o motor Unity, que não é de código aberto.

**O nome e o logotipo XUTI.NET são propriedade de seus donos e não são cobertos pela licença deste projeto.** Se você gerar a sua própria versão do jogo, por favor apague a cena de abertura, que mostra o logotipo: remova a pasta `Assets/ScrambledNet/Opening` e o script `ArtSource/make_opening_art.py`. Nada mais depende deles, e o jogo passa a começar no tabuleiro.

Este port não é oficial e não tem ligação com os autores originais.

### Licença

GNU General Public License, versão 2, a mesma do original. Texto completo em [LICENSE](LICENSE).

O programa é distribuído na esperança de que seja útil, mas SEM NENHUMA GARANTIA, nem mesmo as garantias implícitas de COMERCIALIZAÇÃO ou de ADEQUAÇÃO A UM FIM ESPECÍFICO.

A licença não cobre o motor Unity, seus pacotes nem os arquivos do template da Unity, que seguem os termos da própria Unity.

### Como abrir

Unity `7000.0.0b2`, com os módulos Android, Linux e Web para gerar essas versões (menu *Scrambled Net > Build*).

### Servidor do ranking

`Server` tem um pequeno programa em .NET 10 para o ranking do desafio do dia. Ele joga cada partida de novo com as mesmas regras do aplicativo (os arquivos de `Assets/ScrambledNet/Core`), recusa as que não são possíveis e escreve os placares. Funciona com uma pasta, para experimentar, ou com o Cloud Firestore (`--firestore`):

```
dotnet test Server/ScrambledNet.Server.Tests
dotnet run --project Server/ScrambledNet.Server -- --folder Server/data
```

`Server/Firestore` tem as regras de acesso do banco de dados, com testes que rodam no emulador local (`npm install` e `npm test`, com Node 24 e Java 25). O aplicativo se conecta a ele com um pequeno cliente REST próprio, e só quando existe `Assets/ScrambledNet/View/Resources/ranking.json`, com o `project` e a `key` de um projeto do Firebase. Esse arquivo não está no repositório: sem ele, o jogo nunca usa a rede, e o tabuleiro do dia vem da data. `npm run test:server` roda lá também os testes do servidor; sem o emulador, os que precisam dele são pulados.

Apelidos com palavras de `Assets/ScrambledNet/View/BlockedWords.txt` não aparecem no ranking (esse arquivo tem palavras ofensivas, porque existe para barrá-las; correções são bem-vindas). As denúncias dos jogadores viram documentos em `reviews`, e só uma pessoa decide: quando ela muda `hide` para `true`, a visita seguinte do servidor esconde os apelidos daquele jogador. Quem sai do ranking tem as partidas, os resultados, as denúncias e o login apagados. Resultados, placares e partidas recusadas são apagados depois de 12 meses.
