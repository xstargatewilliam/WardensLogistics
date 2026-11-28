# Resposta à auditoria técnica da 0.11.0

Auditoria estática do commit `0e40d95` (27/11/2026). Cada item foi conferido contra o código
do mod **e** contra o código do próprio jogo (decompilado) antes de mexer. Correções na **0.11.1**.

| ID | Situação | O que foi feito |
|---|---|---|
| WL-001 Consumo sem confirmação | Corrigido em parte | O próprio jogo não espera a confirmação para construir (`CraftManager` e `PlayerBuilder` removem os ingredientes "atirando e esquecendo"), então esperar mudaria o fluxo do jogo. O risco real era outro jogador pegar o item do baú no meio do caminho: a remoção é recusada e a construção sai de graça. Agora, se o servidor recusa, o mod cobra a diferença em outro baú próximo e, por último, na mochila. |
| WL-002 Desintegrador | Sem mudança | A ordem "remove, depois adiciona" é a mesma do jogo original. A capacidade da saída é conferida antes, de forma conservadora (cada ingrediente conta como pilha nova), então a adição não falha por falta de espaço. |
| WL-003 Resgate do drone | Corrigido | A devolução agora espera a resposta: se falhar, o item é destruído como no jogo original, e o drone não fica preso carregando-o. |
| WL-004 Regras parciais no multiplayer | Corrigido | O anfitrião manda todas as regras de inventário (pilha, máquinas, otimizador, foguetes, modo desinstalação); o convidado ignora a configuração local e passa a seguir essas. |
| WL-005 Mensagens sem validação | Corrigido | Pedido de buffer só é aceito de quem se apresentou, para um baú que existe, dentro de um limite de pedidos por segundo. Mensagens de "anfitrião" só valem se vierem do anfitrião. |
| WL-006 Dois mods de pilha ativos | Mantido (decisão de projeto) | O dono do projeto escolheu manter as pilhas do Wardens ativas e pedir para desinstalar o outro mod. Pode ser revisto. |
| WL-007 Desinstalação de um planeta só | Corrigido | A conferência varre todos os inventários do save em memória (todos os planetas, máquinas, foguetes) e avisa inventários com mais de 8000 itens. Convidado é avisado de que só o anfitrião vê tudo. |
| WL-008 Estado entre saves | Corrigido | Registros de inventários, máquinas, foguetes e contagens são apagados antes de carregar cada save. |
| WL-009 Convidado com regras locais | Corrigido | Convidado não empilha até o anfitrião mandar as regras; sem resposta (anfitrião sem o mod), segue a regra original do jogo. A apresentação é reenviada a cada 5 s por 30 s. |
| WL-010 Progressão liberada cedo | Corrigido (bug confirmado) | "Save antigo com pilhas" agora só é reconhecido quando algum baú tem mais itens do que espaços, o que nunca acontece no jogo sem o mod. |
| WL-011 Contagem de pilhas desatualizada | Corrigido | Qualquer entrada, saída ou reordenação de itens apaga a contagem guardada daquele inventário. |
| WL-012 Guardar rápido avisava antes da hora | Corrigido | O aviso sai só depois das respostas do servidor, com o que foi de fato guardado e quantos itens foram recusados. |
| WL-013 Pilha errada | Corrigido | Se o item clicado já não está no inventário, nada é movido. |
| WL-014 Raio-x x buffers | Corrigido | O diagnóstico roda com as mesmas regras dos drones (capacidade por pilha, buffer como fornecedor). |
| WL-015 Gravação dos buffers | Corrigido | Gravação atômica com cópia `.bak` (também na progressão e nas câmeras do timelapse); baús desmontados saem da lista. |
| WL-016 Timelapse sobrescrevendo | Corrigido | A numeração continua do maior número já usado na pasta. |
| WL-017 Travadas no timelapse | Corrigido | Uma câmera por quadro; compressão PNG e gravação em segundo plano; resolução máxima 3840×2160; foto pulada se o disco estiver atrasado. |
| WL-018 PatchAll | Corrigido | Patches aplicados classe por classe. Se o jogo mudar, só a função afetada desliga, com aviso no log e na aba Ajustes. |
| AimInfo desatualizado | Corrigido | O painel compara o conteúdo, não só a quantidade. |
| Alerta perdido no intervalo | Corrigido | A máquina que enche durante o intervalo entre avisos ainda é avisada depois. |
| Carregador de inventário substituído | Mantido | A leitura própria só remove o limite de 8000 itens do jogo; é igual à original no resto e mais segura sem pilhas também. |
| Câmera gravada sem tratamento | Corrigido | Falha de disco não adiciona a câmera e avisa na tela. |
| Limite de 100.000 por pilha | Corrigido | Máximo passa a 1000. |
| Produção sem filtro de planeta, índice incremental | Adiado para a 0.13 | Desempenho, sem risco para o save. |
| Testes automatizados / CI | Limitação | O projeto compila contra DLLs do jogo, que não podem ir para o GitHub; um CI público não consegue compilar. Os testes seguem como roteiro manual (abaixo). |

