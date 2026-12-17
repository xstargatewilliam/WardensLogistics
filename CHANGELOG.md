# Histórico de versões

## 0.91.0
- **Multiplayer: convidados usam guardar rápido (K) e materiais dos baús.** Quem mexe nos baús é sempre o anfitrião, que tem o conteúdo real deles:
  - **Construir e fabricar:** no multiplayer o convidado não tira os materiais sozinho, ele pede ao anfitrião para tirar da mochila dele. Quando falta algo na mochila, o anfitrião completa com os baús perto daquele jogador. No convidado, a cópia dos baús próximos só serve para liberar o botão de construir e é renovada a cada 5 segundos enquanto o menu está aberto.
  - **Guardar rápido (K):** o convidado manda o pedido, o anfitrião guarda a mochila dele nos baús próximos e devolve o resumo para o aviso na tela do convidado.
  - Valem as regras do anfitrião (ligado/desligado, alcance, itens excluídos, progressão). O anfitrião precisa ter a 0.91 ou mais nova; com um anfitrião antigo, o convidado recebe um aviso e nada muda.
  - Limite conhecido: se outro jogador tirar um material do baú no mesmo instante, o anfitrião procura em outro baú próximo e depois na mochila; se não houver em lugar nenhum, a construção já aconteceu (o jogo base também não espera essa resposta).
  - Relato: Nikholas09 (Nexus).

## 0.90.4
- **Compatível com o ARCHITECT (Davemuziek):** a Central fechava sozinha depois de um segundo. O ARCHITECT tem um vigia que fecha todas as janelas quando o jogo diz que há uma janela aberta mas nenhuma janela do jogo está ativa, e a Central é uma janela do mod. Enquanto a Central está aberta, o Wardens zera o contador desse vigia. Sem o ARCHITECT, nada muda. Relato: Nikholas09 (Nexus).

## 0.90.3
- **Save em carregamento infinito com baús gigantes:** o jogo manda o conteúdo de um inventário numa mensagem de rede de até 64 KB (cerca de 8000 itens), até para o próprio anfitrião ao carregar o mundo. Com pilhas, um baú grande passa disso, a mensagem estourava e o carregamento parava para sempre. Agora o anfitrião manda a mensagem para si mesmo sem a lista (ele nem a lê), e para um convidado a lista vai cortada no limite, com aviso no log; os itens continuam todos no save. Relatos: Eternal50 e YucelKurtuldu (Nexus).
- **Ícone nos sinalizadores:** a janela de cor do sinalizador ganha um painel "Ícone do sinalizador". Em **Escolher ícone**, digite o nome do item e escolha na lista; o ícone aparece dentro do hexágono do sinalizador na tela. **Tirar ícone** volta ao normal. A escolha fica num arquivo do mod por save (fora do save do jogo) e, no multiplayer, o anfitrião guarda e envia a todos os jogadores com o mod; o convidado também pode escolher. Liga e desliga em Ajustes > Geral > "Ícone nos sinalizadores".

## 0.90.2
- **Multiplayer, convidado:** a aba Estoque ficava vazia mesmo depois de abrir os baús. No convidado, o jogo guarda o número do inventário de cada baú num lugar diferente do anfitrião, e o mod só procurava onde o anfitrião guarda. Agora o convidado vê os baús que abriu, e o botão **Atualizar do anfitrião** pede o conteúdo de todos de uma vez (é uma cópia do momento). Busca, marcar baú, nome automático e buffer passam a funcionar no convidado. Pegar materiais dos baús ao construir e guardar rápido continuam só para o anfitrião, porque a cópia pode estar velha. Relato: ghdah17 (Nexus).
- **Save com inventário perdido:** quando um objeto que mostra o próprio conteúdo (vaso, expositor) aponta para um inventário que não existe mais no save, o jogo dava erro ao carregar. Agora o objeto só fica sem mostrar o conteúdo, e o log diz qual objeto é e onde está, para achar a causa. Nada no save é alterado. Relato: Eternal50 (Nexus).

