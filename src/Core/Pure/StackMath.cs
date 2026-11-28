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
        /// Quantos itens a logística pode mandar para um baú de pedido sem nunca passar do
        /// número de espaços, qualquer que seja a mistura entre os tipos pedidos (o jogo não
        /// separa a reserva por tipo).
        /// - Com <paramref name="freeSlots"/> espaços livres e <paramref name="demandedTypes"/>
        ///   tipos pedidos: o maior total que cabe em qualquer mistura (ver a conta abaixo).
        /// - Sem espaço livre: só o menor espaço que falta nas pilhas abertas dos tipos que
        ///   ainda cabem.
        /// </summary>
        public static int SafeDemandCapacity(int freeSlots, int demandedTypes, int stackSize, int minPartialRoom)
        {
            // Acima da capacidade (mais pilhas que espaços, por exemplo depois de diminuir o
            // tamanho da pilha): nada entra, nem nas pilhas abertas.
            if (freeSlots < 0) return 0;
            if (freeSlots == 0) return minPartialRoom > 0 ? minPartialRoom : 0;
            if (demandedTypes <= 1) return freeSlots * stackSize + (minPartialRoom > 0 ? minPartialRoom : 0);
            // Pior mistura para C itens de k tipos: k − 1 tipos com 1 item e o resto num só,
            // ocupando k + floor((C − k) / pilha) espaços. Cabe enquanto isso ≤ livres:
            // C ≤ (livres − k + 1) × pilha + k − 1. Com mais tipos que livres + 1, só "livres".
            int k = System.Math.Min(demandedTypes, freeSlots + 1);
            long capacity = (long)(freeSlots + 1 - k) * stackSize + k - 1;
            return (int)System.Math.Min(int.MaxValue / 2, capacity);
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
