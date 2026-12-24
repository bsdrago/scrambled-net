# Engenharia de Software e Dinâmicas de Jogo do Projeto Scrambled Net

## Evolução Histórica e Ecossistema de Desenvolvimento

O projeto *Scrambled Net* representa um estudo de caso relevante sobre a modernização e a preservação comunitária de softwares nos primórdios do ecossistema Android. Originalmente desenvolvido e portado para a plataforma móvel pelo programador Ian Cameron Smith, o jogo teve sua manutenção e suporte transferidos para a organização *Silent Services* devido à limitação de tempo do autor original.[1, 2] A Silent Services assumiu a responsabilidade de atualizar o código, garantindo compatibilidade com novos tamanhos de tela e promovendo o redimensionamento físico das peças do tabuleiro para melhorar a usabilidade em dispositivos contemporâneos.[1, 2] 

A relevância histórica do projeto é atestada pelo seu papel na introdução de jogos de quebra-cabeça lógico no ecossistema Android, sendo frequentemente citado por usuários veteranos como o primeiro aplicativo instalado em dispositivos históricos, como o pioneiro T-Mobile G1.[3] O desenvolvimento colaborativo do repositório público no GitHub conta com contribuições importantes de outros desenvolvedores, incluindo o usuário *HermitAndroid*, responsável pelo commit inicial do projeto.[4] A árvore do repositório registra que a última grande integração de código na ramificação principal foi realizada há doze anos, consolidando a estabilidade da base lógica que serve de fundação para as versões distribuídas até a atualidade.[4]

## Especificações Técnicas e Estrutura do Repositório

O repositório do *Scrambled Net*, hospedado sob a tutela da Silent Services no GitHub, apresenta uma arquitetura predominantemente nativa baseada em Java.[1, 4] A organização dos arquivos e a distribuição de linguagens de programação refletem uma estrutura focada em eficiência operacional e portabilidade em sistemas baseados em Linux e Android.[1, 4]

| Atributo do Repositório | Métrica / Proporção | Função e Relevância Tecnológica |
| :--- | :--- | :--- |
| Código Java | 97,1% [4] | Núcleo do motor de jogo, gerenciamento de estado e interface do usuário. |
| Scripts Perl | 2,7% [4] | Automação do pipeline de compilação e empacotamento de recursos sazonais. |
| Estilização CSS | 0,2% [4] | Definição visual de elementos secundários ou interfaces web embarcadas. |
| Estrelas no GitHub | 16 [4] | Métrica de aprovação e visibilidade do projeto na comunidade open source. |
| Bifurcações (Forks) | 12 [4] | Ramificações criadas por desenvolvedores para modificações e melhorias. |
| Observadores (Watchers) | 3 [4] | Desenvolvedores que monitoram ativamente as mudanças no código principal. |

A integridade do projeto é assegurada pela licença GNU General Public License versão 2.0 (GPL-2.0), que governa a distribuição e a modificação de todo o código-fonte contido no repositório.[4, 5] Esta licença copyleft determina que qualquer modificação ou trabalho derivado do *Scrambled Net* deve manter os avisos de direitos autorais originais e disponibilizar publicamente o seu código-fonte correspondente sob os mesmos termos de licenciamento, impedindo a apropriação fechada do software por terceiros.[5]

## Regras de Jogo e Dinâmica de Conectividade

O modelo de jogo do *Scrambled Net* baseia-se em um quebra-cabeça de topologia de rede no qual o usuário recebe uma malha bidimensional de conexões de dados totalmente desorganizadas.[1] O objetivo do jogador consiste em reordenar os elementos por meio de rotações para interconectar todos os terminais cliente a um servidor centralizado.[1] 

A progressão do desafio ocorre ao longo de cinco níveis de dificuldade distintos, que expandem progressivamente a dimensão física do grid e a quantidade de caminhos possíveis, exigindo maior capacidade de abstração espacial.[1, 2] A interface esconde as configurações do sistema para maximizar a área de jogo, tornando as preferências acessíveis por meio de um gesto de deslizamento horizontal (swipe) da esquerda para a direita.[1, 2]