## 0.90.1
- **Construção travando depois de usar materiais dos baús:** na versão nova do jogo, ler a placa de nome de um baú recém-construído dá erro. O mod relia a lista de baús logo depois da construção, o erro escapava para dentro da resposta de rede e o jogo parava de construir até reiniciar. Agora o nome é lido com proteção (placa ainda não pronta = sem nome), a varredura pula objetos com problema e os três pontos do mod que rodam dentro da construção e do carregamento do jogo nunca deixam um erro escapar (na dúvida, o jogo segue sozinho e tira da mochila).

## 0.90.0 — beta pública
Número novo para marcar a beta pública rumo à 1.0 (lê-se "0.9"; fica acima de 0.11 para o Vortex e o BepInEx reconhecerem como mais nova).
- **Atualização do jogo (dezembro):** compatível com a versão nova do Planet Crafter (a barra tóxica saiu do jogo e a lista de estações de drones mudou de formato).
- **DLC tóxica, reator de fusão e construções "neutras":** esses mecanismos do mapa disparam quando o inventário tem exatamente um item por espaço; com as pilhas, isso nunca acontecia e o reator não drenava a água. Agora eles nunca empilham nem contam como baú. Quem já colocou fusíveis a mais deve tirar e deixar um por espaço. Relato: YaseiHaru e Andraelius (Nexus).
- **Sugestão de terraformação:** mirava o ritmo exato da medida mais rápida e pedia uma construção a mais (2 Aquecedores T3 quando 1 bastava; 3 Brocas quando 2 bastavam). Agora mira a mesma faixa que a tela usa para dizer que está equilibrado.
- **Nome automático dos baús:** quando o nome é o de um item e o conteúdo passa a ser outro item, o nome acompanha (inclusive em baús buffer). Nomes escolhidos pelo jogador não mudam.

## 0.11.16
- **Tecla C abre e fecha a Central Warden** (Ctrl+N continua). Se o jogo já usar a tecla, o mod avisa e não abre por ela; troca em Ajustes > Geral > "Tecla da Central".
- **Atualizar máquinas:** nova seção na aba Terraformação mostra quantas máquinas novas dão o mesmo ritmo das antigas já construídas ("13 × Broca T1 → 2 × Broca T3"), com a diferença de energia. Geradores também entram; máquinas que sobem mais de uma medida ficam de fora.
- **Cliques nos baús:** Ctrl é a tecla de acessibilidade do jogo (tudo daquele tipo), então o Ctrl+clique do mod nunca funcionava. Agora **Shift+clique** move um item, **Alt+clique** metade, clique a pilha, e Ctrl+clique segue a regra do jogo. A legenda mostra a tecla de acessibilidade configurada.

## 0.11.15
- **Pegar e minerar com a mochila "cheia":** com todos os espaços ocupados, o jogo recusava um item que cabia numa pilha que já existe (e, ao terminar de minerar, descartava o minério). Agora o mod informa qual item está entrando ao pegar do chão, ao começar e ao terminar a mineração.
- **Planejador:** o "%" aparecia como "/" na fonte do jogo em tamanho pequeno; agora em negrito, e o mod prefere uma fonte do jogo que tenha "%" e acentos.

## 0.11.14
- **Planejador por ritmo da etapa:** em Ctrl+N > Terraformação > Planejador > "Ritmo da etapa", escolha quanto a etapa deve andar (0,1%, 0,5%, 1% ou 5% por segundo, minuto ou hora) e veja quantas construções fazer. A porcentagem é a mesma da tela "Etapas de Terraformação" do jogo; as medidas mais lentas sobem primeiro, pedidos da mesma construção são juntados e a linha de energia diz quantos geradores construir. Mostra também em quanto tempo a próxima etapa chega nesse ritmo.
- Descrição do Nexus refeita (inglês primeiro, funções atuais, instalação pelo Vortex).

