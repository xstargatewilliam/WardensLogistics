using System.IO;

namespace WardensLogistics.Core
{
    /// <summary>
    /// Gravação segura de arquivos pequenos do mod (buffers, progressão, câmeras do timelapse):
    /// escreve num arquivo temporário e só então troca pelo definitivo, guardando a versão
    /// anterior em ".bak". Uma queda no meio da gravação nunca deixa o arquivo pela metade.
    /// </summary>
    public static class Files
    {
        /// <summary>Onde avisar problemas (o log do mod; nos testes, o console).</summary>
        public static System.Action<string> Warn;

        /// <param name="isValid">
        /// Se informado, o arquivo atual só vira ".bak" quando é válido; um principal
        /// corrompido é substituído sem apagar o último ".bak" bom.
        /// </param>
        public static void WriteAtomic(string path, string text, System.Func<string, bool> isValid = null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, text);
            if (File.Exists(path) && isValid != null && !SafeValid(path, isValid))
            {
                File.Delete(path); // corrompido: sai sem tocar no .bak
                File.Move(tmp, path);
                return;
            }
            if (File.Exists(path))
            {
                try { File.Replace(tmp, path, path + ".bak"); return; }
                catch (IOException) { /* algumas unidades não suportam Replace: cai no caminho abaixo */ }
                File.Copy(path, path + ".bak", true);
                File.Delete(path);
            }
            File.Move(tmp, path);
        }

        private static bool SafeValid(string path, System.Func<string, bool> isValid)
        {
            try { return isValid(File.ReadAllText(path)); }
            catch (IOException) { return false; }
        }

        /// <summary>
        /// Lê o arquivo; se ele sumiu, não abre ou tem conteúdo inválido (segundo
        /// <paramref name="isValid"/>), tenta a cópia ".bak".
        /// </summary>
        public static string ReadWithBackup(string path, System.Func<string, bool> isValid = null)
        {
            foreach (var p in new[] { path, path + ".bak" })
            {
                try
                {
                    if (!File.Exists(p)) continue;
                    string text = File.ReadAllText(p);
                    if (isValid == null || isValid(text)) return text;
                    Warn?.Invoke($"[Files] Invalid content in {p}; trying the backup.");
                }
                catch (IOException) { }
            }
            return null;
        }

        /// <summary>Apaga o arquivo e a cópia ".bak" (para não "ressuscitar" na próxima leitura).</summary>
        public static void DeleteWithBackup(string path)
        {
            foreach (var p in new[] { path, path + ".bak", path + ".tmp" })
                if (File.Exists(p)) File.Delete(p);
        }

        public static bool IsInt(string text) => int.TryParse((text ?? "").Trim(), out _);

        /// <summary>Lista de números separados por vírgula (vazia vale).</summary>
        public static bool IsIntList(string text)
        {
            foreach (var part in (text ?? "").Split(','))
                if (part.Trim().Length > 0 && !int.TryParse(part.Trim(), out _)) return false;
            return true;
        }
    }
}