## Roteiro de teste manual (antes da beta)

1. Pilhas: baú vazio, cheio e com pilhas parciais; clique, Alt+clique, Ctrl+clique, Shift+clique. Contar os itens antes e depois.
2. Construir puxando de baú com dois jogadores tirando do mesmo baú ao mesmo tempo.
3. Desintegrador com a saída quase cheia.
4. Características genéticas e sequências de DNA diferentes não se misturam.
5. Anfitrião sem o mod; versões diferentes; configurações diferentes entre jogadores.
6. Baú de destino desmontado durante a entrega; buffer entre dois buffers (não pode haver vai-e-volta).
7. Inventário com mais de 8000 itens: salvar e carregar.
8. Trocar de save sem fechar o jogo.
9. Desinstalação com bases em mais de um planeta.
10. Base com centenas de baús: FPS com o Raio-x ligado.
11. Timelapse com 4 câmeras; pasta sem permissão.

---

# Resposta à reauditoria da 0.11.1

Reauditoria estática do commit `1b2314c`. Correções na **0.11.2**.

| ID | Situação | O que foi feito |
|---|---|---|
| WL-001 Crafting | Melhorado; limite do jogo | A compensação usa só os baús que estavam ao alcance na hora da construção e a mochila de quem construiu, e é ignorada se o save mudou. A dúvida sobre "lote parcialmente consumido" não procede: no servidor, a remoção por objetos é tudo ou nada (`Inventory.RemoveItems(ReadOnlyCollection)` confere todos antes de tirar qualquer um). Se o ingrediente não existe em lugar nenhum, a construção já aconteceu, como no jogo original, que também não espera a remoção. |
| WL-002 Desintegrador | Mantido; no roteiro de teste | Mesma ordem do jogo original. |
| WL-019 Patches dependentes | Corrigido | Patches agrupados em módulos. Se qualquer peça das pilhas falhar, as pilhas inteiras desligam (as peças que carregaram passam a seguir a regra original). Se "tem o ingrediente?" ou "tirar o ingrediente" falhar, "puxar dos baús" desliga inteiro. |
| WL-020 Foguetes com regra local | Corrigido (bug confirmado) | O carrinho usa a regra efetiva (a do anfitrião). |
| WL-021 Modo desinstalação incompleto | Corrigido (bug confirmado) | Capacidade virtual dos drones e carrinho dos foguetes voltam à regra original no modo desinstalação. |
| WL-022 Reduzir pilhas sem aviso | Corrigido | Na aba Ajustes, diminuir a pilha ou desligar pilhas (geral, máquinas, otimizador, foguetes) conta os inventários que ficariam acima da capacidade e pede confirmação. Editar o arquivo `.cfg` à mão continua sem essa conferência. |
| WL-023 "Seguro" sem dados | Corrigido | Três estados: seguro (save inteiro conferido), inseguro (lista) e "não deu para conferir" (dados indisponíveis ou convidado). |
| WL-024 K repetido | Corrigido | Uma leva por vez; leva sem resposta encerra depois de 8 s. Mesmo antes, não havia duplicação: o servidor recusa transferir um item que já saiu da mochila. |
| WL-025 Compensação fora da sessão | Corrigido | Ver WL-001. |
| WL-026 Baú parava com espaço | Corrigido (bug confirmado) | Sem espaço livre, o baú só "pede" os itens que ainda cabem nas pilhas abertas, e a capacidade é calculada sobre esses. Ferro 100/250 + titânio 250/250 → recebe até 150 ferros e para de pedir titânio. |
| WL-027 Buffer do convidado | Corrigido | O convidado não muda a própria lista: pede e espera a lista oficial, que o anfitrião devolve mesmo quando recusa. A oferta normal configurada pelo jogador num buffer continua valendo: é escolha dele. |
| WL-028 Câmera ressuscitando | Corrigido (bug confirmado) | Remover a câmera apaga também o `.bak`. |
| WL-029 Backup com conteúdo inválido | Corrigido | A leitura confere o conteúdo (número, lista de números, 8 números da câmera) e usa o `.bak` se o principal estiver inválido. |
| WL-030 Fotos pendentes | Corrigido | A gravação nunca sobrescreve: se o nome existe, usa o próximo número livre. |
| WL-031 Recursos gráficos | Corrigido | Textura e câmera destruídas ao trocar de resolução e ao descarregar. |
| WL-032 Progressão migrada não gravada | Corrigido (bug confirmado) | Gravada no momento da migração. |
| WL-033 Mochila O(n²) | Corrigido | Conta uma vez e atualiza a cada item retirado. |
| WL-006 Política de compatibilidade | Mantido | Decisão do dono do projeto. |
| Índice de estoque central, outros gargalos | 0.13 | Desempenho, sem risco ao save. |
| Testes automatizados | Feito | `tests/`: 22 testes das regras puras (matemática das pilhas, incluindo conservação de itens e comparação com a versão antiga; mensagens de rede; limite de pedidos; numeração do timelapse; gravação atômica e recuperação pelo `.bak`). Rodam com `dotnet run` na pasta `tests` e no GitHub Actions a cada envio, sem nenhuma DLL do jogo. |