## 0.11.13
- **Estação de drones nunca empilha:** às vezes a estação era tratada como baú (a peça da máquina fica no objeto pai) e guardava drones a mais; depois de recarregar, os drones a mais ficavam voando parados em volta da estação, pesando no jogo. Agora o mod reconhece a estação pelo próprio jogo e a busca por máquinas também olha o objeto pai.
- **Drone voltando para estação cheia sempre pousa:** estações que já tinham drones a mais voltam ao normal. Nenhum drone é criado ou apagado.

## 0.11.12
Correções da quinta auditoria (detalhes em `docs/AUDITORIA-0.11.11.md`).
- **Proteção do save por sessão:** sem a leitura própria dos inventários, o mundo é conferido logo ao abrir; se algum inventário chegou no limite do jogo, o salvamento fica bloqueado até outro mundo abrir, mesmo que itens sejam retirados depois. Sem conferência ou com erro nela, também bloqueia. Se nem a proteção se instalar, o aviso diz para não salvar.
- **Arquivos de mundos antigos:** migrados para o formato novo e arquivados; mundos novos com o mesmo nome não herdam mais buffers nem progressão.
- **Multiplayer:** conectar ou desconectar não apaga mais a lista de buffers de quem hospeda.
- **Drones:** pedidos de DNA, características genéticas e projetos usam um espaço por item na conta de capacidade.
- **Terraformação:** pedidos da mesma construção são juntados (sem contar construções e energia duas vezes); construções indisponíveis no planeta não são sugeridas; máquinas paradas há mais de 30 s são apontadas; quantidades enormes aparecem como "999+".
- **Próximo desbloqueio:** some com a Central Warden aberta, para com o jogo pausado, atualiza só o que muda e se desliga sozinho em caso de erro.
- Roteiro revisto: sem funções novas grandes até a 1.0.

## 0.11.11
- **Próximo desbloqueio na tela:** acima da barra de vida, o ícone, o nome e o tempo (segundos ou minutos) do próximo item que a terraformação vai desbloquear no ritmo atual. Some com janelas abertas ou quando nada está subindo. Desliga em Ajustes > Geral > "Próximo desbloqueio na tela".

## 0.11.10
- **Sugestão de terraformação pela produção por segundo:** o índice é a soma crua de oxigênio, calor, pressão e biomassa, então as velocidades se comparam direto. A sugestão leva todas ao ritmo da mais rápida, de uma vez ("Para tudo subir no ritmo de calor, construa: Oxigênio: 5 × Vegetubo T1 · Pressão: 5 × Broca T1"), e diz quantos geradores construir antes. Vale do início ao fim do jogo; o modo "índice vira régua" da 0.11.9 saiu.
- **Interface mais limpa:** a aba Terraformação perdeu a coluna "Para subir mais rápido", a nota longa e os avisos repetidos; plantas, insetos e animais só aparecem depois de começarem. O Planejador inclui o índice e mostra só o essencial.
- **Ajustes:** nomes e descrições curtas em português/inglês; opções técnicas (idioma, log, intervalo do índice, itens excluídos, resolução do timelapse) ficam só no arquivo .cfg.
- Textos das abas Estoque, Produção, Drones e Desinstalar encurtados.

## 0.11.9
- **Assistente de terraformação, sugestão por equilíbrio:** a sugestão deixou de empurrar só o próximo desbloqueio. Ela compara o tempo de cada medida até o próximo marco dela, aponta a mais atrasada e diz quantas construções a mais ela precisa para andar junto com a segunda mais atrasada ("Pressão é a mais atrasada (21 min até a Broca T2). Construa mais 4 × Broca T1 para ela andar junto com o oxigênio (~10 min)"). Se a diferença for de até 25%, mostra que as medidas estão andando juntas.
- **Energia para aguentar tudo:** soma o consumo das construções sugeridas ao consumo atual e diz se a energia aguenta ou quantos do melhor gerador liberado construir antes.
- **Depois de cumprir todos os marcos das medidas:** o índice de terraformação vira a régua (ele é a soma de oxigênio, calor, pressão e biomassa). A sugestão mostra a próxima etapa, a construção que mais sobe o índice e quantas construir para chegar no prazo escolhido no Planejador.
- O próximo desbloqueio continua aparecendo, só como informação. O Planejador passa a medir a sobra de energia como geração menos consumo.

