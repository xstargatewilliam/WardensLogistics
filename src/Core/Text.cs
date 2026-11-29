using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;

namespace WardensLogistics.Core
{
    /// <summary>
    /// Textos da suíte em vários idiomas.
    ///
    /// - Idioma: o mesmo do jogo (Language = auto) ou um escolhido na configuração,
    ///   usando os identificadores do jogo: portuguese, english, spanish, french, german,
    ///   italian, polish, russian, japanese, korean, schinese, tchinese, turk.
    /// - Português e inglês vêm embutidos.
    /// - Traduções extras (ou ajustes) entram por arquivo, sem recompilar:
    ///   BepInEx/plugins/WardensLogistics/lang/&lt;idioma&gt;.txt, linhas "chave = texto".
    /// - Modelos com todos os textos atuais ficam em lang/templates/ e são regravados a
    ///   cada abertura do jogo; eles não são lidos como tradução. Para traduzir, copie um
    ///   modelo para a pasta lang/ com o nome do idioma.
    /// - Texto que falta num idioma cai para o inglês e, por fim, para a própria chave.
    /// </summary>
    internal static class Text
    {
        public const string Fallback = "english";

        // Cabeçalho que versões 0.1.x–0.3.0 gravavam nos modelos dentro de lang/ (lidos por engano).
        private static readonly string[] OldGeneratedHeaders =
        {
            "# Logistics Suite — translation file",
            "# Wardens Logistics — translation file",
        };

