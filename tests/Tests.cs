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
        // O que sai mais o que fica é sempre o total: nada some nem duplica.
        var keys = Items(("a", 120), ("b", 75), ("c", 3));
        int dropped = StackMath.DropUntilFits(keys, 50, 3);
        Eq(keys.Count, (keys.Count - dropped) + dropped, "conservação");
        Eq(true, StackMath.Slots(keys.GetRange(0, keys.Count - dropped), 50) <= 3, "o que fica cabe");
    }

    private static void TestCartFits()
    {
        Eq(true, StackMath.CartFits(new[] { 250, 250 }, 250, 2), "2 pilhas cheias em 2 espaços");
        Eq(false, StackMath.CartFits(new[] { 251, 1 }, 250, 2), "251 + 1 precisa de 3");
        Eq(true, StackMath.CartFits(new[] { 0, 0 }, 250, 0), "carrinho vazio");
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
        Eq(1000, r.StackSize, "pilha limitada ao máximo");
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

    private static void TestValidators()
    {
        Eq(true, Files.IsInt(" 25 "), "int com espaço");
        Eq(false, Files.IsInt("25a"), "int inválido");
        Eq(true, Files.IsIntList(""), "lista vazia");
        Eq(false, Files.IsIntList("1,a"), "lista inválida");
    }
}