## 0.11.8
- **Assistente de terraformação:** a coluna da direita ("Para subir mais rápido") mostra quantas construções daquele tipo você já tem ("Vegetubo T1 · +0,15 ppq/s cada · você tem 3"), e a nota explica que ela não é uma lista de tarefas: cada linha fala da sua medida, e a prioridade está na Sugestão.

## 0.11.7
- **Assistente de terraformação:** a sugestão separa três situações que antes apareciam iguais: medida sem nenhuma construção ("construa uma de cada"), construção feita mas parada por falta de energia (aviso em vermelho com o gerador a construir) e construção recém-feita cujo ritmo ainda vai aparecer.

## 0.11.6
- **Central Warden (Ctrl+N):** abas, botões do planejador e de Ajustes não respondiam ao clique. O jogo não entrega cliques a telas de mods fora das janelas dele; agora a janela lê o mouse por conta própria (clique e roda) e fica acima de qualquer tela do jogo. O cursor também é mantido solto enquanto a janela está aberta.
- **Assistente de terraformação:** a coluna "Melhor construção" virou "Para acelerar, construa", no formato "+1 Vegetubo T1: +0,15 ppq/s" (quanto cada unidade a mais soma). O índice de terraformação mostra "sobe junto com as outras", e a nota explica que ele é a soma das outras medidas.

## 0.11.5
- **Multiplayer (relato no Nexus):** o convidado passa a ver as pilhas dos baús e máquinas já na primeira abertura. O jogo só envia ao convidado o inventário de um baú quando ele é aberto, por um caminho que o mod não acompanhava; agora o inventário é registrado antes de a janela ser desenhada.
- Junto com a 0.11.4 (mochila dos convidados empilhando também no anfitrião), resolve o relato "só o anfitrião tem pilhas; a mochila do convidado parece empilhar mas para de pegar itens".

## 0.11.4 (confiabilidade)
Correções da quarta auditoria (item a item em `docs/AUDITORIA-0.11.0.md`). Última rodada só de código antes dos testes no jogo.
- **Saves:** se a proteção de leitura de inventários grandes não carregar e algum inventário estiver no limite do jogo, o salvamento é bloqueado (inclusive o automático) para o arquivo em disco continuar inteiro. Arquivos do mod passam a usar nome do save + semente do mundo (um mundo novo no mesmo espaço não herda nada). Referências inválidas no save são registradas no log.
- **Multiplayer:** mochilas dos convidados empilham também no anfitrião; o convidado informa o formato das regras e se o mod dele carregou inteiro, e avisa o anfitrião quando não aceita as regras; protocolo mais estrito; buffers da partida anterior esquecidos.
- **Drones:** baú acima da capacidade não recebe entregas; mais itens por viagem quando o baú pede vários tipos (conta exata, provada por teste).
- **Estabilidade:** uma atualização do jogo que renomeie um campo usado pelo mod desliga só o módulo afetado, sem quebrar a entrada e saída de itens.
- **Construir puxando dos baús:** respostas atrasadas não são descartadas à toa no jogo solo.
- **Timelapse:** falha de disco não deixa PNG pela metade.
- **Pacote:** compila, confere a versão da DLL e roda os testes antes de gerar o zip.
- **Testes:** 30.

