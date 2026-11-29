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
                    ["prog.tab_locked"] = "Esta aba libera {0}. Até lá, a aba Terraformação mostra o caminho.",
                    ["w.tab.stock"] = "Estoque",
                    ["net.incompatible"] = "Wardens Logistics do anfitrião ({0}) usa regras que esta versão ({1}) não segue com segurança. Pilhas desligadas para você nesta partida; atualizem para a mesma versão",
                    ["store.timeout"] = "O servidor demorou a responder; a leva anterior foi encerrada",
                    ["set.unknown_impact"] = "Não foi possível conferir agora quantos inventários ficariam acima da capacidade.",
                    ["save.loader_broken"] = "ATENÇÃO: o Wardens Logistics não conseguiu proteger a leitura do save (o jogo mudou). Se algum inventário tinha mais de 8000 itens, o mod vai impedir o salvamento para o arquivo em disco continuar inteiro. Aguarde uma atualização do mod",
                    ["save.blocked"] = "Salvamento bloqueado pelo Wardens Logistics: um inventário grande não foi lido inteiro. Seu save em disco está intacto; aguarde uma atualização do mod",
                    ["net.guest_rejected"] = "Um convidado não consegue seguir as regras de pilhas desta partida (versão {0}). Para ele, as pilhas ficam desligadas",
                    ["net.guest_broken"] = "Um convidado está com as pilhas desligadas (o Wardens Logistics dele não carregou inteiro). Atualizem o mod",
                    ["un.unverified"] = "Não foi possível conferir todos os inventários do save agora. Não remova o mod ainda; tente de novo depois de o mundo terminar de carregar.",
                    ["set.shrink_warn"] = "Com essa mudança, {0} inventários ficam acima da capacidade. Nada é apagado, mas eles param de receber itens até você esvaziá-los.",
                    ["set.confirm"] = "Aplicar mesmo assim",
                    ["set.cancel"] = "Cancelar",
                    ["store.busy"] = "Ainda guardando a leva anterior...",
                    ["tools.buffer_sent"] = "Pedido enviado ao anfitrião",
                    ["tl.disk_error"] = "Timelapse: não deu para gravar a câmera no disco (pasta sem permissão ou disco cheio)",
                    ["un.guest"] = "Você está como convidado: só quem hospeda vê todos os inventários da partida. A conferência completa deve ser feita pelo anfitrião.",
                    ["store.refused"] = "{0} item(ns) não foram guardados: o baú encheu ou outro jogador mexeu nele",
                    ["un.other_inv"] = "{0} inventários fora deste planeta ou fora de baús (máquinas, foguetes, outros planetas) acima da capacidade original, com {1} itens sobrando.",
                    ["un.big"] = "{0} inventários com mais de 8000 itens: o jogo original não os carrega inteiros.",
                    ["set.patch_failed"] = "Funções desligadas porque o jogo mudou (veja o log): {0}",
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
                    ["stock.summary"] = "{0} itens de {1} tipos em {2} baús. \"Marcar\" fecha esta janela e mostra os baús no mundo (o mesmo que a busca com {3}).",
                    ["stock.none"] = "Nenhum item guardado em baús ainda.",
                    ["stock.col_total"] = "Total",
                    ["stock.col_containers"] = "Baús",
                    ["stock.col_nearest"] = "Mais perto",
                    ["stock.unnamed"] = "Baú sem nome",
                    ["stock.mark"] = "Marcar",
                    ["plan.title"] = "Planejador",
                    ["plan.target"] = "Quero o próximo desbloqueio em:",
                    ["plan.on_time"] = "<b>{0}</b>: no prazo. {1} chega em {2}.",
                    ["plan.need"] = "<b>{0}</b>: construa mais <b>{1} × {2}</b> para {3} chegar no prazo (hoje: {4}).",
                    ["plan.nothing"] = "Nada para planejar: nenhuma medida tem desbloqueio pendente com construção liberada.",
                    ["plan.energy_ok"] = "Energia: as construções acima consomem {0}; seu saldo é {1}. Dá conta.",
                    ["plan.energy_short"] = "Energia: as construções acima consomem {0}; seu saldo é {1}. Construa geração antes.",
                    ["plan.note"] = "Conta feita com a produção base de cada máquina; multiplicadores do jogo fazem chegar um pouco antes. Vale para o próximo desbloqueio de cada medida.",
                    ["set.intro"] = "Tudo o que está no arquivo de configuração, editável aqui. As mudanças valem na hora e ficam salvas.",
                    ["set.on"] = "Ligado",
                    ["set.off"] = "Desligado",
                    ["set.press_key"] = "Aperte a tecla...",
                    ["set.clear"] = "Limpar",
                    ["set.file_only"] = "(edite no arquivo .cfg)",
                    ["un.title"] = "Desinstalar com segurança",
                    ["un.explain"] = "Com as pilhas, um inventário guarda mais do que o jogo original permite. Sem o mod, o que passa da capacidade fica invisível e um inventário com mais de 8000 itens não carrega inteiro. Antes de remover o mod: ligue o modo abaixo, esvazie o que estiver listado e salve o jogo.",
                    ["un.mode_off"] = "Ligar modo desinstalação",
                    ["un.mode_on"] = "Modo desinstalação ligado",
                    ["un.mode_off_d"] = "Nada novo entra em inventários acima da capacidade.",
                    ["un.mode_on_d"] = "Inventários acima da capacidade não recebem mais itens. Clique para desligar.",
                    ["un.safe"] = "Tudo dentro da capacidade original. Pode remover o mod sem perder nada.",
                    ["un.summary"] = "{0} baús acima da capacidade original, com {1} itens sobrando no total.",
                    ["un.backpack"] = "Sua mochila tem {0} itens além da capacidade original.",
                    ["un.mark"] = "Marcar esses baús no mundo",
                    ["un.row"] = "{0} itens em {1} espaços  ·  sobram {2}",
                    ["w.title"] = "Central Warden",
                    ["tl.set"] = "Timelapse: câmera gravada (foto a cada {0} min)",
                    ["tl.first"] = "Timelapse: fotos em {0}",
                    ["legend.timelapse"] = "timelapse",
                    ["w.tab.terraform"] = "Terraformação",
                    ["w.tab.production"] = "Produção",
                    ["w.tab.drones"] = "Drones",
                    ["tf.loading"] = "Aguardando o planeta carregar...",
                    ["tf.suggestion"] = "Sugestão",
                    ["tf.soonest"] = "Próximo desbloqueio: {0} em {1} ({2}).",
                    ["tf.speed_up"] = "Para acelerar: construa mais <b>{0}</b> ({1} cada).",
                    ["tf.stalled"] = "Nada construído faz {0} subir ainda. Construa um <b>{1}</b> para começar.",
                    ["tf.any_builder"] = "algo que produza essa medida",
                    ["tf.stalled_many"] = "Medidas sem nenhuma construção que as faça subir. Para dar a partida, construa uma de cada: {0}.",
                    ["tf.balance"] = "Equilíbrio: <b>{0}</b> é a medida mais atrasada ({1} até {2}). Construa mais <b>{3} × {4}</b> para ela andar junto com {5} (~{6}).",
                    ["tf.ti_rule"] = "Índice é a régua agora (não há mais marcos nas medidas): próxima etapa <b>{0}</b> em {1}. Quem mais sobe o índice: {2} ({3} cada). Construa mais <b>{4} × {2}</b> para chegar em até {5} (prazo do Planejador).",
                    ["tf.ti_rule_ok"] = "Índice é a régua agora (não há mais marcos nas medidas): próxima etapa <b>{0}</b> em {1}, dentro do prazo de {4}. Para acelerar: {2} ({3} cada).",
                    ["tf.balanced"] = "Equilíbrio: as medidas estão andando juntas. Distribua as próximas construções entre elas.",
                    ["tf.energy_ok"] = "Energia: sobram {0}; depois dessas construções ficam {1}. Aguenta.",
                    ["tf.energy_ok_now"] = "Energia: sobram {0}. Melhor gerador liberado: {2} ({3} cada).",
                    ["tf.energy_more"] = "Energia: essas construções consomem {0} e sobram só {1}. Antes, construa <b>{2} × {3}</b> ({4} cada).",
                    ["tf.energy_more_now"] = "Energia: sobram só {1}. Construa <b>{2} × {3}</b> ({4} cada).",
                    ["tf.energy_no_gen"] = "Energia: essas construções consomem {0} e sobram só {1}, e ainda não há gerador liberado.",
                    ["tf.energy_short"] = "Falta energia: suas máquinas estão paradas. {0}",
                    ["tf.energy_short_units"] = "Falta energia: você já construiu o que faz {0} subir, mas as máquinas estão paradas. {1}",
                    ["tf.energy_build"] = "Construa <b>{0}</b> ({1} cada) até a energia ficar positiva.",
                    ["tf.energy_any"] = "Construa geradores de energia até ela ficar positiva.",
                    ["tf.waiting"] = "{0} construção(ões) para {1} já funcionando; o ritmo aparece na tabela em alguns segundos.",
                    ["tf.ti_sum"] = "sobe junto com as outras",
                    ["tf.best_value"] = "{0} · {1} cada · você tem {2}",
                    ["tf.nothing_next"] = "Nada pendente no ritmo atual. Os Wardens estariam orgulhosos.",
                    ["tf.units"] = "Medidas do planeta",
                    ["tf.col_unit"] = "Medida",
                    ["tf.col_value"] = "Valor",
                    ["tf.col_rate"] = "Ritmo",
                    ["tf.col_next"] = "Próximo desbloqueio",
                    ["tf.col_eta"] = "Chega em",
                    ["tf.col_best"] = "Para subir mais rápido",
                    ["tf.stopped"] = "parado",
                    ["tf.and_more"] = "{0} e mais {1}",
                    ["tf.note"] = "A coluna da direita não é uma lista de tarefas: cada linha fala só da sua medida. Ela mostra a melhor construção já liberada para aquela medida, quanto cada unidade soma e quantas você já tem. Ela continua lá enquanto não aparecer uma melhor (por exemplo, o Vegetubo T2 substitui o T1). A prioridade (equilibrar as medidas e a energia) está na Sugestão, no topo. O índice de terraformação é a soma das outras medidas. Os tempos usam o ritmo atual.",
                    ["prod.title"] = "Produção das máquinas",
                    ["prod.explain"] = "Itens criados por extratores, geradores, colmeias, fazendas, autocrafters e afins. Medindo há {0} (média dos últimos {1} min).",
                    ["prod.none"] = "Nenhuma máquina produziu desde que o mundo carregou. Espere um pouco e volte aqui.",
                    ["prod.host_only"] = "As máquinas trabalham em quem hospeda a partida; a produção aparece no jogo solo e para o anfitrião.",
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
                    ["xray.why.no_station"] = "Há baús pedindo itens, mas sem estação não existem drones para fazer as entregas.",
                    ["xray.fix.no_station"] = "Construa uma estação de drones e coloque drones dentro dela.",
                    ["xray.t.no_energy"] = "Energia insuficiente",
                    ["xray.why.no_energy"] = "Os drones só voam quando a energia produzida no planeta cobre o consumo. Enquanto falta energia, todas as entregas ficam paradas.",
                    ["xray.fix.no_energy"] = "Construa mais geradores ou desligue máquinas que consomem muita energia.",
                    ["xray.t.no_supplier"] = "{0}: ninguém oferece",
                    ["xray.why.no_supplier"] = "{1} baú(s) pedem {0}, mas nenhum baú está configurado para oferecer esse item. Sem oferta, os drones não têm de onde buscar.",
                    ["xray.fix.no_supplier"] = "Num baú que guarde {0}, abra a logística e marque {0} como oferta.",
                    ["xray.t.supplier_empty"] = "{0}: fornecedores vazios",
                    ["xray.why.supplier_empty"] = "{1} baú(s) oferecem {0}, mas estão vazios, então os pedidos não são atendidos.",
                    ["xray.fix.supplier_empty"] = "Coloque {0} num desses baús, ou ligue a eles uma máquina que produza esse item.",
                    ["xray.t.need_drones"] = "Entregas sem drone livre",
                    ["xray.why.need_drones"] = "{0} entregas estão esperando e não há nenhum drone parado nas estações para fazê-las.",
                    ["xray.fix.need_drones"] = "Fabrique mais drones e coloque nas estações, ou construa outra estação mais perto dos baús.",
                    ["xray.t.supply_full"] = "{0} encalhado",
                    ["xray.why.supply_full"] = "{1} oferece {0} e está cheio, mas nenhum baú pede esse item. Ele só acumula.",
                    ["xray.fix.supply_full"] = "Configure algum baú para pedir {0}, ou tire {0} da oferta desse baú.",
                    ["xray.w.close"] = "Esc ou Ctrl+{0} fecha",
                    ["xray.w.host_only"] = "O Raio-x lê a logística no servidor da partida. Ele funciona no jogo solo e para quem hospeda; como convidado, peça ao anfitrião para abrir.",
                    ["xray.w.overview"] = "Visão geral",
                    ["xray.w.drones"] = "Drones",
                    ["xray.w.drones_d"] = "{0} voando · {1} parados nas estações. Os parados ficam livres para novas entregas.",
                    ["xray.w.stations"] = "Estações",
                    ["xray.w.stations_d"] = "Guardam os drones, recarregam e soltam um quando surge uma entrega.",
                    ["xray.w.tasks"] = "Entregas",
                    ["xray.w.tasks_d"] = "{0} esperando drone · {1} sendo buscadas · {2} a caminho do pedido.",
                    ["xray.w.energy"] = "Energia",
                    ["xray.w.energy_ok"] = "Suficiente: os drones podem voar.",
                    ["xray.w.energy_low"] = "Insuficiente: os drones param até a energia voltar.",
                    ["xray.w.energy_na"] = "Sem estação de drones, a energia não afeta a logística.",
                    ["xray.w.containers"] = "Baús com pedido: {0} · com oferta: {1}. Um baú com pedido recebe itens; um com oferta cede itens para os drones levarem.",
                    ["xray.w.problems"] = "Problemas ({0})",
                    ["xray.w.all_good"] = "Nenhum problema: os pedidos estão encontrando ofertas e há drones para as entregas.",
                    ["xray.w.no_logistics"] = "Nenhum baú usa a logística ainda. Abra um baú e use o botão de logística para definir o que ele pede ou oferece.",
                    ["xray.w.why"] = "Por quê:",
                    ["xray.w.fix"] = "Como resolver:",
                    ["xray.w.where"] = "Baús:",
                    ["xray.w.and_more"] = "e mais {0}",
                    ["xray.w.markers_hint"] = "Dica: com o painel do {0} aberto, os baús envolvidos ficam marcados no mundo.",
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
                    ["prog.tab_locked"] = "This tab unlocks {0}. Until then, the Terraforming tab shows the way.",
                    ["w.tab.stock"] = "Stock",
                    ["net.incompatible"] = "The host's Wardens Logistics ({0}) uses rules this version ({1}) cannot follow safely. Stacking is off for you in this game; update to the same version",
                    ["store.timeout"] = "The server took too long to answer; the previous batch was closed",
                    ["set.unknown_impact"] = "Could not check right now how many inventories would end up above capacity.",
                    ["save.loader_broken"] = "WARNING: Wardens Logistics could not protect save loading (the game changed). If an inventory had more than 8000 items, the mod will block saving so the file on disk stays complete. Wait for a mod update",
                    ["save.blocked"] = "Saving blocked by Wardens Logistics: a large inventory was not loaded completely. Your save on disk is intact; wait for a mod update",
                    ["net.guest_rejected"] = "A guest cannot follow this game's stacking rules (version {0}). Stacking is off for them",
                    ["net.guest_broken"] = "A guest has stacking off (their Wardens Logistics did not fully load). Update the mod",
                    ["un.unverified"] = "Could not check every inventory in the save right now. Don't remove the mod yet; try again once the world has finished loading.",
                    ["set.shrink_warn"] = "With this change, {0} inventories end up above capacity. Nothing is deleted, but they stop receiving items until you empty them.",
                    ["set.confirm"] = "Apply anyway",
                    ["set.cancel"] = "Cancel",
                    ["store.busy"] = "Still storing the previous batch...",
                    ["tools.buffer_sent"] = "Request sent to the host",
                    ["tl.disk_error"] = "Timelapse: could not save the camera to disk (no permission or disk full)",
                    ["un.guest"] = "You are a guest: only the host sees every inventory in the game. The full check should be done by the host.",
                    ["store.refused"] = "{0} item(s) were not stored: the container filled up or another player changed it",
                    ["un.other_inv"] = "{0} inventories outside this planet or outside containers (machines, rockets, other planets) above the original capacity, {1} items over.",
                    ["un.big"] = "{0} inventories with more than 8000 items: the base game does not load them completely.",
                    ["set.patch_failed"] = "Features turned off because the game changed (see the log): {0}",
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
                    ["stock.summary"] = "{0} items of {1} types in {2} containers. \"Mark\" closes this window and shows the containers in the world (same as searching with {3}).",
                    ["stock.none"] = "Nothing stored in containers yet.",
                    ["stock.col_total"] = "Total",
                    ["stock.col_containers"] = "Containers",
                    ["stock.col_nearest"] = "Nearest",
                    ["stock.unnamed"] = "Unnamed container",
                    ["stock.mark"] = "Mark",
                    ["plan.title"] = "Planner",
                    ["plan.target"] = "I want the next unlock in:",
                    ["plan.on_time"] = "<b>{0}</b>: on time. {1} arrives in {2}.",
                    ["plan.need"] = "<b>{0}</b>: build <b>{1} × {2}</b> more for {3} to arrive on time (now: {4}).",
                    ["plan.nothing"] = "Nothing to plan: no measure has a pending unlock with an unlocked building.",
                    ["plan.energy_ok"] = "Energy: the buildings above use {0}; your balance is {1}. You're covered.",
                    ["plan.energy_short"] = "Energy: the buildings above use {0}; your balance is {1}. Build generation first.",
                    ["plan.note"] = "Uses each machine's base output; the game's multipliers make it arrive a little sooner. Applies to the next unlock of each measure.",
                    ["set.intro"] = "Everything in the config file, editable here. Changes apply immediately and are saved.",
                    ["set.on"] = "On",
                    ["set.off"] = "Off",
                    ["set.press_key"] = "Press a key...",
                    ["set.clear"] = "Clear",
                    ["set.file_only"] = "(edit in the .cfg file)",
                    ["un.title"] = "Uninstall safely",
                    ["un.explain"] = "With stacks, an inventory holds more than the base game allows. Without the mod, anything above capacity is invisible and an inventory with more than 8000 items does not load completely. Before removing the mod: turn on the mode below, empty what is listed and save the game.",
                    ["un.mode_off"] = "Turn on uninstall mode",
                    ["un.mode_on"] = "Uninstall mode is on",
                    ["un.mode_off_d"] = "Nothing new enters inventories above capacity.",
                    ["un.mode_on_d"] = "Inventories above capacity no longer receive items. Click to turn off.",
                    ["un.safe"] = "Everything is within the original capacity. You can remove the mod without losing anything.",
                    ["un.summary"] = "{0} containers above the original capacity, {1} items over in total.",
                    ["un.backpack"] = "Your backpack holds {0} items above the original capacity.",
                    ["un.mark"] = "Mark these containers in the world",
                    ["un.row"] = "{0} items in {1} slots  ·  {2} over",
                    ["w.title"] = "Warden Hub",
                    ["tl.set"] = "Timelapse: camera saved (photo every {0} min)",
                    ["tl.first"] = "Timelapse: photos in {0}",
                    ["legend.timelapse"] = "timelapse",
                    ["w.tab.terraform"] = "Terraforming",
                    ["w.tab.production"] = "Production",
                    ["w.tab.drones"] = "Drones",
                    ["tf.loading"] = "Waiting for the planet to load...",
                    ["tf.suggestion"] = "Suggestion",
                    ["tf.soonest"] = "Next unlock: {0} in {1} ({2}).",
                    ["tf.speed_up"] = "To speed it up: build more <b>{0}</b> ({1} each).",
                    ["tf.stalled"] = "Nothing built raises {0} yet. Build a <b>{1}</b> to start.",
                    ["tf.any_builder"] = "something that produces it",
                    ["tf.stalled_many"] = "Measures with nothing built to raise them. To kick them off, build one of each: {0}.",
                    ["tf.balance"] = "Balance: <b>{0}</b> is the measure furthest behind ({1} to {2}). Build <b>{3} × {4}</b> more so it keeps pace with {5} (~{6}).",
                    ["tf.ti_rule"] = "The index is the yardstick now (no milestones left on the measures): next stage <b>{0}</b> in {1}. Biggest index boost: {2} ({3} each). Build <b>{4} × {2}</b> more to get there within {5} (Planner deadline).",
                    ["tf.ti_rule_ok"] = "The index is the yardstick now (no milestones left on the measures): next stage <b>{0}</b> in {1}, within the {4} deadline. To speed up: {2} ({3} each).",
                    ["tf.balanced"] = "Balance: the measures are moving together. Spread your next buildings among them.",
                    ["tf.energy_ok"] = "Energy: {0} spare; after these buildings, {1}. You're covered.",
                    ["tf.energy_ok_now"] = "Energy: {0} spare. Best unlocked generator: {2} ({3} each).",
                    ["tf.energy_more"] = "Energy: these buildings use {0} and only {1} is spare. First build <b>{2} × {3}</b> ({4} each).",
                    ["tf.energy_more_now"] = "Energy: only {1} spare. Build <b>{2} × {3}</b> ({4} each).",
                    ["tf.energy_no_gen"] = "Energy: these buildings use {0} and only {1} is spare, and no generator is unlocked yet.",
                    ["tf.energy_short"] = "Not enough energy: your machines are stopped. {0}",
                    ["tf.energy_short_units"] = "Not enough energy: you already built what raises {0}, but the machines are stopped. {1}",
                    ["tf.energy_build"] = "Build <b>{0}</b> ({1} each) until energy is positive.",
                    ["tf.energy_any"] = "Build energy generators until it is positive.",
                    ["tf.waiting"] = "{0} building(s) for {1} already running; the pace shows in the table in a few seconds.",
                    ["tf.ti_sum"] = "rises with the others",
                    ["tf.best_value"] = "{0} · {1} each · you have {2}",
                    ["tf.nothing_next"] = "Nothing pending at the current pace. The Wardens would be proud.",
                    ["tf.units"] = "Planet measures",
                    ["tf.col_unit"] = "Measure",
                    ["tf.col_value"] = "Value",
                    ["tf.col_rate"] = "Pace",
                    ["tf.col_next"] = "Next unlock",
                    ["tf.col_eta"] = "Arrives in",
                    ["tf.col_best"] = "To raise it faster",
                    ["tf.stopped"] = "stalled",
                    ["tf.and_more"] = "{0} and {1} more",
                    ["tf.note"] = "The right column is not a to-do list: each row is about its own measure. It shows the best unlocked building for that measure, how much each one adds and how many you have. It stays there until a better one unlocks (for example, Vegetube T2 replaces T1). The priority (balancing the measures and energy) is in the Suggestion at the top. The terraformation index is the sum of the other measures. Times use the current pace.",
                    ["prod.title"] = "Machine production",
                    ["prod.explain"] = "Items created by extractors, generators, hives, farms, auto-crafters and the like. Measuring for {0} (average of the last {1} min).",
                    ["prod.none"] = "No machine has produced anything since the world loaded. Give it a moment and come back.",
                    ["prod.host_only"] = "Machines run on the host; production shows in single player and for the host.",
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
                    ["xray.why.no_station"] = "Containers are demanding items, but without a station there are no drones to deliver them.",
                    ["xray.fix.no_station"] = "Build a drone station and put drones in it.",
                    ["xray.t.no_energy"] = "Not enough energy",
                    ["xray.why.no_energy"] = "Drones only fly while the planet's energy production covers consumption. Until then, every delivery is on hold.",
                    ["xray.fix.no_energy"] = "Build more generators or turn off power-hungry machines.",
                    ["xray.t.no_supplier"] = "{0}: nobody supplies it",
                    ["xray.why.no_supplier"] = "{1} container(s) demand {0}, but no container is set to supply it, so drones have nowhere to pick it up.",
                    ["xray.fix.no_supplier"] = "In a container that holds {0}, open logistics and mark {0} as supply.",
                    ["xray.t.supplier_empty"] = "{0}: suppliers empty",
                    ["xray.why.supplier_empty"] = "{1} container(s) supply {0}, but they are empty, so demands are not met.",
                    ["xray.fix.supplier_empty"] = "Put {0} in one of those containers, or connect a machine that produces it.",
                    ["xray.t.need_drones"] = "Deliveries without a free drone",
                    ["xray.why.need_drones"] = "{0} deliveries are waiting and no drone is idle in the stations to take them.",
                    ["xray.fix.need_drones"] = "Craft more drones and place them in stations, or build another station closer to the containers.",
                    ["xray.t.supply_full"] = "{0} stuck",
                    ["xray.why.supply_full"] = "{1} supplies {0} and is full, but no container demands it. It just piles up.",
                    ["xray.fix.supply_full"] = "Set some container to demand {0}, or remove {0} from that container's supply.",
                    ["xray.w.close"] = "Esc or Ctrl+{0} closes",
                    ["xray.w.host_only"] = "The X-Ray reads logistics on the game's server. It works in single player and for the host; as a guest, ask the host to open it.",
                    ["xray.w.overview"] = "Overview",
                    ["xray.w.drones"] = "Drones",
                    ["xray.w.drones_d"] = "{0} flying · {1} idle in stations. Idle drones are free for new deliveries.",
                    ["xray.w.stations"] = "Stations",
                    ["xray.w.stations_d"] = "Store and recharge drones, and release one when a delivery appears.",
                    ["xray.w.tasks"] = "Deliveries",
                    ["xray.w.tasks_d"] = "{0} waiting for a drone · {1} being picked up · {2} on the way.",
                    ["xray.w.energy"] = "Energy",
                    ["xray.w.energy_ok"] = "Enough: drones can fly.",
                    ["xray.w.energy_low"] = "Not enough: drones stop until energy returns.",
                    ["xray.w.energy_na"] = "With no drone station, energy does not affect logistics.",
                    ["xray.w.containers"] = "Containers with demand: {0} · with supply: {1}. Demand containers receive items; supply containers give items for drones to carry.",
                    ["xray.w.problems"] = "Problems ({0})",
                    ["xray.w.all_good"] = "No problems: demands are finding supplies and there are drones for the deliveries.",
                    ["xray.w.no_logistics"] = "No container uses logistics yet. Open a container and use its logistics button to set what it demands or supplies.",
                    ["xray.w.why"] = "Why:",
                    ["xray.w.fix"] = "How to fix:",
                    ["xray.w.where"] = "Containers:",
                    ["xray.w.and_more"] = "and {0} more",
                    ["xray.w.markers_hint"] = "Tip: with the {0} panel open, the containers involved are marked in the world.",
                    ["xray.w.items"] = "Items in logistics",
                    ["xray.w.no_items"] = "No item with demand or supply.",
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