---

# Resposta à terceira auditoria (0.11.2)

Auditoria estática do commit `ca3df71`. Correções na **0.11.3**.

| ID | Situação | O que foi feito |
|---|---|---|
| WL-034 Lista de baús compartilhada | Corrigido (bug confirmado) | A operação guarda uma cópia da lista de baús; `Nearby()` reaproveita a lista dela. |
| WL-035 Desintegrador no modo desinstalação | Corrigido (bug confirmado) | No modo desinstalação, volta à lógica original do jogo (espaços físicos). |
| WL-036 Reserva por tipo | Corrigido | A capacidade dada à logística agora é segura para qualquer mistura de tipos: `livres × pilha − tipos × (pilha − 1)`, e no mínimo `livres`. Provado por teste com 40 mil distribuições, incluindo a adversária (1 espaço, ferro e titânio → 1 item por vez). |
| WL-037 Falha na leitura do save | Corrigido | A leitura do save é um módulo próprio: se o patch não carregar, as pilhas desligam e um aviso forte aparece toda vez que um mundo abre, pedindo para não salvar. |
| WL-038 Versões incompatíveis | Corrigido | As regras têm número de formato. Se o anfitrião manda pilha acima do máximo do convidado ou um formato mais novo, o convidado não empilha nesta partida e é avisado. |
| WL-039 Cache "itens que cabem" | Corrigido (bug confirmado) | Qualquer mudança no inventário apaga as duas contagens guardadas. |
| WL-040 Progressão encolhendo pilhas | Corrigido | Com a progressão desligada, o tamanho em uso vira o piso; ligá-la depois não encolhe nada. A confirmação de Ajustes passa a contar todos os inventários com mais itens que espaços (não só os já classificados) e avisa quando não dá para conferir. |
| WL-041 Leva expirada | Corrigido | Leva que passa do tempo limite é marcada como expirada; respostas tardias vão só para o log. |
| WL-042 Sessão na desconexão | Corrigido | Desconectar também invalida respostas pendentes. |
| WL-043 Progressão gravada por convidado | Corrigido (bug confirmado) | Só solo/anfitrião grava. |
| WL-044 Raio-x por par baú + item | Corrigido | Cada baú só conta como "esperando" os itens que ainda cabem nele; entrega em andamento não esconde mais "fornecedor vazio". |
| WL-045 .bak substituído por arquivo ruim | Corrigido (bug confirmado) | Se o principal está inválido, ele é trocado sem tocar no último `.bak` bom. Testado. |
| WL-046 Câmera com valores absurdos | Corrigido | NaN, infinito, quaternion nulo e campo de visão fora de 1–179 são recusados; quaternion é normalizado. Testado. |
| WL-047 DNA sem traços carregados | Corrigido (bug confirmado) | Enquanto os traços não aparecem, cada sequência fica sozinha (identidade pelo id). |
| WL-048 Resposta acima do limite | Corrigido | Pedido acima do limite não recebe resposta. |
| Teste de conservação | Corrigido (o teste era fraco) | Agora acompanha a identidade de cada item: os que ficam e os que saem são os originais, cada um uma vez, e a retirada é mínima. |
| CI no Windows | Feito | Os testes rodam em Ubuntu e Windows. |
| `GetSize` e patches genéricos | Mantido, com limite | O tamanho "virtual" só vale dentro do gerente de logística do jogo, no anfitrião, durante a conta das entregas. Trocar por transpilers fica para depois dos testes no jogo. |
| Índice central de estoque, matriz de dependências completa | 0.13 | Desempenho e arquitetura. |