        private static readonly Dictionary<string, Dictionary<string, string>> BuiltIn =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["portuguese"] = new Dictionary<string, string>
                {
                    ["store.no_containers"] = "Nenhum baú por perto",
                    ["store.out_of_range"] = "Nenhum baú a até {0} m (o mais perto está a {1} m)",
                    ["store.nothing"] = "Nada para guardar nos baús próximos",
                    ["store.item"] = "{0} x{1} guardado(s)",
                    ["deposit.nothing"] = "Nenhum item da mochila combina com este baú",
                    ["find.hover_first"] = "Passe o mouse sobre um item e aperte {0}",
                    ["find.none"] = "{0}: não está em nenhum baú",
                    ["find.result"] = "{0}: {1} em {2} baú(s)",
                    ["find.recipe"] = "Ingredientes para {0}:",
                    ["find.close_to_see"] = "Feche a janela para ver os baús marcados",
                    ["search.title"] = "Buscar item: digite o nome · Enter procura o 1º · clique para escolher · Esc cancela",
                    ["search.empty"] = "Nenhum item com esse nome",
                    ["search.in_containers"] = "{0} nos baús",
                    ["search.none_stored"] = "nenhum nos baús",
                    ["pull.on"] = "Puxar dos baús: LIGADO",
                    ["pull.off"] = "Puxar dos baús: DESLIGADO",
                    ["prog.locked"] = "Tecnologia Warden ainda não redescoberta. Libera {0}",
                    ["prog.when_pull"] = "quando você construir o primeiro baú",
                    ["prog.when_logistics"] = "quando a estação de drones for liberada",
                    ["prog.unlocked"] = "Tecnologia Warden redescoberta: {0}",
                    ["prog.f_pull"] = "construir puxando dos baús",
                    ["prog.f_logistics"] = "Raio-x, rotas, produção, baú buffer e copiar logística",
                    ["prog.stack_up"] = "Tecnologia Warden: pilhas agora de {0}",
                    ["prog.tab_locked"] = "Disponível {0}.",
                    ["w.tab.stock"] = "Estoque",
                    ["net.incompatible"] = "Wardens Logistics do anfitrião ({0}) usa regras que esta versão ({1}) não segue com segurança. Pilhas desligadas para você nesta partida; atualizem para a mesma versão",
                    ["store.timeout"] = "O servidor demorou a responder; a leva anterior foi encerrada",
                    ["set.unknown_impact"] = "Não deu para conferir os inventários agora.",
                    ["save.loader_broken"] = "ATENÇÃO: o Wardens Logistics não conseguiu proteger a leitura do save (o jogo mudou). Se algum inventário tinha mais de 8000 itens, o mod vai impedir o salvamento para o arquivo em disco continuar inteiro. Aguarde uma atualização do mod",
                    ["save.blocked"] = "Salvamento bloqueado pelo Wardens Logistics: um inventário grande não foi lido inteiro. Seu save em disco está intacto; aguarde uma atualização do mod",
                    ["net.guest_rejected"] = "Um convidado não consegue seguir as regras de pilhas desta partida (versão {0}). Para ele, as pilhas ficam desligadas",
                    ["net.guest_broken"] = "Um convidado está com as pilhas desligadas (o Wardens Logistics dele não carregou inteiro). Atualizem o mod",
                    ["un.unverified"] = "Não deu para conferir tudo ainda. Espere o mundo carregar e tente de novo.",
                    ["set.shrink_warn"] = "{0} inventários ficam acima da capacidade e param de receber itens (nada é apagado).",
                    ["set.confirm"] = "Aplicar mesmo assim",
                    ["set.cancel"] = "Cancelar",
                    ["store.busy"] = "Ainda guardando a leva anterior...",
                    ["tools.buffer_sent"] = "Pedido enviado ao anfitrião",
                    ["tl.disk_error"] = "Timelapse: não deu para gravar a câmera no disco (pasta sem permissão ou disco cheio)",
                    ["un.guest"] = "Como convidado, você não vê todos os inventários. Peça ao anfitrião para conferir.",
                    ["store.refused"] = "{0} item(ns) não foram guardados: o baú encheu ou outro jogador mexeu nele",
                    ["un.other_inv"] = "{0} outros inventários acima da capacidade (máquinas, foguetes, outros planetas): {1} itens a mais.",
                    ["un.big"] = "{0} inventários com mais de 8000 itens: sem o mod, o jogo não os carrega inteiros.",
                    ["set.patch_failed"] = "Desligado porque o jogo mudou: {0}",
                    ["w.tab.settings"] = "Ajustes",
                    ["legend.move_half"] = "metade",
                    ["legend.move_one"] = "um item",
                    ["legend.buffer_on"] = "buffer (ligado)",
                    ["tl.added"] = "Timelapse: câmera {0} gravada (foto a cada {1} min)",
                    ["tl.removed"] = "Timelapse: última câmera removida (restam {0})",
                    ["tl.max"] = "Timelapse: máximo de {0} câmeras. Ctrl+Shift+T remove a última",
                    ["net.client_without"] = "Um jogador entrou sem o Wardens Logistics. Pilhas e baús podem aparecer errados para ele",
                    ["net.host_without"] = "O anfitrião não tem o Wardens Logistics. Pilhas e funções de logística não vão funcionar aqui",
                    ["net.version_mismatch"] = "Wardens Logistics em versões diferentes: convidado {0}, anfitrião {1}. Atualizem para a mesma",
                    ["alert.energy"] = "Energia insuficiente: máquinas estão parando",
                    ["alert.machine_full"] = "{0} máquina parada: inventário cheio ({1})",
                    ["alert.machines_full"] = "{0} máquinas paradas: inventário cheio (ex.: {1})",
                    ["alert.logistics"] = "Logística: {0}. Aperte Ctrl+{1} para ver como resolver",
                    ["aim.stacked"] = "{0} itens  ·  {1}/{2} espaços",
                    ["aim.plain"] = "{0}/{1} itens",
                    ["aim.demand"] = "Pede",
                    ["aim.supply"] = "Oferece",
                    ["aim.priority"] = "Prioridade {0}",
                    ["stock.title"] = "Estoque da base",
                    ["stock.summary"] = "{0} itens · {1} tipos · {2} baús",
                    ["stock.none"] = "Nenhum item nos baús.",
                    ["stock.col_total"] = "Total",
                    ["stock.col_containers"] = "Baús",
                    ["stock.col_nearest"] = "Mais perto",
                    ["stock.unnamed"] = "Baú sem nome",
                    ["stock.mark"] = "Marcar",
                    ["plan.title"] = "Planejador",
                    ["plan.target"] = "Próximo desbloqueio em:",
                    ["plan.on_time"] = "{0}: no prazo ({1})",
                    ["plan.need"] = "{0}: <b>{1} × {2}</b>",
                    ["plan.nothing"] = "Nada para planejar.",
                    ["plan.energy_ok"] = "Energia: ok.",
                    ["set.intro"] = "As mudanças valem na hora.",
                    ["set.on"] = "Ligado",
                    ["set.off"] = "Desligado",
                    ["set.press_key"] = "Aperte a tecla...",
                    ["set.clear"] = "Limpar",
                    ["set.file_only"] = "(no arquivo .cfg)",
                    ["un.title"] = "Desinstalar",
                    ["un.explain"] = "Antes de remover o mod: ligue o modo abaixo, esvazie o que aparecer na lista e salve o jogo.",
                    ["un.mode_off"] = "Ligar modo desinstalação",
                    ["un.mode_on"] = "Modo desinstalação ligado",
                    ["un.mode_off_d"] = "Impede que entrem itens em inventários acima da capacidade original.",
                    ["un.mode_on_d"] = "Clique para desligar.",
                    ["un.safe"] = "Tudo dentro da capacidade original. Pode remover o mod.",
                    ["un.summary"] = "{0} baús acima da capacidade ({1} itens a mais).",
                    ["un.backpack"] = "Mochila: {0} itens a mais.",
                    ["un.mark"] = "Marcar esses baús no mundo",
                    ["un.row"] = "{0} itens em {1} espaços  ·  sobram {2}",
                    ["w.title"] = "Central Warden",
                    ["tl.set"] = "Timelapse: câmera gravada (foto a cada {0} min)",
                    ["tl.first"] = "Timelapse: fotos em {0}",
                    ["legend.timelapse"] = "timelapse",
                    ["w.tab.terraform"] = "Terraformação",
                    ["w.tab.production"] = "Produção",
                    ["w.tab.drones"] = "Drones",
                    ["tf.loading"] = "Carregando o planeta...",
                    ["tf.suggestion"] = "Sugestão",
                    ["tf.balance"] = "Para tudo subir no ritmo de {0} ({1}), construa:",
                    ["tf.balanced"] = "Tudo subindo no mesmo ritmo.",
                    ["tf.energy_ok"] = "Energia: ok (sobra {0}).",
                    ["tf.energy_more"] = "Energia: antes, construa <b>{0} × {1}</b>.",
                    ["tf.energy_no_gen"] = "Energia: vai ficar em {0} e ainda não há gerador liberado.",
                    ["tf.energy_short"] = "Sem energia: máquinas paradas. Construa <b>{0} × {1}</b>.",
                    ["tf.waiting"] = "Máquinas novas ligando; o ritmo aparece em instantes.",
                    ["tf.units"] = "Medidas",
                    ["tf.col_unit"] = "Medida",
                    ["tf.col_value"] = "Valor",
                    ["tf.col_rate"] = "Ritmo",
                    ["tf.col_next"] = "Próximo desbloqueio",
                    ["tf.col_eta"] = "Em",
                    ["tf.stopped"] = "parado",
                    ["tf.and_more"] = "{0} e mais {1}",
                    ["prod.title"] = "Produção das máquinas",
                    ["prod.explain"] = "Média dos últimos {1} min · medindo há {0}",
                    ["prod.none"] = "Nenhuma máquina produziu ainda. Volte em alguns minutos.",
                    ["prod.host_only"] = "Só para quem hospeda a partida.",
                    ["prod.col_rate"] = "Por minuto",
                    ["prod.col_hour"] = "Por hora",
                    ["xray.title"] = "Raio-x da logística",
                    ["xray.host_only"] = "Só para quem hospeda a partida",
                    ["xray.ok"] = "Logística em ordem",
                    ["xray.more"] = "+{0} problemas",
                    ["xray.container"] = "baú",
                    ["xray.s.no_station"] = "Sem estação de drones",
                    ["xray.s.no_energy"] = "Energia insuficiente",
                    ["xray.s.no_supplier"] = "{0} · ninguém oferece",
                    ["xray.s.supplier_empty"] = "{0} · fornecedores vazios",
                    ["xray.s.need_drones"] = "{0} entregas sem drone",
                    ["xray.s.supply_full"] = "{0} encalhado · {1} cheio",
                    ["legend.store"] = "guardar",
                    ["legend.find"] = "buscar",
                    ["legend.xray"] = "raio-x",
                    ["legend.xray_detail"] = "central",
                    ["legend.deposit"] = "depositar",
                    ["legend.click"] = "Clique",
                    ["legend.move_stack"] = "mover pilha",
                    ["legend.move_all"] = "mover tudo",
                    ["legend.where"] = "onde está",
                    ["legend.ingredients"] = "ingredientes",
                    ["legend.buffer"] = "buffer",
                    ["legend.copy_logistics"] = "copiar/colar logística",
                    ["tools.copied"] = "Logística copiada: {0} pedidos, {1} ofertas",
                    ["tools.pasted"] = "Logística colada: {0} pedidos, {1} ofertas",
                    ["tools.nothing_copied"] = "Nada copiado. Abra um baú configurado e use Ctrl+C",
                    ["tools.buffer_on"] = "Modo buffer ligado: este baú pede e também oferece os itens do pedido",
                    ["tools.buffer_off"] = "Modo buffer desligado",
                    ["xray.t.no_station"] = "Nenhuma estação de drones",
                    ["xray.why.no_station"] = "Há baús pedindo itens, mas nenhuma estação de drones.",
                    ["xray.fix.no_station"] = "Construa uma estação de drones e coloque drones nela.",
                    ["xray.t.no_energy"] = "Energia insuficiente",
                    ["xray.why.no_energy"] = "Sem energia suficiente, os drones não voam.",
                    ["xray.fix.no_energy"] = "Construa geradores ou desligue máquinas.",
                    ["xray.t.no_supplier"] = "{0}: ninguém oferece",
                    ["xray.why.no_supplier"] = "{1} baú(s) pedem {0}, mas nenhum oferece.",
                    ["xray.fix.no_supplier"] = "Num baú com {0}, marque {0} como oferta.",
                    ["xray.t.supplier_empty"] = "{0}: fornecedores vazios",
                    ["xray.why.supplier_empty"] = "{1} baú(s) oferecem {0}, mas estão vazios.",
                    ["xray.fix.supplier_empty"] = "Coloque {0} num deles ou ligue uma máquina que o produza.",
                    ["xray.t.need_drones"] = "Entregas sem drone livre",
                    ["xray.why.need_drones"] = "{0} entregas esperando e nenhum drone livre.",
                    ["xray.fix.need_drones"] = "Fabrique mais drones ou construa outra estação perto dos baús.",
                    ["xray.t.supply_full"] = "{0} encalhado",
                    ["xray.why.supply_full"] = "{1} oferece {0}, está cheio e ninguém pede.",
                    ["xray.fix.supply_full"] = "Faça algum baú pedir {0} ou tire {0} da oferta.",
                    ["xray.w.close"] = "Esc ou Ctrl+{0} fecha",
                    ["xray.w.host_only"] = "Só para quem hospeda a partida (ou no jogo solo).",
                    ["xray.w.overview"] = "Visão geral",
                    ["xray.w.drones"] = "Drones",
                    ["xray.w.drones_d"] = "{0} voando · {1} livres",
                    ["xray.w.stations"] = "Estações",
                    ["xray.w.stations_d"] = "Guardam e recarregam os drones.",
                    ["xray.w.tasks"] = "Entregas",
                    ["xray.w.tasks_d"] = "{0} esperando · {1} buscando · {2} entregando",
                    ["xray.w.energy"] = "Energia",
                    ["xray.w.energy_ok"] = "Suficiente.",
                    ["xray.w.energy_low"] = "Insuficiente: drones parados.",
                    ["xray.w.energy_na"] = "Sem estação de drones.",
                    ["xray.w.containers"] = "Baús que pedem: {0} · que oferecem: {1}",
                    ["xray.w.problems"] = "Problemas ({0})",
                    ["xray.w.all_good"] = "Nenhum problema.",
                    ["xray.w.no_logistics"] = "Nenhum baú usa logística. Abra um baú e defina o que ele pede ou oferece.",
                    ["xray.w.why"] = "Por quê:",
                    ["xray.w.fix"] = "Como resolver:",
                    ["xray.w.where"] = "Baús:",
                    ["xray.w.and_more"] = "e mais {0}",
                    ["xray.w.markers_hint"] = "Com o painel ({0}) aberto, esses baús ficam marcados no mundo.",
                    ["xray.w.items"] = "Itens na logística",
                    ["xray.w.no_items"] = "Nenhum item com pedido ou oferta.",
                    ["xray.w.col_item"] = "Item",
                    ["xray.w.col_demand"] = "Pedem",
                    ["xray.w.col_supply"] = "Oferecem",
                    ["xray.w.col_stock"] = "Estoque",
                    ["xray.w.col_delivery"] = "Em entrega",
                    ["xray.w.col_status"] = "Situação",
                    ["xray.w.st_ok"] = "Funcionando",
                    ["xray.w.st_no_supplier"] = "Ninguém oferece",
                    ["xray.w.st_empty"] = "Fornecedores vazios",
                    ["xray.w.st_stuck"] = "Encalhado",
                    ["xray.w.st_idle"] = "Só oferta, sem pedido",
                    ["stack.conflict"] = "Outro mod de empilhamento instalado: {0}. Desinstale-o; dois ao mesmo tempo podem corromper inventários.",
                    ["tf.start"] = "Para começar, construa:",
                    ["tf.balance_line"] = "{0}: <b>{1} × {2}</b>",
                    ["tf.energy_short_any"] = "Sem energia: máquinas paradas. Construa geradores.",
                    ["set.advanced"] = "Mais opções no arquivo BepInEx/config/{0}.cfg",
                    ["cfgs.General"] = "Geral",
                    ["cfgs.Core"] = "Baús",
                    ["cfgs.QuickStore"] = "Guardar rápido",
                    ["cfgs.PullFromContainers"] = "Construir com os baús",
                    ["cfgs.ItemFinder"] = "Buscar item",
                    ["cfgs.LogisticsXRay"] = "Logística",
                    ["cfgs.Stacking"] = "Pilhas",
                    ["cfgs.ContainerTools"] = "Ferramentas de baú",
                    ["cfgs.Timelapse"] = "Timelapse",
                    ["cfg.General.ShowKeyHints"] = "Mostrar atalhos",
                    ["cfg.General.NextUnlockHud"] = "Próximo desbloqueio na tela",
                    ["cfgd.General.NextUnlockHud"] = "Ícone e tempo acima da barra de vida.",
                    ["cfgd.General.ShowKeyHints"] = "Lista de atalhos no canto da tela.",
                    ["cfg.General.UninstallMode"] = "Modo desinstalação",
                    ["cfgd.General.UninstallMode"] = "Use antes de remover o mod (veja Desinstalar, abaixo).",
                    ["cfg.General.AllowUnsafeSaves"] = "Permitir salvar sem proteção",
                    ["cfgd.General.AllowUnsafeSaves"] = "Só se o mod avisar que a proteção do save falhou.",
                    ["cfg.General.Alerts"] = "Avisos na tela",
                    ["cfgd.General.Alerts"] = "Energia baixa, máquinas cheias e logística travada.",
                    ["cfg.General.Progression"] = "Liberar aos poucos",
                    ["cfgd.General.Progression"] = "As funções liberam conforme o jogo avança.",
                    ["cfg.Core.PullRange"] = "Alcance (m)",
                    ["cfgd.Core.PullRange"] = "Distância dos baús usados para construir.",
                    ["cfg.Core.StoreRangePercent"] = "Alcance para guardar (%)",
                    ["cfgd.Core.StoreRangePercent"] = "Em % do alcance acima.",
                    ["cfg.Core.IncludeWorldContainers"] = "Usar caixas do mapa",
                    ["cfgd.Core.IncludeWorldContainers"] = "Além dos baús que você construiu.",
                    ["cfg.QuickStore.Enabled"] = "Guardar rápido",
                    ["cfgd.QuickStore.Enabled"] = "Guarda a mochila nos baús próximos.",
                    ["cfg.QuickStore.Key"] = "Tecla",
                    ["cfg.QuickStore.MatchExistingItems"] = "Onde já tem o item",
                    ["cfg.QuickStore.MatchContainerName"] = "Pelo nome do baú",
                    ["cfgd.QuickStore.MatchContainerName"] = "Ex.: baú chamado 'Ferro'.",
                    ["cfg.QuickStore.DepositIntoOpenContainer"] = "No baú aberto",
                    ["cfgd.QuickStore.DepositIntoOpenContainer"] = "Com um baú aberto, a tecla guarda só nele.",
                    ["cfg.PullFromContainers.Enabled"] = "Construir com os baús",
                    ["cfgd.PullFromContainers.Enabled"] = "Usa ingredientes dos baús próximos.",
                    ["cfg.PullFromContainers.ToggleKey"] = "Tecla liga/desliga",
                    ["cfg.ItemFinder.Enabled"] = "Buscar item",
                    ["cfgd.ItemFinder.Enabled"] = "Mostra em que baús um item está.",
                    ["cfg.ItemFinder.Key"] = "Tecla",
                    ["cfg.ItemFinder.MarkerSeconds"] = "Marcadores (s)",
                    ["cfg.ItemFinder.MaxMarkers"] = "Máximo de marcadores",
                    ["cfg.LogisticsXRay.Enabled"] = "Raio-x da logística",
                    ["cfg.LogisticsXRay.Key"] = "Tecla",
                    ["cfgd.LogisticsXRay.Key"] = "Ctrl + tecla abre esta janela.",
                    ["cfg.LogisticsXRay.DronesReturnItems"] = "Drone devolve item",
                    ["cfgd.LogisticsXRay.DronesReturnItems"] = "Em vez de destruir o que não consegue entregar.",
                    ["cfg.LogisticsXRay.ShowDroneRoutes"] = "Mostrar rotas",
                    ["cfg.Stacking.Enabled"] = "Pilhas",
                    ["cfgd.Stacking.Enabled"] = "Itens iguais num só espaço.",
                    ["cfg.Stacking.StackSize"] = "Tamanho da pilha",
                    ["cfg.Stacking.FontSize"] = "Tamanho do número",
                    ["cfg.Stacking.StackMachines"] = "Nas máquinas",
                    ["cfg.Stacking.StackOptimizer"] = "No otimizador",
                    ["cfg.Stacking.StackRockets"] = "Nos foguetes",
                    ["cfg.ContainerTools.AimInfo"] = "Info ao mirar",
                    ["cfgd.ContainerTools.AimInfo"] = "Conteúdo e logística ao mirar num baú.",
                    ["cfg.ContainerTools.AutoName"] = "Nome automático",
                    ["cfgd.ContainerTools.AutoName"] = "Baú com um só tipo de item ganha o nome dele.",
                    ["cfg.ContainerTools.Buffer"] = "Baú buffer",
                    ["cfgd.ContainerTools.Buffer"] = "Pede e oferece os mesmos itens.",
                    ["cfg.ContainerTools.BufferKey"] = "Tecla do buffer",
                    ["cfg.ContainerTools.CopyLogisticsKey"] = "Copiar logística (Ctrl +)",
                    ["cfg.ContainerTools.PasteLogisticsKey"] = "Colar logística (Ctrl +)",
                    ["cfg.Timelapse.Enabled"] = "Timelapse",
                    ["cfgd.Timelapse.Enabled"] = "Fotos do planeta de um ponto fixo.",
                    ["cfg.Timelapse.SetSpotKey"] = "Gravar câmera (Ctrl +)",
                    ["cfg.Timelapse.IntervalMinutes"] = "Intervalo (min)",
                    ["cfg.Timelapse.PhotoOnMilestones"] = "Foto a cada etapa",
                },
                ["english"] = new Dictionary<string, string>
                {
                    ["store.no_containers"] = "No containers nearby",
                    ["store.out_of_range"] = "No containers within {0} m (nearest is {1} m away)",
                    ["store.nothing"] = "Nothing to store in nearby containers",
                    ["store.item"] = "{0} x{1} stored",
                    ["deposit.nothing"] = "Nothing in your backpack matches this container",
                    ["find.hover_first"] = "Hover an item and press {0}",
                    ["find.none"] = "{0}: not in any container",
                    ["find.result"] = "{0}: {1} in {2} container(s)",
                    ["find.recipe"] = "Ingredients for {0}:",
                    ["find.close_to_see"] = "Close the window to see the marked containers",
                    ["search.title"] = "Find item: type a name · Enter finds the 1st · click to choose · Esc cancels",
                    ["search.empty"] = "No item with that name",
                    ["search.in_containers"] = "{0} in containers",
                    ["search.none_stored"] = "none in containers",
                    ["pull.on"] = "Pull from containers: ON",
                    ["pull.off"] = "Pull from containers: OFF",
                    ["prog.locked"] = "Warden technology not rediscovered yet. Unlocks {0}",
                    ["prog.when_pull"] = "when you build your first container",
                    ["prog.when_logistics"] = "when the drone station is unlocked",
                    ["prog.unlocked"] = "Warden technology rediscovered: {0}",
                    ["prog.f_pull"] = "build from containers",
                    ["prog.f_logistics"] = "X-Ray, routes, production, buffer and copy logistics",
                    ["prog.stack_up"] = "Warden technology: stacks are now {0}",
                    ["prog.tab_locked"] = "Available {0}.",
                    ["w.tab.stock"] = "Stock",
                    ["net.incompatible"] = "The host's Wardens Logistics ({0}) uses rules this version ({1}) cannot follow safely. Stacking is off for you in this game; update to the same version",
                    ["store.timeout"] = "The server took too long to answer; the previous batch was closed",
                    ["set.unknown_impact"] = "Couldn't check the inventories right now.",
                    ["save.loader_broken"] = "WARNING: Wardens Logistics could not protect save loading (the game changed). If an inventory had more than 8000 items, the mod will block saving so the file on disk stays complete. Wait for a mod update",
                    ["save.blocked"] = "Saving blocked by Wardens Logistics: a large inventory was not loaded completely. Your save on disk is intact; wait for a mod update",
                    ["net.guest_rejected"] = "A guest cannot follow this game's stacking rules (version {0}). Stacking is off for them",
                    ["net.guest_broken"] = "A guest has stacking off (their Wardens Logistics did not fully load). Update the mod",
                    ["un.unverified"] = "Couldn't check everything yet. Wait for the world to load and try again.",
                    ["set.shrink_warn"] = "{0} inventories go over capacity and stop receiving items (nothing is deleted).",
                    ["set.confirm"] = "Apply anyway",
                    ["set.cancel"] = "Cancel",
                    ["store.busy"] = "Still storing the previous batch...",
                    ["tools.buffer_sent"] = "Request sent to the host",
                    ["tl.disk_error"] = "Timelapse: could not save the camera to disk (no permission or disk full)",
                    ["un.guest"] = "As a guest you can't see every inventory. Ask the host to check.",
                    ["store.refused"] = "{0} item(s) were not stored: the container filled up or another player changed it",
                    ["un.other_inv"] = "{0} other inventories over capacity (machines, rockets, other planets): {1} extra items.",
                    ["un.big"] = "{0} inventories with more than 8000 items: without the mod, the game does not load them completely.",
                    ["set.patch_failed"] = "Turned off because the game changed: {0}",
                    ["w.tab.settings"] = "Settings",
                    ["legend.move_half"] = "half",
                    ["legend.move_one"] = "one item",
                    ["legend.buffer_on"] = "buffer (on)",
                    ["tl.added"] = "Timelapse: camera {0} saved (photo every {1} min)",
                    ["tl.removed"] = "Timelapse: last camera removed ({0} left)",
                    ["tl.max"] = "Timelapse: {0} cameras at most. Ctrl+Shift+T removes the last one",
                    ["net.client_without"] = "A player joined without Wardens Logistics. Stacks and containers may look wrong for them",
                    ["net.host_without"] = "The host does not have Wardens Logistics. Stacks and logistics features will not work here",
                    ["net.version_mismatch"] = "Wardens Logistics versions differ: guest {0}, host {1}. Update to the same one",
                    ["alert.energy"] = "Not enough energy: machines are stopping",
                    ["alert.machine_full"] = "{0} machine stopped: inventory full ({1})",
                    ["alert.machines_full"] = "{0} machines stopped: inventory full (e.g. {1})",
                    ["alert.logistics"] = "Logistics: {0}. Press Ctrl+{1} to see how to fix it",
                    ["aim.stacked"] = "{0} items  ·  {1}/{2} slots",
                    ["aim.plain"] = "{0}/{1} items",
                    ["aim.demand"] = "Demands",
                    ["aim.supply"] = "Supplies",
                    ["aim.priority"] = "Priority {0}",
                    ["stock.title"] = "Base stock",
                    ["stock.summary"] = "{0} items · {1} types · {2} containers",
                    ["stock.none"] = "No items in containers.",
                    ["stock.col_total"] = "Total",
                    ["stock.col_containers"] = "Containers",
                    ["stock.col_nearest"] = "Nearest",
                    ["stock.unnamed"] = "Unnamed container",
                    ["stock.mark"] = "Mark",
                    ["plan.title"] = "Planner",
                    ["plan.target"] = "Next unlock within:",
                    ["plan.on_time"] = "{0}: on time ({1})",
                    ["plan.need"] = "{0}: <b>{1} × {2}</b>",
                    ["plan.nothing"] = "Nothing to plan.",
                    ["plan.energy_ok"] = "Energy: OK.",
                    ["set.intro"] = "Changes apply immediately.",
                    ["set.on"] = "On",
                    ["set.off"] = "Off",
                    ["set.press_key"] = "Press a key...",
                    ["set.clear"] = "Clear",
                    ["set.file_only"] = "(in the .cfg file)",
                    ["un.title"] = "Uninstall",
                    ["un.explain"] = "Before removing the mod: turn on the mode below, empty what's listed and save the game.",
                    ["un.mode_off"] = "Turn on uninstall mode",
                    ["un.mode_on"] = "Uninstall mode is on",
                    ["un.mode_off_d"] = "Stops items from entering inventories above the original capacity.",
                    ["un.mode_on_d"] = "Click to turn off.",
                    ["un.safe"] = "Everything is within the original capacity. Safe to remove the mod.",
                    ["un.summary"] = "{0} containers over capacity ({1} extra items).",
                    ["un.backpack"] = "Backpack: {0} extra items.",
                    ["un.mark"] = "Mark these containers in the world",
                    ["un.row"] = "{0} items in {1} slots  ·  {2} over",
                    ["w.title"] = "Warden Hub",
                    ["tl.set"] = "Timelapse: camera saved (photo every {0} min)",
                    ["tl.first"] = "Timelapse: photos in {0}",
                    ["legend.timelapse"] = "timelapse",
                    ["w.tab.terraform"] = "Terraforming",
                    ["w.tab.production"] = "Production",
                    ["w.tab.drones"] = "Drones",
                    ["tf.loading"] = "Loading the planet...",
                    ["tf.suggestion"] = "Suggestion",
                    ["tf.balance"] = "To match the pace of {0} ({1}), build:",
                    ["tf.balanced"] = "Everything is rising at the same pace.",
                    ["tf.energy_ok"] = "Energy: OK ({0} spare).",
                    ["tf.energy_more"] = "Energy: first build <b>{0} × {1}</b>.",
                    ["tf.energy_no_gen"] = "Energy: will drop to {0} and no generator is unlocked yet.",
                    ["tf.energy_short"] = "Out of energy: machines are stopped. Build <b>{0} × {1}</b>.",
                    ["tf.waiting"] = "New machines starting up; their pace shows in a moment.",
                    ["tf.units"] = "Measures",
                    ["tf.col_unit"] = "Measure",
                    ["tf.col_value"] = "Value",
                    ["tf.col_rate"] = "Pace",
                    ["tf.col_next"] = "Next unlock",
                    ["tf.col_eta"] = "In",
                    ["tf.stopped"] = "stalled",
                    ["tf.and_more"] = "{0} and {1} more",
                    ["prod.title"] = "Machine production",
                    ["prod.explain"] = "Average of the last {1} min · measuring for {0}",
                    ["prod.none"] = "No machine has produced yet. Check back in a few minutes.",
                    ["prod.host_only"] = "Host only.",
                    ["prod.col_rate"] = "Per minute",
                    ["prod.col_hour"] = "Per hour",
                    ["xray.title"] = "Logistics X-Ray",
                    ["xray.host_only"] = "Host only",
                    ["xray.ok"] = "Logistics running fine",
                    ["xray.more"] = "+{0} problems",
                    ["xray.container"] = "container",
                    ["xray.s.no_station"] = "No drone station",
                    ["xray.s.no_energy"] = "Not enough energy",
                    ["xray.s.no_supplier"] = "{0} · nobody supplies it",
                    ["xray.s.supplier_empty"] = "{0} · suppliers empty",
                    ["xray.s.need_drones"] = "{0} deliveries without a drone",
                    ["xray.s.supply_full"] = "{0} stuck · {1} full",
                    ["legend.store"] = "store",
                    ["legend.find"] = "find",
                    ["legend.xray"] = "X-ray",
                    ["legend.xray_detail"] = "hub",
                    ["legend.deposit"] = "deposit",
                    ["legend.click"] = "Click",
                    ["legend.move_stack"] = "move stack",
                    ["legend.move_all"] = "move all",
                    ["legend.where"] = "find item",
                    ["legend.ingredients"] = "ingredients",
                    ["legend.buffer"] = "buffer",
                    ["legend.copy_logistics"] = "copy/paste logistics",
                    ["tools.copied"] = "Logistics copied: {0} demands, {1} supplies",
                    ["tools.pasted"] = "Logistics pasted: {0} demands, {1} supplies",
                    ["tools.nothing_copied"] = "Nothing copied. Open a configured container and press Ctrl+C",
                    ["tools.buffer_on"] = "Buffer mode on: this container demands and supplies the same items",
                    ["tools.buffer_off"] = "Buffer mode off",
                    ["xray.t.no_station"] = "No drone station",
                    ["xray.why.no_station"] = "Containers are demanding items, but there is no drone station.",
                    ["xray.fix.no_station"] = "Build a drone station and put drones in it.",
                    ["xray.t.no_energy"] = "Not enough energy",
                    ["xray.why.no_energy"] = "Without enough energy, drones do not fly.",
                    ["xray.fix.no_energy"] = "Build generators or turn machines off.",
                    ["xray.t.no_supplier"] = "{0}: nobody supplies it",
                    ["xray.why.no_supplier"] = "{1} container(s) demand {0}, but none supplies it.",
                    ["xray.fix.no_supplier"] = "In a container with {0}, set {0} as supply.",
                    ["xray.t.supplier_empty"] = "{0}: suppliers empty",
                    ["xray.why.supplier_empty"] = "{1} container(s) supply {0}, but they are empty.",
                    ["xray.fix.supplier_empty"] = "Put {0} in one of them or connect a machine that produces it.",
                    ["xray.t.need_drones"] = "Deliveries without a free drone",
                    ["xray.why.need_drones"] = "{0} deliveries waiting and no idle drone.",
                    ["xray.fix.need_drones"] = "Craft more drones or build another station near the containers.",
                    ["xray.t.supply_full"] = "{0} stuck",
                    ["xray.why.supply_full"] = "{1} supplies {0}, is full and nobody demands it.",
                    ["xray.fix.supply_full"] = "Make a container demand {0} or remove {0} from supply.",
                    ["xray.w.close"] = "Esc or Ctrl+{0} closes",
                    ["xray.w.host_only"] = "Host or single player only.",
                    ["xray.w.overview"] = "Overview",
                    ["xray.w.drones"] = "Drones",
                    ["xray.w.drones_d"] = "{0} flying · {1} idle",
                    ["xray.w.stations"] = "Stations",
                    ["xray.w.stations_d"] = "Hold and recharge drones.",
                    ["xray.w.tasks"] = "Deliveries",
                    ["xray.w.tasks_d"] = "{0} waiting · {1} picking up · {2} delivering",
                    ["xray.w.energy"] = "Energy",
                    ["xray.w.energy_ok"] = "Enough.",
                    ["xray.w.energy_low"] = "Too low: drones stopped.",
                    ["xray.w.energy_na"] = "No drone station.",
                    ["xray.w.containers"] = "Containers demanding: {0} · supplying: {1}",
                    ["xray.w.problems"] = "Problems ({0})",
                    ["xray.w.all_good"] = "No problems.",
                    ["xray.w.no_logistics"] = "No container uses logistics yet. Open one and set what it demands or supplies.",
                    ["xray.w.why"] = "Why:",
                    ["xray.w.fix"] = "How to fix:",
                    ["xray.w.where"] = "Containers:",
                    ["xray.w.and_more"] = "and {0} more",
                    ["xray.w.markers_hint"] = "With the panel ({0}) open, these containers are marked in the world.",
                    ["xray.w.items"] = "Items in logistics",
                    ["xray.w.no_items"] = "No item is demanded or supplied.",
                    ["xray.w.col_item"] = "Item",
                    ["xray.w.col_demand"] = "Demanded",
                    ["xray.w.col_supply"] = "Supplied",
                    ["xray.w.col_stock"] = "Stock",
                    ["xray.w.col_delivery"] = "In delivery",
                    ["xray.w.col_status"] = "Status",
                    ["xray.w.st_ok"] = "Working",
                    ["xray.w.st_no_supplier"] = "Nobody supplies",
                    ["xray.w.st_empty"] = "Suppliers empty",
                    ["xray.w.st_stuck"] = "Stuck",
                    ["xray.w.st_idle"] = "Supply only, no demand",
                    ["stack.conflict"] = "Another stacking mod is installed: {0}. Uninstall it; two at once can corrupt inventories.",
                    ["tf.start"] = "To get started, build:",
                    ["tf.balance_line"] = "{0}: <b>{1} × {2}</b>",
                    ["tf.energy_short_any"] = "Out of energy: machines are stopped. Build generators.",
                    ["set.advanced"] = "More options in BepInEx/config/{0}.cfg",
                    ["cfgs.General"] = "General",
                    ["cfgs.Core"] = "Containers",
                    ["cfgs.QuickStore"] = "Quick store",
                    ["cfgs.PullFromContainers"] = "Build from containers",
                    ["cfgs.ItemFinder"] = "Item finder",
                    ["cfgs.LogisticsXRay"] = "Logistics",
                    ["cfgs.Stacking"] = "Stacking",
                    ["cfgs.ContainerTools"] = "Container tools",
                    ["cfgs.Timelapse"] = "Timelapse",
                    ["cfg.General.ShowKeyHints"] = "Show shortcuts",
                    ["cfg.General.NextUnlockHud"] = "Next unlock on screen",
                    ["cfgd.General.NextUnlockHud"] = "Icon and time above the health bar.",
                    ["cfgd.General.ShowKeyHints"] = "Shortcut list in the screen corner.",
                    ["cfg.General.UninstallMode"] = "Uninstall mode",
                    ["cfgd.General.UninstallMode"] = "Use before removing the mod (see Uninstall below).",
                    ["cfg.General.AllowUnsafeSaves"] = "Allow unprotected saves",
                    ["cfgd.General.AllowUnsafeSaves"] = "Only if the mod warns that save protection failed.",
                    ["cfg.General.Alerts"] = "On-screen alerts",
                    ["cfgd.General.Alerts"] = "Low energy, full machines and stuck logistics.",
                    ["cfg.General.Progression"] = "Gradual unlocks",
                    ["cfgd.General.Progression"] = "Features unlock as the game progresses.",
                    ["cfg.Core.PullRange"] = "Range (m)",
                    ["cfgd.Core.PullRange"] = "Distance of the containers used for building.",
                    ["cfg.Core.StoreRangePercent"] = "Store range (%)",
                    ["cfgd.Core.StoreRangePercent"] = "As a % of the range above.",
                    ["cfg.Core.IncludeWorldContainers"] = "Use map crates",
                    ["cfgd.Core.IncludeWorldContainers"] = "Besides the containers you built.",
                    ["cfg.QuickStore.Enabled"] = "Quick store",
                    ["cfgd.QuickStore.Enabled"] = "Stores your backpack into nearby containers.",
                    ["cfg.QuickStore.Key"] = "Key",
                    ["cfg.QuickStore.MatchExistingItems"] = "Where the item already is",
                    ["cfg.QuickStore.MatchContainerName"] = "By container name",
                    ["cfgd.QuickStore.MatchContainerName"] = "E.g. a container named 'Iron'.",
                    ["cfg.QuickStore.DepositIntoOpenContainer"] = "Into the open container",
                    ["cfgd.QuickStore.DepositIntoOpenContainer"] = "With a container open, the key stores only into it.",
                    ["cfg.PullFromContainers.Enabled"] = "Build from containers",
                    ["cfgd.PullFromContainers.Enabled"] = "Uses ingredients from nearby containers.",
                    ["cfg.PullFromContainers.ToggleKey"] = "Toggle key",
                    ["cfg.ItemFinder.Enabled"] = "Item finder",
                    ["cfgd.ItemFinder.Enabled"] = "Shows which containers hold an item.",
                    ["cfg.ItemFinder.Key"] = "Key",
                    ["cfg.ItemFinder.MarkerSeconds"] = "Markers (s)",
                    ["cfg.ItemFinder.MaxMarkers"] = "Max markers",
                    ["cfg.LogisticsXRay.Enabled"] = "Logistics X-Ray",
                    ["cfg.LogisticsXRay.Key"] = "Key",
                    ["cfgd.LogisticsXRay.Key"] = "Ctrl + key opens this window.",
                    ["cfg.LogisticsXRay.DronesReturnItems"] = "Drones return items",
                    ["cfgd.LogisticsXRay.DronesReturnItems"] = "Instead of destroying what they can't deliver.",
                    ["cfg.LogisticsXRay.ShowDroneRoutes"] = "Show routes",
                    ["cfg.Stacking.Enabled"] = "Stacking",
                    ["cfgd.Stacking.Enabled"] = "Identical items in one slot.",
                    ["cfg.Stacking.StackSize"] = "Stack size",
                    ["cfg.Stacking.FontSize"] = "Number size",
                    ["cfg.Stacking.StackMachines"] = "In machines",
                    ["cfg.Stacking.StackOptimizer"] = "In the optimizer",
                    ["cfg.Stacking.StackRockets"] = "In rockets",
                    ["cfg.ContainerTools.AimInfo"] = "Info on aim",
                    ["cfgd.ContainerTools.AimInfo"] = "Contents and logistics when aiming at a container.",
                    ["cfg.ContainerTools.AutoName"] = "Auto name",
                    ["cfgd.ContainerTools.AutoName"] = "A container with one item type is named after it.",
                    ["cfg.ContainerTools.Buffer"] = "Buffer container",
                    ["cfgd.ContainerTools.Buffer"] = "Demands and supplies the same items.",
                    ["cfg.ContainerTools.BufferKey"] = "Buffer key",
                    ["cfg.ContainerTools.CopyLogisticsKey"] = "Copy logistics (Ctrl +)",
                    ["cfg.ContainerTools.PasteLogisticsKey"] = "Paste logistics (Ctrl +)",
                    ["cfg.Timelapse.Enabled"] = "Timelapse",
                    ["cfgd.Timelapse.Enabled"] = "Photos of the planet from a fixed spot.",
                    ["cfg.Timelapse.SetSpotKey"] = "Save camera (Ctrl +)",
                    ["cfg.Timelapse.IntervalMinutes"] = "Interval (min)",
                    ["cfg.Timelapse.PhotoOnMilestones"] = "Photo at each stage",
                },
            };

