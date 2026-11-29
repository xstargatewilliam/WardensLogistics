namespace WardensLogistics.Core.Pure
{
    /// <summary>
    /// Estado de integridade do mundo aberto, sem nada do jogo (testado em tests/).
    /// Só importa quando a leitura própria dos inventários não carregou: o jogo volta a cortar
    /// inventários grandes em 7999 itens ao carregar. A suspeita é por sessão: uma vez vista
    /// (ou se não deu para conferir), o salvamento fica bloqueado até outro mundo ser aberto,
    /// mesmo que depois o inventário fique menor (o que sumiu continua só no arquivo).
    /// </summary>
    public sealed class SaveIntegrity
    {
        public const int VanillaSplitLimit = 7999;

        public enum State { NotChecked, Intact, Suspect }

        public State Current { get; private set; } = State.NotChecked;

        /// <summary>Mundo novo: começa sem conferir.</summary>
        public void Reset() => Current = State.NotChecked;

        /// <summary>Resultado de uma conferência: o maior inventário, ou null se não deu para conferir.</summary>
        public void Observe(int? largestInventory)
        {
            if (Current == State.Suspect) return; // a suspeita não volta atrás na mesma sessão
            if (largestInventory == null) return;
            Current = largestInventory.Value >= VanillaSplitLimit ? State.Suspect : State.Intact;
        }

        /// <summary>Conferência que deu erro: tratada como suspeita.</summary>
        public void Failed() => Current = State.Suspect;

        /// <summary>
        /// Bloquear o salvamento? Com a leitura do mod funcionando, nunca. Sem ela, bloqueia
        /// se houve suspeita ou se o mundo ainda não foi conferido. O jogador pode liberar
        /// explicitamente (AllowUnsafeSaves) para recuperar.
        /// </summary>
        public bool ShouldBlock(bool loaderOk, bool allowUnsafe)
        {
            if (loaderOk || allowUnsafe) return false;
            return Current != State.Intact;
        }
    }
}