## 0.11.3 (confiabilidade)
Correções da terceira auditoria (item a item em `docs/AUDITORIA-0.11.0.md`).
- **Drones:** a quantidade enviada para um baú de pedido cabe nos espaços qualquer que seja a mistura de itens a caminho.
- **Construir puxando dos baús:** a cobrança de diferença usava uma lista que era trocada logo depois; agora guarda a sua própria.
- **Desintegrador:** no modo desinstalação, segue a conta original do jogo.
- **Saves:** se a proteção de leitura de inventários grandes não carregar (jogo atualizado), as pilhas desligam e um aviso pede para não salvar. A cópia `.bak` boa nunca é trocada por um arquivo corrompido.
- **Multiplayer:** regras com número de formato; versões incompatíveis desligam as pilhas do convidado em vez de divergir. Convidado não grava progressão. Desconectar invalida respostas pendentes. Pedidos acima do limite não recebem resposta.
- **Progressão:** ligar a progressão não encolhe pilhas em uso.
- **Pilhas:** sequências de DNA com traços ainda não carregados não se misturam.
- **Raio-x:** diagnóstico por baú e por item.
- **Timelapse:** câmera com valores inválidos é recusada.
- **Testes:** 27, rodando em Ubuntu e Windows; o teste de conservação passou a acompanhar a identidade de cada item.

## 0.11.2 (confiabilidade)
Correções da reauditoria da 0.11.1 (item a item em `docs/AUDITORIA-0.11.0.md`).
- **Drones:** baú de pedido sem espaço livre continua recebendo os itens que ainda cabem nas pilhas abertas (antes, um item cheio fazia o baú parar de receber todos).
- **Modo desinstalação:** drones e carrinho dos foguetes também voltam à regra original.
- **Foguetes:** o carrinho segue a regra do anfitrião em multiplayer.
- **Ajustes:** diminuir ou desligar pilhas mostra quantos inventários ficariam acima da capacidade e pede confirmação.
- **Desinstalação segura:** só diz "seguro" quando conferiu o save inteiro; senão diz que não deu para conferir.
- **Construir puxando dos baús:** a cobrança de diferença usa só os baús que estavam ao alcance e é ignorada depois de trocar de save.
- **Guardar rápido:** uma leva por vez (K repetido espera a anterior).
- **Buffer no multiplayer:** o convidado vê a lista oficial do anfitrião, inclusive quando o pedido é recusado.
- **Atualizações do jogo:** se uma peça das pilhas ou do "puxar dos baús" não carregar, o módulo inteiro desliga em vez de funcionar pela metade.
- **Arquivos:** a cópia `.bak` também recupera arquivos com conteúdo inválido; progressão migrada é gravada na hora.
- **Timelapse:** câmera removida não volta; fotos nunca se sobrescrevem; recursos gráficos liberados.
- **Mochila:** tirar um equipamento com muitos itens não trava mais (conta uma vez só).
- **Testes automáticos** das regras puras na pasta `tests/`, rodando no GitHub a cada envio.

## 0.11.1 (confiabilidade)
Versão só de correções, a partir de uma auditoria técnica da 0.11.0 (detalhes item a item em `docs/AUDITORIA-0.11.0.md`).
- **Construir puxando dos baús:** se outro jogador tirar o item do baú no meio do caminho, o mod cobra a diferença em outro baú ou na mochila (antes a construção saía de graça).
- **Drone:** a devolução do item espera a resposta; se falhar, segue o jogo original e o drone não trava.
- **Multiplayer:** o anfitrião manda todas as regras de inventário e os convidados as seguem; convidado não empilha até receber as regras (anfitrião sem o mod = regra original). Mensagens validadas e com limite por segundo.
- **Progressão:** corrigido o caso em que um baú com mais itens que o tamanho da pilha liberava pilhas cheias logo de cara.
- **Pilhas:** contagem refeita a cada mudança no inventário; clicar num item que outro jogador já tirou não move outra pilha; máximo de 1000 por pilha.
- **Saves:** registros de inventários apagados ao trocar de save; buffers, progressão e câmeras gravados de forma atômica com cópia `.bak`.
- **Desinstalação segura:** confere o save inteiro (todos os planetas, máquinas, foguetes) e avisa inventários com mais de 8000 itens.
- **Guardar rápido:** o aviso mostra o que o servidor confirmou e quantos itens foram recusados.
- **Raio-x:** usa as mesmas regras dos drones (pilhas e buffers), sem falsos alarmes.
- **Timelapse:** não sobrescreve fotos depois de apagar algumas; uma câmera por quadro e PNG gravado em segundo plano (sem travadas); máximo 3840×2160.
- **Atualizações do jogo:** se algo mudar no jogo, só a função afetada desliga, com aviso no log e na aba Ajustes.
- Painel de mira e alertas de máquina cheia não perdem mudanças.

