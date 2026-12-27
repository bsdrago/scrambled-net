# Privacy: what this code does with data

[English](#english) | [Português](#português)

## English

This is an overview for anyone who builds, changes or publishes this code. It is not the policy of a published app, and it is not legal advice. If you publish your own version, you are responsible for its data and need your own policy.

### Without a ranking

A build made from this repository never uses the network. There are no ads, analytics or accounts, and the hardware statistics of Unity are turned off in the project settings. The game in progress, records, options, colors, challenge history and reminder time stay on the device. The links on the About screen open the browser.

On Android, the system may include the data of the game in the backup of the player's Google account.

### With a ranking

The ranking only exists when `Assets/ScrambledNet/View/Resources/ranking.json` points to a Firebase project. Then:

- **Opening the daily challenge** fetches the board of the day, even for players who are not in the ranking. No identifier is sent, but the host of the database receives the IP address.
- **Joining the ranking** is optional, and the game asks first. Only then does it send:

| Data | Purpose | Who sees it |
|---|---|---|
| Random player code, from the anonymous login of Firebase | To know that two results belong to the same person | It travels with the leaderboard, but the game does not show it |
| Nickname, if the player writes one | Shown on the leaderboard | All participants |
| Country, unless the player hides it. Suggested from the region set on the device | Shown on the leaderboard | All participants |
| Moves of the challenge and the time of each one | To check that the result is valid | Whoever runs the server |
| Clicks, time and place | To build the leaderboard | All participants |
| IP address and type of program | Login security | Google |

- **Reporting a nickname** keeps the code of who reported, the code of the reported player and the leaderboard. A person decides whether to hide the nickname.

### Keeping and erasing

- The server deletes each game after checking it, and deletes results, leaderboards and refused games after 12 months (`MonthsKept` in `Server/ScrambledNet.Server/RankingJob.cs`).
- "Leave and erase my data", on the nickname screen, erases the login, games, results, reports and leaderboard lines of the player.
- Uninstalling the game does not erase the ranking data.

### If you publish your own version

1. Create your own Firebase project and server. Do not use the ones of another version.
2. Write your own policy, with your name, a way to contact you, where your data is stored, how long you keep it and how to erase it.
3. The button on the About screen opens the policy of XUTI. Put the address of yours in `PrivacyUrl` and `PortuguesePrivacyUrl`, in `Assets/ScrambledNet/View/GameScreens.cs`. An empty `PrivacyUrl` hides the button.
4. Decide the minimum age for the ranking. The game does not ask for the age.
5. Fill in the data forms of the stores to match your policy.
6. If you add ads, analytics or other services, this overview is no longer enough.

## Português

Este é um apanhado geral para quem for compilar, alterar ou publicar este código. Não é a política de um aplicativo publicado nem orientação jurídica. Quem publica a própria versão é responsável pelos dados dela e precisa de uma política própria.

### Sem ranking

Um jogo compilado a partir deste repositório nunca usa a rede. Não há anúncios, ferramentas de análise nem contas, e as estatísticas de hardware da Unity estão desligadas nas configurações do projeto. A partida em andamento, os recordes, as opções, as cores, o histórico de desafios e o horário dos avisos ficam no aparelho. Os links da tela Sobre abrem o navegador.

No Android, o sistema pode incluir os dados do jogo no backup da conta Google do jogador.

### Com ranking

O ranking só existe quando `Assets/ScrambledNet/View/Resources/ranking.json` aponta para um projeto do Firebase. Nesse caso:

- **Abrir o Desafio do dia** busca o tabuleiro do dia, mesmo para quem não está no ranking. Nenhuma identificação é enviada, mas quem hospeda o banco de dados recebe o endereço IP.
- **Participar do ranking** é opcional, e o jogo pergunta antes. Só então ele envia:

| Dado | Para quê | Quem vê |
|---|---|---|
| Código de jogador aleatório, do login anônimo do Firebase | Saber que dois resultados são da mesma pessoa | Vai junto com o placar, mas o jogo não o mostra |
| Apelido, se o jogador escrever um | Mostrar no placar | Todos os participantes |
| País, se o jogador não o esconder. Sugerido pela região configurada no aparelho | Mostrar no placar | Todos os participantes |
| Jogadas do desafio e o momento de cada uma | Conferir se o resultado é válido | Quem mantém o servidor |
| Cliques, tempo e posição | Montar o placar | Todos os participantes |
| Endereço IP e tipo do programa | Segurança do login | Google |

- **Denunciar um apelido** guarda o código de quem denunciou, o código do denunciado e o placar. Uma pessoa decide se o apelido deve ser escondido.

### Guardar e apagar

- O servidor apaga cada partida depois de conferi-la, e apaga resultados, placares e partidas recusadas depois de 12 meses (`MonthsKept`, em `Server/ScrambledNet.Server/RankingJob.cs`).
- "Sair e apagar meus dados", na tela do apelido, apaga o login, as partidas, os resultados, as denúncias e as linhas do jogador nos placares.
- Desinstalar o jogo não apaga os dados do ranking.

### Se você publicar a sua versão

1. Crie o seu próprio projeto do Firebase e o seu servidor. Não use os de outra versão.
2. Escreva a sua política, com o seu nome, uma forma de contato, onde os dados ficam, por quanto tempo e como apagá-los.
3. O botão da tela Sobre abre a política da XUTI. Ponha o endereço da sua em `PrivacyUrl` e `PortuguesePrivacyUrl`, em `Assets/ScrambledNet/View/GameScreens.cs`. Com `PrivacyUrl` vazio, o botão some.
4. Decida a idade mínima do ranking. O jogo não pergunta a idade.
5. Preencha os formulários de dados das lojas de acordo com a sua política.
6. Se você acrescentar anúncios, ferramentas de análise ou outros serviços, este apanhado deixa de ser suficiente.