---

# Resposta à quarta auditoria (0.11.3)

Auditoria estática do commit `5597abe`. Correções na **0.11.4**. Esta é a última rodada só de código da série 0.11 (recomendação da própria auditoria): o próximo passo é testar no jogo.

| ID | Situação | O que foi feito |
|---|---|---|
| WL-049 Sessão mudando a cada segundo | Corrigido (regressão confirmada) | A sessão só muda na passagem de conectado para desconectado e ao carregar um save. |
| WL-050 Proteção do save tarde demais | Corrigido | Não dá para impedir a leitura que já aconteceu, mas dá para impedir que ela vire permanente: se a leitura própria não carregou e algum inventário está no limite de 8000 do jogo, o mod bloqueia o salvamento (inclusive o automático) e avisa. O arquivo em disco continua inteiro. A proteção fica fora do módulo de pilhas, para funcionar justamente quando ele falha. Opção `AllowUnsafeSaves` para quem quiser salvar mesmo assim. |
| WL-051 Baú acima da capacidade recebendo entregas | Corrigido (bug confirmado) | Acima da capacidade nada entra, nem nas pilhas abertas: vale para a conta dos drones, o filtro de itens que cabem, o "está cheio?" e o planejador do guardar rápido. Testado. |
| WL-052 Mochila do convidado | Corrigido (bug confirmado) | As mochilas de todos os jogadores são registradas quando o jogo as liga, inclusive no anfitrião. |
| WL-053 Negociação unilateral | Corrigido | A apresentação do convidado informa o formato das regras e se as pilhas dele carregaram inteiras; o convidado que não aceita as regras avisa o anfitrião. |
| WL-054 Reflexão em inicializador estático | Corrigido (risco confirmado) | Todos os campos privados do jogo passaram para `Core/GameFields.cs`, com acesso protegido: campo sumido não derruba nenhuma classe e desliga o módulo dependente. A invalidação, que roda em toda entrada e saída de item do jogo, nunca lança exceção. |
| WL-055 Fórmula conservadora demais | Corrigido | Fórmula exata sugerida pela auditoria, provada: o pior caso para C itens de k tipos ocupa k + floor((C − k) / pilha) espaços. Dois testes: nenhuma mistura estoura (40 mil casos) e um item a mais já pode estourar (a fórmula é a maior possível). 2 espaços e 2 tipos: 251. |
| WL-056 Referências inválidas no save | Corrigido | O carregador conta referências a objetos inexistentes e repetidas e registra no log, sem mudar nada (o jogo original faz o mesmo em silêncio). |
| WL-057 Pacote com DLL velha | Corrigido | `package.sh` compila, confere que a DLL contém a versão do código e roda os testes antes de montar o zip. |
| WL-058 Projeto do Visual Studio | Corrigido | Referências de imagem, física e entrada antiga adicionadas (mesmo conjunto do `build.sh`). |
| WL-059 Progressão do save anterior | Corrigido | Ao sair de um mundo o estado é apagado, e a conferência roda no primeiro instante do próximo. |
| WL-060 Tempo limite do K | Corrigido | Conferido a cada quadro. |
| WL-061 Protocolo permissivo | Corrigido | Versão só com caracteres comuns; campos liga/desliga só "0" ou "1"; formato inválido é incompatível. Testado. |
| WL-062 Buffers entre partidas | Corrigido | A lista é apagada ao trocar de partida; o anfitrião recarrega do arquivo. |
| WL-063 Máquinas ainda não registradas | Limitação | Máquinas de outros planetas só são classificadas quando aparecem no mundo; a confirmação de Ajustes conta todos os inventários acima da capacidade para pilhas em geral. |
| WL-064 PNG incompleto | Corrigido | Falha no meio da gravação apaga o arquivo parcial. |
| WL-065 Arquivos pelo nome do save | Corrigido | Buffers e progressão usam nome do save + semente do mundo; arquivos antigos (só nome) são lidos uma vez e regravados. |
| Negociação completa (ACK/RESYNC), `SessionManager`, `CapacityService` | 0.12/0.13 | Depois dos testes no jogo. |
