# Roteiro — Wardens Logistics

## Objetivo

Juntar num mod só o que hoje está espalhado em uns 12 mods de armazenamento e
logística do Planet Crafter, corrigir os problemas encontrados neles (multiplayer,
desempenho, teclas em conflito, baús de outros mods ignorados) e acrescentar o que
nenhum faz: entender e planejar a base — diagnóstico da logística de drones,
assistente de terraformação e registro da evolução do planeta.

Identidade: os Wardens foram uma civilização avançada; o mod é tecnologia Warden
aplicada à sua base.

Página no Nexus: https://www.nexusmods.com/planetcrafter/mods/269

## Estado (0.90.0, beta pública)

| Módulo | Situação |
|---|---|
| Núcleo: índice de baús | ✅ testado |
| Armazém: guardar (K), depositar no baú aberto, construir puxando dos baús | ✅ testado |
| Busca: mouse, receita, caixa de busca (J) | ✅ testado |
| Raio-x: painel (N) | ✅ testado |
| Pilhas fase 1: mochila e baús | ✅ testado (inclui salvar/carregar) |
| Atalhos no canto · Raio-x detalhado (Ctrl+N) | 🧪 a testar |
| Pilhas fases 2 a 4: máquinas, drones, foguetes | 🧪 a testar |
| Etiquetar automático · buffer · copiar logística | 🧪 a testar |
| Rotas dos drones · produção por minuto · assistente de terraformação · timelapse | 🧪 a testar |
| Próximo desbloqueio acima da barra de vida (0.11.11) | 🧪 a testar |
| 0.11.0: dividir pilhas · desinstalação segura · checagem multiplayer · aba Ajustes · buffer por lista · drone devolve item · aba Estoque · alertas · planejador · timelapse por marco · mirar no baú | 🧪 a testar |

## Caminho até a 1.0 (revisto depois da quinta auditoria)

O escopo atual já basta para a 1.0. A partir daqui: **sem funções novas grandes**; só
estabilização, testes no jogo e correções de problemas reais. Mod de qualidade de vida
para o Planet Crafter, não um sistema industrial.

| Versão | Conteúdo |
|---|---|
| 0.11.1 a 0.11.4 | Correções das quatro primeiras auditorias (feito) |
| 0.11.5 a 0.11.11 | Ajustes de uso: pilhas de convidado, cliques da janela, assistente de terraformação, próximo desbloqueio na tela (feito) |
| 0.11.12 | Correções da quinta auditoria: proteção do save por sessão, migração de arquivos antigos, buffers ao conectar, capacidade dos drones para DNA, sugestões sem contagem dupla |
| 0.11.13 a 0.11.16 | Relatos do Nexus e testes: estação de drones, mochila "cheia", planejador por ritmo da etapa, tecla da Central, atualizar máquinas, Shift+clique (feito) |
| **0.90.0** | **Beta pública** (lê-se "0.9"): compatível com a atualização do jogo de dezembro, mecanismos da DLC tóxica, correções do equilíbrio e do nome automático |
| 0.91, 0.92… | Correções dos relatos da beta (solo e multiplayer) |
| 1.0.0-rc | Instalação (manual e Vortex), atualização, desinstalação, multiplayer e saves validados |
| 1.0.0 | Escopo atual consolidado e documentado |
| 1.x | Compatibilidade com atualizações do jogo e pequenas melhorias |

Fora do compromisso da 1.0 (talvez depois, se fizer falta de verdade): estoque
mínimo/máximo e reservas, setores de logística, planejador de cadeias de produção,
estratégias alternativas no assistente de terraformação, crafting transacional.

### Princípios

1. O save do jogador vale mais que qualquer função.
2. Simples antes de sofisticado; usar o que o jogo já oferece.
3. Mudar só o necessário no jogo; uma falha fica isolada na própria função.
4. Problemas reais antes de problemas hipotéticos.
5. Manutenível por uma pessoa só.

Perguntas para cada mudança e auditoria: pode corromper o save? Perder ou duplicar
itens? Travar o jogo? Quebrar o multiplayer? Complicar a manutenção à toa?

### Checklist da 1.0

- Segurança: riscos do SaveGuard corrigidos · inventários grandes carregam inteiros · falha de compatibilidade não estraga save · desinstalação testada · atualização de versões antigas testada
- Funcionamento: pilhas e transferências · construir com os baús e guardar rápido · drones e buffers · assistente de terraformação · próximo desbloqueio e Central Warden
- Multiplayer: anfitrião e convidado com o mod · convidado sem o mod · versões diferentes · desconectar e reconectar
- Distribuição: instalação manual e Vortex · versões do jogo suportadas · limitações e conflitos conhecidos · textos em português e inglês revisados · uma rodada pública de testes

## Rodadas até a 1.0 (A a G implementadas; falta testar)

| Rodada | Conteúdo |
|---|---|
| A | Pilhas fase 2: máquinas (extratores, geradores, autocrafters, cultivadores, biodomos, colmeias, desintegrador, otimizador) |
| B | Pilhas fase 3: drones e logística respeitando pilhas · Pilhas fase 4: foguetes de troca, depósitos interplanetários, veículos |
| C | Armazém: etiquetar baú automaticamente · baú buffer · copiar configuração de logística entre baús |
| D | Raio-x: rotas dos drones · produção por minuto de cada item |
| E | Assistente de terraformação (aba do Ctrl+N antes da aba de drones) |
| F | Timelapse da terraformação |
| G | Progressão (desbloqueio das funções ao longo do jogo) — implementada na 0.10.0 |
| — | Beta pública no Nexus quando A e B estiverem testadas |
| 1.0 | Teste em multiplayer e em base grande, compatibilidade com mods populares |

Pendente para a 1.0: teste em multiplayer (todos com o mod),
teste de desempenho em base grande, compatibilidade (Containers Plus, Storage Display,
Auto-Logistics, Storage Buffer), compilação pelo Visual Studio no Windows.

## Progressão (rodada G, confirmada)

As funções são tecnologia Warden "redescoberta" aos poucos. Uma opção na configuração
desliga a progressão e libera tudo desde o início.

| Fase do jogo | Libera |
|---|---|
| Início | Guardar (K), depositar, busca (J), assistente de terraformação, timelapse |
| Primeiros baús construídos | Construir puxando dos baús |
| Progressão de pilhas | Tamanho da pilha cresce com a terraformação (ex.: 25 → 100 → 250) |
| Estação de drones desbloqueada | Raio-x, rotas, produção por minuto, baú buffer, copiar logística |

## Depois da 1.0

Ideias que cabem no escopo: ver oferta/pedido ao mirar num baú, abrir baús à
distância, conteúdo visível por fora do baú.

Próximo mod da série: suíte de qualidade de vida (jetpack, mineração automática,
lanterna e afins) com uma configuração só.
