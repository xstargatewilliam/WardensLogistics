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
