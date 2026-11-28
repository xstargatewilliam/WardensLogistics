using System.Collections.Generic;

namespace WardensLogistics.Core.Pure
{
    /// <summary>
    /// Matemática das pilhas, sem nada do jogo nem da Unity: entra uma lista de "chaves"
    /// (a identidade de cada item) e o tamanho da pilha. É o que os testes automáticos
    /// (pasta tests/) conferem; o módulo Pilhas usa estas funções.
    /// </summary>
    public static class StackMath
    {
        /// <summary>Conta mais um item da chave; devolve true se ele abre uma pilha nova.</summary>
        public static bool Add(Dictionary<string, int> counts, string key, int stackSize)
        {
            counts.TryGetValue(key, out int n);
            counts[key] = n + 1;
            return n % stackSize == 0;
        }

        /// <summary>Tira um item da chave; devolve true se uma pilha deixou de existir.</summary>
        public static bool Remove(Dictionary<string, int> counts, string key, int stackSize)
        {
            if (!counts.TryGetValue(key, out int n) || n <= 0) return false;
            counts[key] = n - 1;
            return (n - 1) % stackSize == 0;
        }

        /// <summary>Espaços ocupados: soma, por chave, de ceil(quantidade / tamanho da pilha).</summary>
        public static int Slots(IEnumerable<string> keys, int stackSize, Dictionary<string, int> counts = null)
        {
            counts = counts ?? new Dictionary<string, int>();
            int slots = 0;
            foreach (var k in keys)
                if (k != null && Add(counts, k, stackSize)) slots++;
            return slots;
        }

        /// <summary>Quanto falta para completar a pilha aberta desta quantidade (0 se não há pilha incompleta).</summary>
        public static int Room(int count, int stackSize) => count % stackSize == 0 ? 0 : stackSize - count % stackSize;

        /// <summary>
        /// Quantos itens, tirados do fim da lista, precisam sair para tudo caber em
        /// <paramref name="capacity"/> espaços. Conta uma vez e atualiza a cada retirada.
        /// </summary>
        public static int DropUntilFits(IList<string> keys, int stackSize, int capacity)
        {
            var counts = new Dictionary<string, int>();
            int slots = Slots(keys, stackSize, counts);
            int dropped = 0;
            for (int i = keys.Count - 1; i >= 0 && slots > capacity; i--)
            {
                dropped++;
                if (keys[i] != null && Remove(counts, keys[i], stackSize)) slots--;
            }
            return dropped;
        }

        /// <summary>
        /// Carrinho de compra de foguete: cabe se a soma de ceil(quantidade / pilha) por item
        /// não passa do número de espaços.
        /// </summary>
        public static bool CartFits(IEnumerable<int> quantities, int stackSize, int slots)
        {
            int used = 0;
            foreach (int q in quantities)
                if (q > 0) used += (q + stackSize - 1) / stackSize;
            return used <= slots;
        }
    }
}
