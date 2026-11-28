using System.IO;

namespace WardensLogistics.Core
{
    /// <summary>
    /// Gravação segura de arquivos pequenos do mod (buffers, progressão, câmeras do timelapse):
    /// escreve num arquivo temporário e só então troca pelo definitivo, guardando a versão
    /// anterior em ".bak". Uma queda no meio da gravação nunca deixa o arquivo pela metade.
    /// </summary>
    internal static class Files
    {
        public static void WriteAtomic(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, text);
            if (File.Exists(path))
            {
                try { File.Replace(tmp, path, path + ".bak"); return; }
                catch (IOException) { /* algumas unidades não suportam Replace: cai no caminho abaixo */ }
                File.Copy(path, path + ".bak", true);
                File.Delete(path);
            }
            File.Move(tmp, path);
        }

        /// <summary>Lê o arquivo; se ele sumiu ou não abre, tenta a cópia ".bak".</summary>
        public static string ReadWithBackup(string path)
        {
            foreach (var p in new[] { path, path + ".bak" })
            {
                try { if (File.Exists(p)) return File.ReadAllText(p); }
                catch (IOException) { }
            }
            return null;
        }
    }
}