| Elemento Lógico do Grid | Representação Topológica | Regra de Interação e Validação |
| :--- | :--- | :--- |
| Servidor Central | Raiz da Árvore (Origem do Sinal) [1] | Ponto fixo ou rotacionável que emite o fluxo lógico de conectividade. |
| Terminais Cliente | Nós Folha (Receptores) [1] | Devem receber conectividade direta da raiz para atingirem o estado ativo. |
| Conectores de Linha | Arestas do Grafo (Cabos) | Rotacionam em passos de 90° ao receberem o toque do usuário.[1] |

## Lógica de Programação e Abstração Algorítmica

Para otimizar o consumo de memória e a velocidade de execução em processadores móveis de baixo consumo, o jogo representa as conexões de cada célula do grid como uma máscara de bits de quatro posições. Cada bit individual mapeia a presença ou a ausência de um cabo de conexão orientado para uma das direções cardeais: Norte ($8$ ou $1000_2$), Leste ($4$ ou $0100_2$), Sul ($2$ ou $0010_2$) e Oeste ($1$ ou $0001_2$). 

A interação do usuário que resulta na rotação de uma peça no sentido horário é computada de forma eficiente por meio de uma operação de deslocamento circular de bits à direita (*circular bitwise shift*) de 4 bits. Matematicamente, a transformação do estado binário de uma peça é definida pela seguinte equação:

$$\text{estado}_{\text{novo}} = ((\text{estado}_{\text{atual}} \gg 1) \mid (\text{estado}_{\text{atual}} \ll 3)) \& 0x0F$$

Essa representação de baixo nível permite que o motor do jogo verifique instantaneamente o alinhamento de arestas entre células adjacentes. Para que dois nós vizinhos na horizontal, $C_{\text{esquerda}}$ e $C_{\text{direita}}$, estabeleçam um canal de conexão válido, o conector Leste de $C_{\text{esquerda}}$ deve estar ativo em sincronia com o conector Oeste de $C_{\text{direita}}$:

$$\text{conexão} = (\text{estado}(C_{\text{esquerda}}) \& 0x04) \neq 0 \land (\text{estado}(C_{\text{direita}}) \& 0x01) \neq 0$$

O algoritmo que gera o tabuleiro de jogo cria inicialmente uma Árvore Geradora Mínima (MST) em um grafo em grade para garantir que cada quebra-cabeça possua sempre uma única solução lógica perfeita e livre de ciclos redundantes. Após a consolidação da árvore, a rotina de embaralhamento (*scrambling*) percorre o grid aplicando rotações aleatórias a cada célula.[1] 

A verificação do estado de vitória é disparada de forma reativa a cada clique do jogador. O algoritmo realiza uma busca em largura (BFS) a partir do servidor central, propagando o sinal de rede pelas arestas alinhadas. O jogo considera a partida vencida apenas quando o tamanho do conjunto de terminais alcançados pela busca é igual ao total de terminais presentes no tabuleiro e não existem cabos conectados a fronteiras externas inválidas.

## Análise Comparativa de Versões e Temas Sazonais

A Silent Services adota uma estratégia de distribuição baseada em dois canais complementares: uma versão gratuita de código aberto e uma versão Premium voltada para suporte financeiro e doações.[1, 2] Embora ambas as edições partilhem do mesmo núcleo de processamento Java e da mesma licença GPL-2.0, existem diferenciações quanto ao cronograma de atualizações e à entrega de recursos estéticos.[1, 2]

| Funcionalidade / Propriedade | Versão Gratuita (Open Source) | Versão Premium (Doação) |
| :--- | :--- | :--- |
| Disponibilidade do Código | Completa e livre no repositório GitHub.[1] | Identidade total com o ramo open source.[1] |
| Acesso a Novos Recursos | Disponibilizados uma semana após o canal Premium.[1] | Canal prioritário com acesso antecipado de uma semana.[1] |
| Pacotes de Temas Visuais | Disponíveis exclusivamente via compras in-app.[1, 2] | Todos os temas sazonais inclusos na instalação.[1] |
| Tamanho do Instalador | Aproximadamente 2 MB.[2] | Aproximadamente 3 MB devido aos assets inclusos.[3] |
| Modelo de Monetização | Distribuição gratuita com suporte a microtransações.[2] | Preço fixo de $2.49 para incentivo ao desenvolvimento.[3] |