## 0.11.0
- **Dividir pilhas:** na janela de baú, Alt+clique move metade da pilha e Ctrl+clique move um item só (clique continua movendo a pilha inteira; Shift, tudo do tipo).
- **Desinstalação segura:** em Ctrl+N > Ajustes, uma seção lista os baús, a mochila e as máquinas acima da capacidade original do jogo, com botão para marcar os baús no mundo. O "modo desinstalação" (`UninstallMode`) impede que entrem itens novos nesses inventários enquanto você esvazia.
- **Checagem no multiplayer:** os jogadores com o mod se apresentam ao anfitrião. O anfitrião é avisado se alguém entrou sem o mod ou com outra versão; o convidado é avisado se o anfitrião não tem o mod. Os convidados passam a usar o tamanho de pilha do anfitrião.
- **Aba Ajustes na Central Warden:** todas as opções do arquivo de configuração editáveis dentro do jogo (ligar/desligar, números, teclas de atalho).
- **Buffer sem depender do nome:** a marca de buffer fica numa lista por save (em quem hospeda, enviada aos convidados), então renomear o baú não desfaz o buffer. Baús antigos com "[Buffer]" no nome entram na lista sozinhos. A legenda mostra "buffer (ligado)" e o painel de mira mostra o selo BUFFER.
- **Drone sem destino devolve o item:** quando um drone não acha onde entregar, o item volta para um baú que o oferece (ou outro baú com espaço) em vez de ser destruído. Opção `DronesReturnItems`.
- **Aba Estoque na Central Warden:** tudo que a base guarda somado por item, em quantos baús, o baú mais perto, e um botão "Marcar" que mostra os baús no mundo. Liberada desde o início.
- **Alertas:** aviso na tela quando a energia fica negativa, quando máquinas param por inventário cheio e quando surge um problema crítico na logística. Opção `Alerts`.
- **Planejador de terraformação:** escolha o prazo (30 min, 1 h, 3 h, 8 h) e veja quantas máquinas a mais cada medida precisa para o próximo desbloqueio chegar a tempo, e se a energia aguenta.
- **Timelapse:** até 4 câmeras (Ctrl+T adiciona, Ctrl+Shift+T remove a última; câmeras extras salvam em `cam2`, `cam3`...) e foto extra a cada etapa de terraformação alcançada (`PhotoOnMilestones`).
- **Mirar num baú:** sem abrir, um painel ao lado da mira mostra nome, ocupação, os itens mais numerosos, o que o baú pede e oferece, a prioridade e se é buffer. Opção `AimInfo`.

## 0.10.1
- **Timelapse:** a foto usa o mesmo pós-processamento da câmera do jogo (cores iguais às da tela) e não mostra mais a mão e a ferramenta do jogador.
- **Central Warden:** abas compactas à esquerda; tabela de terraformação com colunas reequilibradas (sem texto encavalado); no começo do jogo a sugestão lista tudo que dá a partida no planeta (ex.: Vegetubo, Aquecedor, Broca) em vez de só uma medida; o índice de terraformação mostra "soma das outras medidas".

## 0.10.0
- **Progressão (nova, ligada por padrão):** a tecnologia Warden é redescoberta ao longo do jogo.
  - Desde o início: guardar (K), buscar (J), assistente de terraformação, timelapse.
  - Primeiro baú construído: construir puxando dos baús.
  - Pilhas crescem com as etapas de terraformação: 10% → 40% → 100% do `StackSize` (25 → 100 → 250 no padrão). Nunca diminuem; um save que já tinha pilhas grandes mantém o tamanho cheio.
  - Estação de drones liberada: Raio-x (N), rotas, abas Produção e Drones, baú buffer, copiar logística.
  - Aviso na tela quando algo é liberado; apertar uma tecla ainda bloqueada diz quando ela libera. Opção `Progression = false` libera tudo.

