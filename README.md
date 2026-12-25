# Scrambled Net (Unity)

[English](#english) | [Português](#português)

## English

A Unity port of the puzzle game **Scrambled Net**, targeting Android, Windows, Linux and WebGL. The player rotates the tiles of a scrambled network until every terminal is connected to the server.

Status: in development. The rules of the game are done and tested, and the game can be played from start to victory with touch, mouse and keyboard, in 26 languages, with sounds, ten visual themes, and keys and a board size of your choice. The game in progress, the settings and the records of each level and board size are saved. The automatic solver can finish a board for you, and a *How to play* screen explains the rules. On phones the menus fill the screen and stay clear of the front camera. The Windows, web and Android versions have been tested; the Linux version is built but nobody has tried it on Linux yet.

What is different from the original game: [CHANGES.md](CHANGES.md#english).

### Origin and credits

This project is a derivative work of:

- **Scrambled Net** for Android, in Java: https://github.com/SilentServices/Scrambled-Net (based on commit `9ebb0a6`, version 5.0.4)
  - © 2007-2010 Ian Cameron Smith
  - © 2014 Michael Mueller (Silent Services)
- The original is an implementation of the KDE game **KNetWalk**, by Andi Peredri, Thomas Nagy and Reinhold Kainhofer.

Unity port, in C#: © 2026 Bruno Drago. Work started on 24 December 2026.

The cable, computer and server images are rendered at a higher resolution from the original SVG files, kept in `ArtSource/svg`. The tile backgrounds and the pulses were redrawn in the same style by `ArtSource/make_art.py`. The modern themes and the logo are new drawings, made by `ArtSource/make_modern_art.py` and `ArtSource/make_ascii_art.py`. The scene `Assets/ScrambledNet/Showcase/Showcase.unity` shows all the themes side by side, without Play. The sounds are the original files. The Liberation Sans and Noto Sans fonts have their own license, the SIL Open Font License, kept beside them. The Noto Sans ones only hold the characters that the game uses, and are made by `ArtSource/make_fonts.py`.

Languages: English, Portuguese, Spanish, French, Italian, German, Dutch, Swedish, Danish, Norwegian, Finnish, Polish, Czech, Hungarian, Romanian, Greek, Russian, Ukrainian, Turkish, Indonesian, Vietnamese, Hindi, Japanese, Korean, and Simplified and Traditional Chinese. Only the Portuguese texts were reviewed by a native speaker, so corrections are welcome: the texts are in `Assets/ScrambledNet/Localization`.

This port is unofficial and is not affiliated with the original authors.

### License

GNU General Public License, version 2, the same as the original. Full text in [LICENSE](LICENSE).

This program is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.

The license does not cover the Unity engine, its packages or the Unity template files, which are subject to Unity's own terms.

### How to open

Unity `7000.0.0b2`, with the Android, Linux and Web modules to build for those platforms (menu *Scrambled Net > Build*).

## Português

Port para Unity do quebra-cabeça **Scrambled Net**, com Android, Windows, Linux e WebGL como plataformas-alvo. O jogador gira as peças de uma rede embaralhada até conectar todos os terminais ao servidor.

Situação: em desenvolvimento. As regras do jogo estão prontas e testadas, e já dá para jogar do início à vitória com toque, mouse e teclado, em 26 idiomas, com sons, dez temas visuais, e as teclas e o tamanho de tabuleiro que você escolher. A partida, as opções e os recordes de cada nível e tamanho ficam salvos. O resolvedor automático termina um tabuleiro para você, e a tela *Como jogar* explica as regras. No celular, os menus ocupam a tela toda e ficam longe da câmera frontal. As versões Windows, web e Android foram testadas; a versão Linux é gerada, mas ainda não foi experimentada em um Linux.

O que mudou em relação ao jogo original: [CHANGES.md](CHANGES.md#português).

### Origem e créditos

Este projeto é um trabalho derivado de:

- **Scrambled Net** para Android, em Java: https://github.com/SilentServices/Scrambled-Net (base: commit `9ebb0a6`, versão 5.0.4)
  - © 2007-2010 Ian Cameron Smith
  - © 2014 Michael Mueller (Silent Services)
- O original é uma implementação do jogo **KNetWalk**, do KDE, de Andi Peredri, Thomas Nagy e Reinhold Kainhofer.

Port para Unity, em C#: © 2026 Bruno Drago. Trabalho iniciado em 24/12/2026.

As imagens dos cabos, computadores e servidor são geradas em resolução maior a partir dos SVGs originais, guardados em `ArtSource/svg`. Os fundos das peças e os pulsos foram redesenhados no mesmo estilo por `ArtSource/make_art.py`. Os temas modernos e o logotipo são desenhos novos, feitos por `ArtSource/make_modern_art.py` e `ArtSource/make_ascii_art.py`. A cena `Assets/ScrambledNet/Showcase/Showcase.unity` mostra todos os temas lado a lado, sem Play. Os sons são os arquivos originais. As fontes Liberation Sans e Noto Sans têm licença própria, a SIL Open Font License, guardada ao lado delas. As Noto Sans só têm os caracteres que o jogo usa e são feitas por `ArtSource/make_fonts.py`.

Idiomas: inglês, português, espanhol, francês, italiano, alemão, holandês, sueco, dinamarquês, norueguês, finlandês, polonês, tcheco, húngaro, romeno, grego, russo, ucraniano, turco, indonésio, vietnamita, hindi, japonês, coreano e chinês simplificado e tradicional. Só os textos em português foram revisados por um falante nativo, então correções são bem-vindas: os textos ficam em `Assets/ScrambledNet/Localization`.

Este port não é oficial e não tem ligação com os autores originais.

### Licença

GNU General Public License, versão 2, a mesma do original. Texto completo em [LICENSE](LICENSE).

O programa é distribuído na esperança de que seja útil, mas SEM NENHUMA GARANTIA, nem mesmo as garantias implícitas de COMERCIALIZAÇÃO ou de ADEQUAÇÃO A UM FIM ESPECÍFICO.

A licença não cobre o motor Unity, seus pacotes nem os arquivos do template da Unity, que seguem os termos da própria Unity.

### Como abrir

Unity `7000.0.0b2`, com os módulos Android, Linux e Web para gerar essas versões (menu *Scrambled Net > Build*).