Para além dos gráficos de rede tradicionais, o motor de jogo oferece suporte a renderizações temáticas que transformam a semântica visual das conexões sem alterar a lógica matemática subjacente. O tema natalino converte o fluxo lógico na tarefa de ajudar o Papai Noel a coletar presentes ou a decorar uma árvore de Natal.[2] O tema de outono substitui os cabos por folhas que devem ser reconectadas aos galhos de uma árvore, enquanto o tema de Halloween desafia o jogador a guiar morcegos fugitivos de volta ao cemitério.[1, 2]

A evolução de correções do projeto revela uma atenção contínua à correção de falhas de lógica de jogo e ao refinamento de salvamento de dados, conforme detalhado no histórico de versões do software.

| Identificador da Versão | Data de Referência / Status | Principais Modificações e Correções de Bugs |
| :--- | :--- | :--- |
| v5.4 | 30 de novembro de 2023 [1] | Ampliação física do tamanho das peças; suporte completo para proporções de tela modernas.[1] |
| v5.3 | 06 de setembro de 2016 [1] | Resolução de bugs internos de interface; adição nativa dos temas Autumn e Halloween.[1] |
| v5.2.6 | Histórico de Desenvolvimento [1] | Correção de falha que causava a gravação incorreta do recorde de pontuação do jogador.[1] |
| v5.2 | 13 de janeiro de 2017 [2] | Otimizações gerais de estabilidade; introdução dos pacotes de temas para a versão gratuita.[2] |
| v5.1.4 | Histórico de Desenvolvimento [2] | Resolução de bug que impedia o armazenamento adequado do estado das animações de rotação.[2] |
| v5.1.3 | Histórico de Desenvolvimento [2] | Implementação dos pacotes temáticos de Natal (Santa e Christmas Tree).[2] |

## Requisitos de Sistema e Otimização de Recursos

O desenvolvimento do *Scrambled Net* prioriza a eficiência de hardware, garantindo compatibilidade retroativa abrangente que permite a execução estável do aplicativo a partir da API correspondente ao Android 2.2.[2] A decisão de construir o jogo com recursos nativos de renderização do sistema, evitando motores gráficos tridimensionais complexos ou frameworks pesados de terceiros, resultou em um executável compacto de apenas 2 a 3 megabytes de tamanho total de armazenamento.[2, 3]

Para evitar gargalos de processamento durante a rotação simultânea de blocos e o recálculo do fluxo da rede, o motor de jogo adota uma técnica de renderização baseada em um canvas de buffer duplo (*double-buffering*). Isso impede a ocorrência de cintilações na tela (*flickering*) e assegura uma transição suave das animações das peças mesmo em telas com altas taxas de atualização. 

A persistência do estado do grid de rede também foi projetada de forma resiliente. Se o sistema operacional Android encerrar o processo em segundo plano para liberar memória RAM, o estado completo da matriz de conexões é serializado e gravado em disco instantaneamente. Isso possibilita que o usuário retome o quebra-cabeça exatamente do ponto em que parou, garantindo a integridade dos dados e o acompanhamento preciso do tempo de jogo decorrido.

---

1. Scrambled Net Premium 5.4 Free Download, [https://scrambled-net-premium.soft112.com/](https://scrambled-net-premium.soft112.com/)
2. APK Download for Android | Aptoide - Scrambled Net, [https://scrambled-net.en.aptoide.com/app](https://scrambled-net.en.aptoide.com/app)
3. Scrambled Net Premium for Android – Latest Version & Features by Androio, [https://andro.io/app/silentservices-netscramblefull](https://andro.io/app/silentservices-netscramblefull)
4. SilentServices/Scrambled-Net - GitHub, [https://github.com/SilentServices/Scrambled-Net](https://github.com/SilentServices/Scrambled-Net)
5. license - SilentServices/Scrambled-Net - GitHub, [https://github.com/SilentServices/Scrambled-Net/blob/master/LICENSE](https://github.com/SilentServices/Scrambled-Net/blob/master/LICENSE)