## 0.9.0
- **Central Warden (Ctrl+N):** a janela detalhada ganhou abas, na ordem em que o jogo libera cada assunto: Terraformação, Produção e Drones (o Raio-x de antes).
- **Assistente de terraformação (aba nova):** para oxigênio, calor, pressão, biomassa, plantas, insetos, animais e índice de terraformação mostra valor, ritmo por segundo, próximo desbloqueio (item ou etapa), em quanto tempo chega no ritmo atual e a melhor construção já liberada para acelerar. No topo, uma sugestão: o desbloqueio mais próximo e o que construir, ou a medida que está parada. Funciona também como convidado.
- **Produção por minuto (aba nova):** itens criados pelas máquinas por minuto e por hora (média dos últimos 5 minutos), com o estoque nos baús.
- **Rotas dos drones:** com o Raio-x (N) ligado, cada entrega aparece como uma linha com seta, do fornecedor ao baú que pede: azul indo buscar, verde levando, cinza esperando drone. Opção `ShowDroneRoutes`.
- **Etiquetar automaticamente:** ao fechar um baú sem nome que tem um só tipo de item, ele recebe o nome desse item. Opção `AutoName`.
- **Baú buffer (B no baú):** marca o baú com "[Buffer]"; ele pede os itens configurados e também os oferece a quem pede. Buffer não abastece buffer. Use prioridade baixa no buffer.
- **Copiar e colar logística (Ctrl+C / Ctrl+V no baú):** copia pedidos, ofertas e prioridade de um baú para outro.
- **Timelapse (Ctrl+T):** grava o ponto de vista atual; a cada 5 minutos de jogo uma câmera invisível fotografa esse ponto e salva um PNG em `Timelapse\<save>\<planeta>\` na pasta do jogo.

## 0.8.0
- **Pilhas fase 2 (máquinas):** extratores, geradores, colmeias e fazendas, autocrafters, conversores, desintegrador (entrada e saída), lixeira e otimizador passam a empilhar. O desintegrador confere o espaço livre da saída por pilhas. Não empilham: cultivadores (o espaço é da semente), colheitas que aparecem no mundo (cada fruto é um objeto físico), estações de drones e equipamento. Opções `StackMachines` e `StackOptimizer` (o otimizador conta cada fusível, então pilhas multiplicam o efeito).
- **Pilhas fase 3 (drones):** baús de pedido continuam recebendo entregas depois de passar do número de espaços; a conta de "quantas entregas cabem" considera as pilhas e os itens pedidos. Drone que precisa redirecionar um item procura baús com pilha aberta desse item antes de descartá-lo.
- **Pilhas fase 4 (foguetes):** foguetes de troca e de troca interplanetária empilham; o carrinho de compra aceita itens enquanto couberem nas pilhas, e o contador mostra os espaços ocupados. Depósitos interplanetários e baús de veículos já empilham como baús. Opção `StackRockets`.

## 0.7.0
- **Raio-x detalhado (Ctrl+N):** janela que se comporta como as do jogo (para o personagem, mostra o cursor, fecha com Esc), com visão geral explicada (drones, estações, entregas, energia), todos os problemas com "por quê", "como resolver" e os baús envolvidos (nome e distância), e uma tabela por item (pedem, oferecem, estoque, em entrega, situação). Rolagem pela roda do mouse; atualiza a cada 3 segundos.

## 0.6.3
- **Atalhos sempre visíveis:** uma linha discreta logo acima da versão do jogo, no canto inferior direito, com a mesma fonte; o conteúdo muda conforme a janela aberta. Substitui a barra de atalhos e o lembrete ao carregar.
- **Raio-x:** o fundo do painel volta a ser escuro (a borda passou a ser desenhada como quatro linhas finas, sem vazar branco pelo fundo translúcido).

## 0.6.2
- **Atalhos na interface:** barra discreta embaixo da tela, no estilo do jogo, com os atalhos que valem para a janela aberta (baú, inventário, construção). Lembrete único com as teclas principais ao carregar o mundo. Opção `ShowKeyHints`.
- **Raio-x:** ícones próprios (drone, estação, entregas, energia, crítico, aviso), no estilo hexagonal do HUD, incluídos em `icons/`.

## 0.6.1
- **Raio-x:** painel redesenhado no estilo do HUD do jogo (caixa escura com borda branca, fonte do jogo), com indicadores por ícone (drones, estações, entregas, energia) e problemas em linhas curtas. Energia só aparece quando há estação de drones. Ícones personalizáveis por PNG na pasta `icons/`.

## 0.6.0
- **Pilhas (novo módulo, fase 1):** itens iguais empilham até 250 por espaço (`StackSize`) na mochila e nos baús. O número da pilha aparece no canto do espaço; clicar numa pilha dentro da janela de baú move a pilha inteira (Shift continua movendo todos do tipo). Características genéticas, sequências de DNA e plantas de projeto só empilham com cópias idênticas.
- **Correção de segurança:** ao carregar o save, o jogo cortava a lista de itens de um inventário em 8000 partes; a leitura agora não tem limite.
- Guardar rápido e depositar passam a calcular o espaço livre por pilha.
- Aviso quando outro mod de empilhamento está instalado.

## 0.5.1
- **Núcleo:** dois raios. `PullRange` (padrão 200 m) para construir e craftar puxando dos baús; guardar (K) usa `StoreRangePercent` desse raio (padrão 50%, ou seja, 100 m). A opção `Range` deixou de existir.

## 0.5.0
- **Raio-x da logística (novo módulo):** a tecla N abre um painel com drones (voando e nas estações), entregas por estado, baús com pedido/oferta e energia, e aponta a causa dos problemas: sem estação de drones, sem energia, item pedido que ninguém oferece, fornecedores vazios, entregas sem drone livre e baús de oferta cheios do que ninguém pede. Os baús envolvidos ganham marcadores coloridos no mundo. Disponível no jogo solo e para o anfitrião.

## 0.4.1
- **Busca:** a lista de sugestões aparece logo abaixo da caixa de texto do jogo (antes cobria a caixa), em qualquer resolução.

## 0.4.0
- **Busca:** caixa de busca. Sem janela aberta, a tecla J abre um campo para digitar o nome do item, com lista de sugestões (ignora maiúsculas e acentos) e quantidade guardada nos baús. Enter procura o primeiro, clique escolhe, Esc cancela.

## 0.3.1
- **Núcleo:** raio padrão de 40 m (antes 20 m).
- **Armazém:** quando não há baú no alcance, o aviso mostra a distância do mais próximo.
- **Busca:** no menu de construção ou numa bancada, J sobre a receita procura os ingredientes que faltam na mochila. Marcadores com vários itens por baú.
- **Textos:** modelos de tradução movidos para `lang/templates`; modelos antigos gravados por engano em `lang/` são removidos.

## 0.3.0
- **Busca:** "onde está meu item?". Com uma janela aberta, J sobre um item marca os baús que o têm, com ícone, quantidade e distância, visíveis através das paredes.

## 0.2.1
- **Armazém:** com a janela de um baú aberta, a tecla K deposita nele só os itens que combinam (substitui o Container Auto Deposit, sem a trava global).

## 0.2.0
- Nome definitivo: **Wardens Logistics** (identificador `wardenslogistics.theplanetcrafter`).

## 0.1.3
- Rastreamento detalhado do fluxo de construção no log (com `DebugLog = true`).

## 0.1.2
- **Núcleo:** baús construídos (que usam o componente de rede do jogo) passam a ser reconhecidos.

## 0.1.1
- Textos em português, com suporte a outros idiomas.
- "Puxar dos baús" fica inativo no modo criativo.
- Diagnóstico no log quando nenhum baú é encontrado.

## 0.1.0
- Primeira versão: índice de baús compartilhado, guardar rápido (K) e construir/craftar puxando dos baús.