        private static readonly Dictionary<string, Dictionary<string, string>> Languages =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        public static void Init(string pluginFolder)
        {
            foreach (var pair in BuiltIn)
                Languages[pair.Key] = new Dictionary<string, string>(pair.Value);

            string langFolder = Path.Combine(pluginFolder, "lang");
            string templates = Path.Combine(langFolder, "templates");
            try
            {
                Directory.CreateDirectory(templates);
                foreach (var pair in BuiltIn)
                    WriteTemplate(Path.Combine(templates, pair.Key + ".txt"), pair.Value);

                foreach (var file in Directory.GetFiles(langFolder, "*.txt"))
                {
                    if (IsOldGeneratedTemplate(file))
                    {
                        File.Delete(file); // modelo antigo gravado pelo próprio mod: não é tradução
                        continue;
                    }
                    Load(file);
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Could not load translation files from {langFolder}: {ex.Message}");
            }
        }

        /// <summary>Texto traduzido para o idioma atual, com {0}, {1}... preenchidos.</summary>
        public static string Get(string key, params object[] args)
        {
            string template = Lookup(CurrentLanguage(), key) ?? Lookup(Fallback, key) ?? key;
            return args.Length == 0 ? template : string.Format(template, args);
        }

        private static string Lookup(string language, string key)
        {
            return Languages.TryGetValue(language, out var dict) && dict.TryGetValue(key, out var value) ? value : null;
        }

        /// <summary>Texto do idioma atual (ou inglês), ou null se a chave não existe.</summary>
        public static string Find(string key) => Lookup(CurrentLanguage(), key) ?? Lookup(Fallback, key);

        public static bool IsPortuguese => CurrentLanguage().StartsWith("portug", System.StringComparison.OrdinalIgnoreCase);

        private static string CurrentLanguage()
        {
            string chosen = (Plugin.Language.Value ?? "auto").Trim();
            if (!chosen.Equals("auto", StringComparison.OrdinalIgnoreCase)) return chosen;
            try
            {
                var lang = Traverse.Create(typeof(SpaceCraft.Localization)).Field("currentLangage").GetValue<string>();
                return string.IsNullOrEmpty(lang) ? Fallback : lang;
            }
            catch
            {
                return Fallback;
            }
        }

        private static bool IsOldGeneratedTemplate(string path)
        {
            string language = Path.GetFileNameWithoutExtension(path);
            if (!BuiltIn.ContainsKey(language)) return false;
            using (var reader = new StreamReader(path))
            {
                string first = reader.ReadLine() ?? "";
                foreach (var header in OldGeneratedHeaders)
                    if (first.StartsWith(header, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        private static void WriteTemplate(string path, Dictionary<string, string> texts)
        {
            var lines = new List<string>
            {
                "# Wardens Logistics — template (regenerated on every launch; edits here are lost)",
                "# To translate or adjust texts: copy this file to the lang folder (one level up),",
                "# named after the game's language id (e.g. spanish.txt), and edit the copy.",
                "# Format: key = text. {0}, {1} are filled in by the mod. Lines starting with # are ignored.",
                "",
            };
            foreach (var pair in texts) lines.Add($"{pair.Key} = {pair.Value}");
            File.WriteAllLines(path, lines);
        }

        private static void Load(string path)
        {
            string language = Path.GetFileNameWithoutExtension(path);
            if (!Languages.TryGetValue(language, out var dict))
                Languages[language] = dict = new Dictionary<string, string>();

            foreach (var raw in File.ReadAllLines(path))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim();
                string value = line.Substring(eq + 1).Trim();
                if (key.Length > 0 && value.Length > 0) dict[key] = value;
            }
        }
    }
}
