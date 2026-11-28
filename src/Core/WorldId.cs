using System.IO;
using SpaceCraft;

namespace WardensLogistics.Core
{
    /// <summary>
    /// Identidade do mundo para os arquivos do mod (buffers, progressão): nome do save mais
    /// a semente do mundo. O jogo reaproveita nomes de save ("Standard-1"); um mundo novo
    /// com o mesmo nome tem outra semente e não herda arquivos do anterior.
    /// Arquivos antigos, só com o nome, são lidos uma vez e regravados no formato novo.
    /// </summary>
    internal static class WorldId
    {
        public static string Folder(string kind) => Path.Combine(BepInEx.Paths.ConfigPath, "WardensLogistics", kind);

        private static string Safe(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s;
        }

        /// <summary>Caminho do arquivo deste mundo; <paramref name="legacy"/> é o caminho antigo (só o nome).</summary>
        public static string File(string kind, string saveName, out string legacy)
        {
            string name = Safe(saveName ?? "save");
            legacy = Path.Combine(Folder(kind), name + ".txt");
            uint seed = 0;
            try { seed = Managers.GetManager<GameSettingsHandler>()?.GetCurrentGameSettings()?.GetWorldSeed() ?? 0; }
            catch { }
            if (seed == 0) return legacy;
            return Path.Combine(Folder(kind), $"{name}-{seed:x8}.txt");
        }

        /// <summary>Lê o arquivo do mundo; se não existe, tenta o antigo (só com o nome).</summary>
        public static string Read(string kind, string saveName, System.Func<string, bool> isValid)
        {
            string path = File(kind, saveName, out string legacy);
            string text = Files.ReadWithBackup(path, isValid);
            if (text == null && path != legacy) text = Files.ReadWithBackup(legacy, isValid);
            return text;
        }

        public static void Write(string kind, string saveName, string text, System.Func<string, bool> isValid) =>
            Files.WriteAtomic(File(kind, saveName, out _), text, isValid);
    }
}
