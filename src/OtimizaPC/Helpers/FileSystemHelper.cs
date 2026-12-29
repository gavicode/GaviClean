using System.IO;

namespace OtimizaPC.Helpers;

public static class FileSystemHelper
{
    /// <summary>
    /// Enumera arquivos recursivamente ignorando pastas sem permissão de acesso e
    /// link simbólicos/reparse points (evita loops e contagem duplicada de espaço).
    /// </summary>
    public static IEnumerable<FileInfo> EnumerarArquivosComSeguranca(string pastaRaiz, CancellationToken ct = default, Func<string, bool>? devePular = null)
    {
        var pilha = new Stack<string>();
        pilha.Push(pastaRaiz);

        while (pilha.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            var pastaAtual = pilha.Pop();

            if (devePular != null && devePular(pastaAtual))
                continue;

            IEnumerable<string> subpastas = Array.Empty<string>();
            try
            {
                var dirInfo = new DirectoryInfo(pastaAtual);
                if (dirInfo.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    continue;

                subpastas = Directory.EnumerateDirectories(pastaAtual);
            }
            catch (UnauthorizedAccessException) { }
            catch (DirectoryNotFoundException) { }
            catch (IOException) { }

            foreach (var sub in subpastas)
                pilha.Push(sub);

            IEnumerable<string> arquivos = Array.Empty<string>();
            try
            {
                arquivos = Directory.EnumerateFiles(pastaAtual);
            }
            catch (UnauthorizedAccessException) { }
            catch (DirectoryNotFoundException) { }
            catch (IOException) { }

            foreach (var arquivo in arquivos)
            {
                ct.ThrowIfCancellationRequested();
                FileInfo? info = null;
                try
                {
                    info = new FileInfo(arquivo);
                    if (info.Attributes.HasFlag(FileAttributes.ReparsePoint))
                        continue;
                }
                catch (UnauthorizedAccessException) { info = null; }
                catch (IOException) { info = null; }

                if (info != null)
                    yield return info;
            }
        }
    }

    public static long CalcularTamanhoPasta(string caminho, CancellationToken ct = default)
    {
        long total = 0;
        foreach (var arquivo in EnumerarArquivosComSeguranca(caminho, ct))
        {
            try { total += arquivo.Length; }
            catch (IOException) { }
        }
        return total;
    }

    /// <summary>
    /// Calcula tamanho total e a data de modificação mais recente dentro da pasta
    /// (incluindo subpastas) numa única varredura. A data mais recente é o sinal mais
    /// confiável de que algo ainda está em uso - muito mais confiável do que tentar
    /// adivinhar pelo nome da pasta.
    /// </summary>
    public static (long TamanhoBytes, DateTime UltimaModificacaoUtc) AnalisarPasta(string caminho, CancellationToken ct = default)
    {
        long total = 0;
        var ultima = DateTime.MinValue;

        try { ultima = new DirectoryInfo(caminho).LastWriteTimeUtc; }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        foreach (var arquivo in EnumerarArquivosComSeguranca(caminho, ct))
        {
            try
            {
                total += arquivo.Length;
                if (arquivo.LastWriteTimeUtc > ultima)
                    ultima = arquivo.LastWriteTimeUtc;
            }
            catch (IOException) { }
        }

        return (total, ultima);
    }

    /// <summary>
    /// Endereço real de uma pasta, com todos os atalhos (junções e links simbólicos) do caminho
    /// resolvidos. Null quando não dá para saber.
    /// </summary>
    public static string? CaminhoReal(string pasta) => CaminhoReal(pasta, saltos: 0);

    private static bool MesmaPasta(string a, string b) =>
        string.Equals(Path.TrimEndingDirectorySeparator(a), Path.TrimEndingDirectorySeparator(b), StringComparison.OrdinalIgnoreCase);

    private static string? CaminhoReal(string pasta, int saltos)
    {
        try
        {
            var completo = Path.TrimEndingDirectorySeparator(Path.GetFullPath(pasta));
            var pai = Path.GetDirectoryName(completo);
            if (pai == null) return completo; // raiz do disco

            var destino = new DirectoryInfo(completo).ResolveLinkTarget(returnFinalTarget: true);
            // Um disco montado nesta pasta pode responder com a própria pasta: aí ela já é o endereço real.
            if (destino != null && !MesmaPasta(destino.FullName, completo))
                return saltos < 40 ? CaminhoReal(destino.FullName, saltos + 1) : null;

            var paiReal = CaminhoReal(pai, saltos);
            return paiReal == null ? null : Path.Combine(paiReal, Path.GetFileName(completo));
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    /// <summary>
    /// Confere, logo antes de apagar, se a pasta de um item ainda é a mesma da varredura: a raiz continua
    /// no mesmo endereço real e nenhuma pasta entre ela e o item virou atalho. Se algo foi trocado depois
    /// da varredura, apagar por esse caminho atingiria outro lugar do disco - grave com o programa elevado.
    /// </summary>
    public static bool ContinuaNoMesmoLugar(string raiz, string? raizRealNaVarredura, string pastaDoItem)
    {
        if (raizRealNaVarredura == null) return false;

        var limite = Path.TrimEndingDirectorySeparator(Path.GetFullPath(raiz));
        var pasta = Path.TrimEndingDirectorySeparator(Path.GetFullPath(pastaDoItem));

        while (pasta.Length > limite.Length)
        {
            try
            {
                if (File.GetAttributes(pasta).HasFlag(FileAttributes.ReparsePoint))
                    return false;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }

            var pai = Path.GetDirectoryName(pasta);
            if (pai == null) return false;
            pasta = pai;
        }

        return string.Equals(pasta, limite, StringComparison.OrdinalIgnoreCase)
            && string.Equals(CaminhoReal(limite), raizRealNaVarredura, StringComparison.OrdinalIgnoreCase);
    }

    public static bool TentarExcluirArquivo(string caminho)
    {
        try
        {
            var info = new FileInfo(caminho);
            if (info.IsReadOnly)
                info.IsReadOnly = false;
            info.Delete();
            return true;
        }
        catch (UnauthorizedAccessException) { return false; }
        catch (IOException) { return false; }
    }

    public static bool TentarExcluirPasta(string caminho)
    {
        try
        {
            Directory.Delete(caminho, recursive: true);
            return true;
        }
        catch (UnauthorizedAccessException) { return false; }
        catch (IOException) { return false; }
    }
}
