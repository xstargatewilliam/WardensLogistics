# Quinta auditoria (0.11.11) — respostas

Auditoria sobre o commit `95a3c06`. Correções na 0.11.12. Cada item foi conferido no
código antes de mudar; o que é escolha de projeto ou depende de teste no jogo está marcado.

## Corrigidos

| ID | Achado | O que mudou |
|---|---|---|
| WL-066 | SaveGuard olhava só o tamanho atual: tirar itens de um inventário cortado liberava o salvamento; erro na conferência deixava salvar | Estado por sessão em `Core/Pure/SaveIntegrity.cs` (não conferido, íntegro, suspeito). A conferência roda logo depois de o jogo montar o mundo (`PlanetLoader.HandleDataAfterLoad`) e de novo na verificação de troca de mundo. Suspeita não volta atrás até outro save abrir. Não conferido ou erro na conferência: bloqueia. `AllowUnsafeSaves` continua como liberação explícita para recuperar. Testado em `TestSaveIntegrity` |
| WL-067 | Arquivo antigo (só o nome do save) podia ser herdado por qualquer mundo novo com o mesmo nome | Depois de ler o arquivo antigo, o mod grava o novo (nome + semente) e só então arquiva o antigo como `.migrated`. Só o primeiro mundo aberto depois da atualização herda |
| WL-068 | Conexão de rede começando depois do carregamento apagava os buffers de quem hospeda | Ciclo do mundo separado do ciclo da conexão: troca de save limpa tudo; conectar ou desconectar limpa só a lista que veio de um anfitrião (`Buffer.ReceiveFromHost` / `ForgetRemote`). A lista lida do arquivo do mundo fica |
| WL-069 | Leitura e proteção do save quebradas ao mesmo tempo passariam como falha comum | Ao abrir o mundo sem a leitura do mod, o mod confere se a proteção do salvamento está instalada (`SaveGuard.Installed`, pelo Harmony). Se não estiver, o aviso muda para "não salve; atualize ou remova o mod" |
| WL-070 | Capacidade para drones contava por tipo; DNA, características e projetos só empilham com cópias idênticas | Pedido com algum desses tipos usa o pior caso: um espaço por item (`Stacks.AnyVariableIdentity`) |
| WL-071 | Mesma construção pedida por várias medidas somava construções e energia | Sugestão e Planejador juntam pedidos da mesma construção: vale o maior, e a energia conta uma vez (`Terraform.Merge`). A linha mostra as medidas juntas ("Calor, Pressão: 5 × …") |
| WL-072 | Construção e gerador sugeridos podiam estar liberados mas indisponíveis no planeta | `Terraform.Usable`: liberada e utilizável no planeta atual |
| WL-075 | Máquina construída, com energia e sem ritmo ficava para sempre em "ligando" | Depois de 30 s sem ritmo, a medida sai do equilíbrio e aparece "máquinas paradas: confira sementes, insumos ou condições" |
| WL-076 | Conversão direta para `int`; sem tratamento de NaN e infinito | `Balance.SafeCeil` com teto de 999 (a tela mostra "999+": meta inviável no ritmo atual). Testado em `TestBalanceExtremes` |
| WL-077 | Painel do próximo desbloqueio olhava `GetOpenedUi`, que não inclui a Central Warden | Usa `GetHasUiOpen` (o mesmo que a Central marca) |
| WL-078 | Contagem no relógio sem escala | Relógio do jogo: pausado, a contagem para |
| WL-079 | Ícone e texto trocados a cada quadro | Ícone só quando o item muda; texto só quando o tempo mostrado muda. A busca virou uma passada só pelos itens |
| WL-080 | Sem tratamento de erro no painel | Um erro desliga só o painel, com aviso no log |

## Não mudados (escolha de projeto)

| ID | Motivo |
|---|---|
| WL-073, WL-074 | Estratégias alternativas (eficiência por energia, Ti acelerado, econômica) contrariam a interface curta pedida para quem abre o mod do zero. O equilíbrio pela produção por segundo foi escolha do autor. Fica como ideia para depois da 1.0 |
| WL-081 | A linha não quebra de propósito: uma linha só acima da barra de vida. Ajuste de tamanho depois do teste no jogo |
| WL-082 | Estado de negociação por convidado: o anfitrião já ignora pedidos de quem não se apresentou (`WithMod`) e o convidado não empilha sem as regras. Rever se a beta trouxer problema real |
| WL-083 | Limite conhecido do fluxo do jogo; reproduzir em multiplayer antes de mexer |
| Desempenho | Fica para quando houver medida no jogo (princípio 4 do roteiro) |
| Limite de WorldId | Dois mundos com o mesmo nome de save e a mesma semente não se distinguem. O jogo só repete um nome quando o save anterior foi apagado |

## Depende de teste no jogo

- Ordem real entre `HandleDataAfterLoad` e o início da rede (WL-068 deixou de depender dela).
- `GetIsAvailableOnCurrentPlanet` nas construções sem condição de planeta (tratadas como disponíveis).
- Posição e tamanho do próximo desbloqueio em resoluções diferentes.
