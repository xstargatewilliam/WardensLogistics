using System;
using System.Collections.Generic;
using System.IO;
using WardensLogistics.Core;
using WardensLogistics.Core.Pure;

/// <summary>
/// Executor mínimo (sem pacotes externos): cada método "Test..." é um teste. Sai com código
/// 1 se algum falhar, para o GitHub Actions marcar a falha.
/// </summary>
internal static class Tests
{
    private static int _failed, _passed;

    private static int Main()
    {
        foreach (var m in typeof(Tests).GetMethods(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static))
        {
            if (!m.Name.StartsWith("Test")) continue;
            try { m.Invoke(null, null); _passed++; Console.WriteLine("  ok    " + m.Name); }
            catch (System.Reflection.TargetInvocationException e)
            {
                _failed++;
                Console.WriteLine("  FALHA " + m.Name + ": " + e.InnerException?.Message);
            }
        }
        Console.WriteLine($"{_passed} ok, {_failed} falha(s)");
        return _failed == 0 ? 0 : 1;
    }

    private static void Eq<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception($"{what}: esperado {expected}, veio {actual}");
    }

    private static List<string> Items(params (string key, int count)[] groups)
    {
        var list = new List<string>();
        foreach (var (k, n) in groups) for (int i = 0; i < n; i++) list.Add(k);
        return list;
    }

    // ---------- pilhas ----------

    private static void TestSlotsEmpty() => Eq(0, StackMath.Slots(new List<string>(), 250), "inventário vazio");

    private static void TestSlotsExactAndPartial()
    {
        Eq(1, StackMath.Slots(Items(("ferro", 250)), 250), "250 ferros = 1 espaço");
        Eq(2, StackMath.Slots(Items(("ferro", 251)), 250), "251 ferros = 2 espaços");
        Eq(3, StackMath.Slots(Items(("ferro", 26), ("titanio", 1)), 25), "26 ferros + 1 titânio em pilhas de 25");
    }

    private static void TestSlotsOrderDoesNotMatter()
    {
        var mixed = new List<string> { "a", "b", "a", "b", "a" };
        Eq(2, StackMath.Slots(mixed, 250), "tipos intercalados");
    }

    private static void TestSlotsNullIgnored() => Eq(1, StackMath.Slots(new List<string> { null, "a", null }, 10), "itens nulos não contam");

    private static void TestDistinctTraitsDoNotMerge()
    {
        // Características genéticas diferentes têm chaves diferentes e não dividem espaço.
        Eq(2, StackMath.Slots(new List<string> { "GeneticTrait|cor:1", "GeneticTrait|cor:2" }, 250), "traços distintos");
        Eq(1, StackMath.Slots(new List<string> { "GeneticTrait|cor:1", "GeneticTrait|cor:1" }, 250), "traços iguais");
    }

    private static void TestRoom()
    {
        Eq(150, StackMath.Room(100, 250), "ferro 100/250");
        Eq(0, StackMath.Room(250, 250), "pilha cheia");
        Eq(0, StackMath.Room(0, 250), "sem pilha");
        Eq(249, StackMath.Room(251, 250), "segunda pilha com 1");
    }

    private static void TestAddRemoveRoundTrip()
    {
        var counts = new Dictionary<string, int>();
        int slots = 0;
        for (int i = 0; i < 30; i++) if (StackMath.Add(counts, "x", 10)) slots++;
        Eq(3, slots, "30 itens em pilhas de 10");
        for (int i = 0; i < 30; i++) if (StackMath.Remove(counts, "x", 10)) slots--;
        Eq(0, slots, "tirar tudo volta a zero");
        Eq(false, StackMath.Remove(counts, "x", 10), "tirar de vazio não muda nada");
    }

    private static void TestDropUntilFitsMatchesBruteForce()
    {
        var rnd = new Random(42);
        string[] kinds = { "a", "b", "c", "d" };
        for (int round = 0; round < 300; round++)
        {
            var keys = new List<string>();
            int n = rnd.Next(0, 400);
            for (int i = 0; i < n; i++) keys.Add(kinds[rnd.Next(kinds.Length)]);
            int size = rnd.Next(1, 60), capacity = rnd.Next(0, 12);

            // Referência simples (a versão antiga, quadrática): tira do fim e reconta tudo.
            var copy = new List<string>(keys);
            int expected = 0;
            while (copy.Count > 0 && StackMath.Slots(copy, size) > capacity) { copy.RemoveAt(copy.Count - 1); expected++; }

            Eq(expected, StackMath.DropUntilFits(keys, size, capacity), $"rodada {round}");
        }
    }

    private static void TestConservationOnDrop()
    {
        // Conservação de verdade: cada item tem identidade; os que ficam mais os que saem
        // são exatamente os originais, cada um uma única vez. E a retirada é mínima: tirar
        // um a menos não caberia.
        var rnd = new Random(7);
        for (int round = 0; round < 200; round++)
        {
            var items = new List<(int id, string key)>();
            int n = rnd.Next(0, 300);
            for (int i = 0; i < n; i++) items.Add((i, "k" + rnd.Next(5)));
            int size = rnd.Next(1, 40), capacity = rnd.Next(0, 10);
            var keys = items.ConvertAll(x => x.key);

            int dropped = StackMath.DropUntilFits(keys, size, capacity);
            var kept = items.GetRange(0, items.Count - dropped);
            var gone = items.GetRange(items.Count - dropped, dropped);

            var seen = new HashSet<int>();
            foreach (var it in kept) if (!seen.Add(it.id)) throw new Exception("item duplicado");
            foreach (var it in gone) if (!seen.Add(it.id)) throw new Exception("item duplicado");
            Eq(items.Count, seen.Count, $"rodada {round}: todos os itens contados uma vez");
            Eq(true, StackMath.Slots(kept.ConvertAll(x => x.key), size) <= capacity, $"rodada {round}: o que fica cabe");
            if (dropped > 0)
            {
                var oneLess = items.GetRange(0, items.Count - dropped + 1).ConvertAll(x => x.key);
                Eq(true, StackMath.Slots(oneLess, size) > capacity, $"rodada {round}: retirada mínima");
            }
        }
    }

    private static void TestDemandCapacityNeverOverflows()
    {
        // Qualquer mistura de tipos até a capacidade informada precisa caber nos espaços
        // livres. Inclui o caso da auditoria: 1 espaço, ferro e titânio a caminho.
        Eq(1, StackMath.SafeDemandCapacity(1, 2, 250, 0), "1 espaço, 2 tipos: só 1 item garantido");
        var rnd = new Random(11);
        for (int round = 0; round < 2000; round++)
        {
            int size = rnd.Next(1, 300), free = rnd.Next(0, 12), types = rnd.Next(1, 8);
            int partial = free == 0 ? rnd.Next(0, size) : 0;
            int cap = StackMath.SafeDemandCapacity(free, types, size, partial);
            if (free == 0) { Eq(partial, cap, "sem espaço livre: só a pilha aberta"); continue; }
            for (int trial = 0; trial < 20; trial++)
            {
                // Distribui "cap" itens entre os tipos, às vezes de forma adversária (1 por tipo, resto num só).
                var x = new int[types];
                if (trial == 0) { for (int t = 0; t < types && t < cap; t++) x[t] = 1; if (cap > types) x[0] += cap - types; }
                else for (int i = 0; i < cap; i++) x[rnd.Next(types)]++;
                int stacks = 0;
                foreach (int q in x) stacks += (q + size - 1) / size;
                if (stacks > free) throw new Exception($"capacidade {cap} estoura: {free} livres, {types} tipos, pilha {size}");
            }
        }
    }

    private static void TestDemandCapacityIsTight()
    {
        // A fórmula é a maior possível: um item a mais já pode estourar (pior mistura).
        var rnd = new Random(5);
        for (int round = 0; round < 2000; round++)
        {
            int size = rnd.Next(1, 300), free = rnd.Next(1, 12), types = rnd.Next(2, 8);
            int cap = StackMath.SafeDemandCapacity(free, types, size, 0);
            int k = Math.Min(types, cap + 1);
            var x = new int[types];
            int total = cap + 1;
            for (int t = 0; t < k - 1; t++) x[t] = 1;
            x[k - 1] = total - (k - 1);
            int stacks = 0;
            foreach (int q in x) stacks += (q + size - 1) / size;
            if (stacks <= free) throw new Exception($"capacidade {cap} poderia ser maior: {free} livres, {types} tipos, pilha {size}");
        }
    }

    private static void TestOverCapacityTakesNothing()
    {
        Eq(0, StackMath.SafeDemandCapacity(-1, 3, 250, 150), "acima da capacidade: nada entra, nem na pilha aberta");
        Eq(150, StackMath.SafeDemandCapacity(0, 3, 250, 150), "cheio exato: só a pilha aberta");
    }

    private static void TestDemandCapacityNotTooStingy()
    {
        Eq(250 * 10, StackMath.SafeDemandCapacity(10, 1, 250, 0), "um tipo: espaços × pilha");
        Eq(150, StackMath.SafeDemandCapacity(0, 2, 250, 150), "sem espaço livre: o que falta na pilha aberta");
        Eq(true, StackMath.SafeDemandCapacity(20, 3, 250, 0) > 4000, "20 espaços, 3 tipos: ainda generoso");
        Eq(251, StackMath.SafeDemandCapacity(2, 2, 250, 0), "2 espaços, 2 tipos: 251 (exemplo da auditoria)");
        Eq(501, StackMath.SafeDemandCapacity(3, 2, 250, 0), "3 espaços, 2 tipos");
    }

    private static void TestCartFits()
    {
        Eq(true, StackMath.CartFits(new[] { 250, 250 }, 250, 2), "2 pilhas cheias em 2 espaços");
        Eq(false, StackMath.CartFits(new[] { 251, 1 }, 250, 2), "251 + 1 precisa de 3");
        Eq(true, StackMath.CartFits(new[] { 0, 0 }, 250, 0), "carrinho vazio");
    }

    // ---------- equilíbrio da terraformação ----------

    private static Balance.Pace P(double rate, double per) => new Balance.Pace { Rate = rate, PerBuilding = per };

    private static void TestBalanceScreenshot()
    {
        // Print: oxigênio 0,83/s (Vegetubo +0,15), calor 1,50/s (+0,30), pressão 0,60/s (Broca +0,20).
        // Alvo: a faixa "no ritmo", 1,50 ÷ 1,25 = 1,20/s.
        var r = Balance.ToFastest(new List<Balance.Pace> { P(0.83, 0.15), P(1.50, 0.30), P(0.60, 0.20) });
        Eq(1, r.Leader, "calor é o mais rápido");
        Eq(3, r.Extra[0], "oxigênio: (1,20 − 0,83) / 0,15 = 2,47 → 3");
        Eq(0, r.Extra[1], "calor: nada");
        Eq(3, r.Extra[2], "pressão: (1,20 − 0,60) / 0,20 = 3");
        Eq(false, r.Balanced, "desequilibrado");
        // Depois de construir o sugerido, a sugestão não pede mais nada.
        r = Balance.ToFastest(new List<Balance.Pace> { P(0.83 + 3 * 0.15, 0.15), P(1.50, 0.30), P(0.60 + 3 * 0.20, 0.20) });
        Eq(true, r.Balanced, "feito o sugerido, equilibrado");
    }

    private static void TestBalanceHeaterCase()
    {
        // Relato: oxigênio 59,40/s; calor 19,20/s; Aquecedor T3 +28,50. Pedia 2, mas 1 já bastou.
        var r = Balance.ToFastest(new List<Balance.Pace> { P(59.40, 9), P(19.20, 28.5) });
        Eq(1, r.Extra[1], "(47,52 − 19,20) / 28,5 = 0,99 → 1");
        r = Balance.ToFastest(new List<Balance.Pace> { P(59.40, 9), P(47.70, 28.5) });
        Eq(0, r.Extra[1], "com 1 feito, nada mais");
    }

    private static void TestBalanceAlreadyBalanced()
    {
        var r = Balance.ToFastest(new List<Balance.Pace> { P(1.0, 0.1), P(1.2, 0.1), P(1.25, 0.1) });
        Eq(true, r.Balanced, "dentro de 25%");
        Eq(0, r.Extra[0] + r.Extra[1] + r.Extra[2], "nada a construir");
    }

    private static void TestBalanceStartAndLocked()
    {
        // Nada anda: uma de cada para começar; sem construção liberada, a medida fica de fora.
        var r = Balance.ToFastest(new List<Balance.Pace> { P(0, 0.1), P(0, 0.2), P(0, 0) });
        Eq(-1, r.Leader, "ninguém lidera");
        Eq(1, r.Extra[0], "começa o oxigênio");
        Eq(1, r.Extra[1], "começa o calor");
        Eq(0, r.Extra[2], "sem construção liberada");
        // Uma parada enquanto outra anda: puxa até o ritmo da líder.
        r = Balance.ToFastest(new List<Balance.Pace> { P(1.0, 0.25), P(0, 0.3) });
        Eq(3, r.Extra[1], "(1,0 ÷ 1,25) / 0,3 = 2,67 → 3");
    }

    private static void TestBalanceExtremes()
    {
        // Mundo avançado: meta enorme, máquina fraca -> teto, sem estourar int.
        Eq(Balance.MaxSuggestion, Balance.ExtraForDeadline(1e15, 0, 1e-6, 60), "prazo: teto");
        var r = Balance.ToFastest(new List<Balance.Pace> { P(1e12, 1), P(0, 1e-9) });
        Eq(Balance.MaxSuggestion, r.Extra[1], "ritmo: teto");
        Eq(Balance.MaxSuggestion, Balance.SafeCeil(double.NaN), "NaN vira teto");
        Eq(Balance.MaxSuggestion, Balance.SafeCeil(double.PositiveInfinity), "infinito vira teto");
        Eq(0, Balance.ExtraForDeadline(double.NaN, 1, 1, 60), "NaN no que falta: nada");
        Eq(Balance.MaxSuggestion, Balance.GeneratorsNeeded(-1e18, 0, 1), "geradores: teto");
        Eq(0, Balance.GeneratorsNeeded(double.NaN, 0, 1), "geradores: NaN não sugere");
    }

    private static void TestSaveIntegrity()
    {
        var s = new SaveIntegrity();
        Eq(true, s.ShouldBlock(false, false), "sem conferir, sem a leitura do mod: bloqueia");
        Eq(false, s.ShouldBlock(true, false), "com a leitura do mod: nunca bloqueia");
        s.Observe(120);
        Eq(false, s.ShouldBlock(false, false), "conferido e íntegro: salva");
        s.Reset();
        s.Observe(7999);
        Eq(true, s.ShouldBlock(false, false), "no limite: bloqueia");
        s.Observe(10); // jogador tirou itens depois
        Eq(true, s.ShouldBlock(false, false), "suspeita continua na mesma sessão");
        Eq(false, s.ShouldBlock(false, true), "liberação explícita para recuperar");
        s.Reset();
        s.Observe(null);
        Eq(true, s.ShouldBlock(false, false), "não deu para conferir: bloqueia");
        s.Observe(50);
        s.Failed();
        Eq(true, s.ShouldBlock(false, false), "erro na conferência: bloqueia");
    }

    private static void TestFillTo()
    {
        // Ritmos 0,83 / 1,50 / 0,60 (soma 2,93); alvo 6,0 -> nível 2,0 nas três.
        var p = new List<Balance.Pace> { P(0.83, 0.15), P(1.50, 0.30), P(0.60, 0.20) };
        var e = Balance.FillTo(p, 6.0);
        Eq(8, e[0], "oxigênio: (2,0 − 0,83) / 0,15 = 7,8 → 8");
        Eq(2, e[1], "calor: (2,0 − 1,5) / 0,3 = 1,67 → 2");
        Eq(7, e[2], "pressão: (2,0 − 0,6) / 0,2 = 7");
        // Alvo pequeno: só as mais lentas sobem (nível 0,83 entre pressão e oxigênio).
        e = Balance.FillTo(p, 2.93 + 0.23);
        Eq(0, e[1], "calor já está acima do nível");
        Eq(true, e[2] >= 1 && e[0] <= 1, "pressão sobe primeiro");
        // Já atinge: nada.
        e = Balance.FillTo(p, 2.0);
        Eq(0, e[0] + e[1] + e[2], "já no alvo");
        // Medida sem construção conta como fixa; ritmo fixo de fora também.
        e = Balance.FillTo(new List<Balance.Pace> { P(1, 0.5), P(3, 0) }, 6.0, 1.0);
        Eq(2, e[0], "6 − 1 fixo − 3 sem construção = 2 -> +1 -> 2 construções");
        Eq(Balance.MaxSuggestion, Balance.FillTo(new List<Balance.Pace> { P(0, 1e-9) }, 1e9)[0], "teto");
    }

    private static void TestReplacement()
    {
        // 13 Brocas T1 (0,2 cada = 2,6) por Brocas T3 de 1,5: 2,6 / 1,5 = 1,73 -> 2.
        Eq(2, Balance.Replacement(13, 0.2, 1.5), "13 × T1 -> 2 × T3");
        Eq(0, Balance.Replacement(1, 0.2, 1.5), "uma só: não troca por uma");
        Eq(0, Balance.Replacement(5, 1.5, 1.5), "mesma força: não compensa");
        Eq(0, Balance.Replacement(5, 1.5, 0.2), "nova pior: não");
        Eq(1, Balance.Replacement(2, 1, 3), "2 de 1 -> 1 de 3");
    }

    private static void TestExtraForDeadline()
    {
        // faltam 7200, sobe 1/s (2 h); prazo 1 h -> precisa 2/s -> +1/s -> cada uma dá 0,3 -> 4
        Eq(4, Balance.ExtraForDeadline(7200, 1, 0.3, 3600), "prazo: 4 a mais");
        Eq(0, Balance.ExtraForDeadline(3000, 1, 0.3, 3600), "prazo: já chega");
        Eq(2, Balance.ExtraForDeadline(3600, 0, 0.5, 3600), "prazo: parado");
        Eq(-1, Balance.ExtraForDeadline(100, 0, 0, 3600), "prazo: sem construção");
        Eq(0, Balance.ExtraForDeadline(0, 0, 1, 3600), "prazo: nada falta");
    }

    private static void TestGeneratorsNeeded()
    {
        Eq(0, Balance.GeneratorsNeeded(5, 3, 1.2), "sobra energia");
        Eq(3, Balance.GeneratorsNeeded(1, 4, 1.2), "faltam 3 kW: 3 geradores de 1,2");
        Eq(-1, Balance.GeneratorsNeeded(0, 2, 0), "nenhum gerador liberado");
    }

    // ---------- rede ----------

    private static void TestWelcomeRoundTrip()
    {
        var w = new Protocol.Welcome { Version = "0.11.2", StackSize = 100, Machines = false, Optimizer = true, Rockets = false, Uninstall = true };
        Eq(true, Protocol.TryParseWelcome(Protocol.FormatWelcome(w), 1000, out var r), "lê o que escreveu");
        Eq("0.11.2", r.Version, "versão");
        Eq(100, r.StackSize, "pilha");
        Eq(false, r.Machines, "máquinas");
        Eq(true, r.Optimizer, "otimizador");
        Eq(false, r.Rockets, "foguetes");
        Eq(true, r.Uninstall, "desinstalação");
    }

    private static void TestWelcomeIncompatible()
    {
        Eq(true, Protocol.TryParseWelcome("W|0.11.0|2000", 1000, out var big), "lê");
        Eq(false, big.Compatible, "pilha acima do máximo do convidado");
        Eq(true, Protocol.TryParseWelcome("W|9.0|250|1|1|1|0|P99", 1000, out var future), "lê");
        Eq(false, future.Compatible, "formato mais novo");
        Eq(true, Protocol.TryParseWelcome("W|0.11.3|250|1|1|1|0|P2", 1000, out var same), "lê");
        Eq(true, same.Compatible, "mesmo formato");
    }

    private static void TestWelcomeOldHost()
    {
        // Anfitrião com a 0.11.0 mandava só versão e pilha.
        Eq(true, Protocol.TryParseWelcome("W|0.11.0|250", 1000, out var r), "formato antigo");
        Eq(true, r.Machines && r.Optimizer && r.Rockets && !r.Uninstall, "padrões");
    }

    private static void TestWelcomeRejectsGarbage()
    {
        Eq(false, Protocol.TryParseWelcome("W|x", 1000, out _), "curta");
        Eq(false, Protocol.TryParseWelcome("W|1|-5", 1000, out _), "pilha negativa");
        Eq(false, Protocol.TryParseWelcome("X|1|250", 1000, out _), "tipo errado");
        Eq(false, Protocol.TryParseWelcome(null, 1000, out _), "nula");
        Protocol.TryParseWelcome("W|1|999999", 1000, out var r);
        Eq(false, r.Compatible, "pilha absurda não é aceita");
    }

    private static void TestWelcomeStrict()
    {
        Eq(true, Protocol.TryParseWelcome("W|0.11.4|250|1|1|2|0|P2", 1000, out var badFlag), "lê");
        Eq(false, badFlag.Compatible, "flag desconhecida");
        Eq(false, Protocol.TryParseWelcome("W|<script>|250", 1000, out _), "versão com caracteres estranhos");
        Eq(false, Protocol.TryParseWelcome("W||250", 1000, out _), "versão vazia");
        Eq(true, Protocol.TryParseWelcome("W|0.11.4|250|1|1|1|0|P0", 1000, out var p0), "lê");
        Eq(false, p0.Compatible, "formato 0 não existe");
    }

    private static void TestBufferRequest()
    {
        Eq(true, Protocol.TryParseBufferRequest("B|123|1", out int id, out bool on), "válido");
        Eq(123, id, "id");
        Eq(true, on, "ligado");
        Eq(false, Protocol.TryParseBufferRequest("B|123|2", out _, out _), "valor inválido");
        Eq(false, Protocol.TryParseBufferRequest("B|-1|1", out _, out _), "id negativo");
        Eq(false, Protocol.TryParseBufferRequest("B|abc|1", out _, out _), "id não numérico");
        Eq(false, Protocol.TryParseBufferRequest("B|1|1|extra", out _, out _), "campos a mais");
    }

    private static void TestIdList()
    {
        var set = Protocol.ParseIdList("1, 2,x,,3,-4");
        Eq(3, set.Count, "só ids válidos");
        Eq(0, Protocol.ParseIdList("").Count, "vazia");
        Eq(0, Protocol.ParseIdList(null).Count, "nula");
    }

    private static void TestRateLimit()
    {
        var q = new Queue<float>();
        int allowed = 0;
        for (int i = 0; i < 20; i++) if (Protocol.RateAllow(q, 0.1f * i, 3f, 6)) allowed++;
        Eq(6, allowed, "6 pedidos em 2 segundos");
        Eq(true, Protocol.RateAllow(q, 10f, 3f, 6), "libera depois da janela");
    }

    private static void TestHighestLeadingNumber()
    {
        Eq(12, Protocol.HighestLeadingNumber(new[] { "00001_0_Ti", "00012_5_kTi_marco", "00003_x" }), "maior número, não a quantidade");
        Eq(0, Protocol.HighestLeadingNumber(new[] { "foto", "camera" }), "sem números");
        Eq(0, Protocol.HighestLeadingNumber(new string[0]), "pasta vazia");
    }

    // ---------- arquivos ----------

    private static string TempDir()
    {
        string dir = Path.Combine(Path.GetTempPath(), "wl-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void TestAtomicWriteKeepsBackup()
    {
        string f = Path.Combine(TempDir(), "sub", "a.txt");
        Files.WriteAtomic(f, "1");
        Files.WriteAtomic(f, "2");
        Eq("2", File.ReadAllText(f), "atual");
        Eq("1", File.ReadAllText(f + ".bak"), "anterior");
        Eq(false, File.Exists(f + ".tmp"), "sem temporário");
    }

    private static void TestReadFallsBackOnInvalidContent()
    {
        string f = Path.Combine(TempDir(), "floor.txt");
        Files.WriteAtomic(f, "250");
        Files.WriteAtomic(f, "lixo");
        Eq("250", Files.ReadWithBackup(f, Files.IsInt), "conteúdo inválido usa o .bak");
        Eq("lixo", Files.ReadWithBackup(f), "sem validação lê o principal");
    }

    private static void TestReadFallsBackOnMissing()
    {
        string f = Path.Combine(TempDir(), "x.txt");
        Files.WriteAtomic(f, "1,2");
        Files.WriteAtomic(f, "3");
        File.Delete(f);
        Eq("1,2", Files.ReadWithBackup(f, Files.IsIntList), "principal sumiu");
    }

    private static void TestDeleteRemovesBackupToo()
    {
        string f = Path.Combine(TempDir(), "camera.txt");
        Files.WriteAtomic(f, "a");
        Files.WriteAtomic(f, "b");
        Files.DeleteWithBackup(f);
        Eq(null, Files.ReadWithBackup(f), "câmera removida não volta");
    }

    private static void TestCorruptedMainKeepsGoodBackup()
    {
        string f = Path.Combine(TempDir(), "buffers.txt");
        Files.WriteAtomic(f, "1,2", Files.IsIntList);
        Files.WriteAtomic(f, "3,4", Files.IsIntList);      // .bak = 1,2
        File.WriteAllText(f, "lixo");                       // principal corrompido
        Files.WriteAtomic(f, "5", Files.IsIntList);         // não pode virar .bak
        Eq("5", File.ReadAllText(f), "novo principal");
        Eq("1,2", File.ReadAllText(f + ".bak"), "último .bak bom preservado");
    }

    private static void TestCameraValidation()
    {
        Eq(true, Protocol.TryParseCamera("1;2;3;0;0;0;1;60", out var v), "câmera normal");
        Eq(60f, v[7], "fov");
        Eq(true, Protocol.TryParseCamera("1;2;3;0;0;0;1.05;60", out var n), "quaternion quase unitário é normalizado");
        Eq(true, Math.Abs(n[6] - 1f) < 1e-5, "normalizado");
        Eq(false, Protocol.TryParseCamera("1;2;3;0;0;0;0;60", out _), "quaternion nulo");
        Eq(false, Protocol.TryParseCamera("NaN;2;3;0;0;0;1;60", out _), "NaN");
        Eq(false, Protocol.TryParseCamera("1;2;3;0;0;0;1;Infinity", out _), "infinito");
        Eq(false, Protocol.TryParseCamera("1;2;3;0;0;0;1;0", out _), "fov zero");
        Eq(false, Protocol.TryParseCamera("1;2;3;0;0;0;1;200", out _), "fov acima de 179");
        Eq(false, Protocol.TryParseCamera("1;2;3", out _), "incompleta");
    }

    private static void TestValidators()
    {
        Eq(true, Files.IsInt(" 25 "), "int com espaço");
        Eq(false, Files.IsInt("25a"), "int inválido");
        Eq(true, Files.IsIntList(""), "lista vazia");
        Eq(false, Files.IsIntList("1,a"), "lista inválida");
    }

    private static void TestBeaconIcons()
    {
        var at = BeaconIconsFormat.Quantize(123.44f, -5.06f, 900.06f);
        Eq("1234;-51;9001", at.ToString(), "posição em decímetros");
        var icons = new Dictionary<BeaconIconsFormat.Pos, string> { [at] = "Iron", [BeaconIconsFormat.Quantize(0, 0, 0)] = "Vegetube2" };
        string text = BeaconIconsFormat.Format(icons);
        Eq(true, BeaconIconsFormat.IsValidFile(text), "arquivo gerado é válido");
        var back = BeaconIconsFormat.Parse(text);
        Eq(2, back.Count, "lê as duas entradas");
        Eq("Iron", back[at], "item de volta");
        // Arredondamento diferente no convidado: acha a mesma posição.
        Eq(true, BeaconIconsFormat.TryFindNear(back, BeaconIconsFormat.Quantize(123.9f, -5.0f, 900.0f), out var near) && near.Equals(at), "tolerância de 1 m");
        Eq(false, BeaconIconsFormat.TryFindNear(back, BeaconIconsFormat.Quantize(130f, -5f, 900f), out _), "6,5 m longe não é o mesmo");
        // Entradas ruins: ignoradas na leitura, recusadas como arquivo.
        Eq(1, BeaconIconsFormat.Parse("1;2;3;Iron/x;2;3;Iron/1;2;3;a|b/1;2;Iron").Count, "só a entrada boa");
        Eq(false, BeaconIconsFormat.IsValidFile("1;2;3;Iron/lixo"), "arquivo com lixo");
        Eq(true, BeaconIconsFormat.IsValidFile(""), "arquivo vazio vale");
        Eq(false, BeaconIconsFormat.ValidId("Ferro é"), "id com acento/espaço");
        // Pedido do convidado.
        string req = BeaconIconsFormat.FormatRequest(at, "Iron");
        Eq(true, BeaconIconsFormat.TryParseRequest(req, out var rAt, out var rId) && rAt.Equals(at) && rId == "Iron", "pedido de ida e volta");
        Eq(true, BeaconIconsFormat.TryParseRequest("I|1;2;3|", out _, out var none) && none == "", "pedido para tirar o ícone");
        Eq(false, BeaconIconsFormat.TryParseRequest("I|1;2|Iron", out _, out _), "posição incompleta");
        Eq(false, BeaconIconsFormat.TryParseRequest("I|1;2;3|a/b", out _, out _), "id inválido");
    }

    private static void TestGuestServices()
    {
        var w = new Protocol.Welcome { Version = "0.91.0", StackSize = 250, GuestServices = true };
        string text = Protocol.FormatWelcome(w);
        Eq(true, Protocol.TryParseWelcome(text, 999, out var back) && back.GuestServices && back.Compatible, "anfitrião novo avisa que atende convidados");
        Eq(true, Protocol.TryParseWelcome("W|0.90.4|250|1|1|1|0|P2", 999, out var old) && !old.GuestServices && old.Compatible, "anfitrião antigo: sem atendimento, regras valem");
        var stored = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Iron", 12), new KeyValuePair<string, int>("Cobalt", 3) };
        string res = Protocol.FormatStoreResult('-', 2, stored);
        Eq(true, Protocol.TryParseStoreResult(res, out char r, out int refused, out var list) && r == '-' && refused == 2 && list.Count == 2 && list[0].Value == 12, "resultado do K de ida e volta");
        Eq(true, Protocol.TryParseStoreResult("k|c|0|", out char c, out _, out var none) && c == 'c' && none.Count == 0, "nenhum baú perto");
        Eq(false, Protocol.TryParseStoreResult("k|x|0|", out _, out _, out _), "motivo desconhecido");
        Eq(false, Protocol.TryParseStoreResult("k|-|0|Iron:abc", out _, out _, out _), "quantidade inválida");
        Eq(false, Protocol.TryParseStoreResult("k|-|-1|", out _, out _, out _), "recusados negativo");
    }
}
