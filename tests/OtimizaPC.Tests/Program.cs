using System.Globalization;
using OtimizaPC.Helpers;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var falhas = 0;

void Teste(string nome, Action<string> corpo)
{
    var pasta = Directory.CreateTempSubdirectory("otimizapc-").FullName;
    try
    {
        corpo(pasta);
        Console.WriteLine($"ok   {nome}");
    }
    catch (Exception erro)
    {
        falhas++;
        Console.WriteLine($"ERRO {nome}: {erro.Message}");
    }
    finally
    {
        Directory.Delete(pasta, recursive: true);
    }
}

static void Igual<T>(T esperado, T veio)
{
    if (!EqualityComparer<T>.Default.Equals(esperado, veio))
        throw new InvalidOperationException($"esperado '{esperado}', veio '{veio}'");
}

static string Criar(string conteudo, params string[] partes)
{
    var caminho = Path.Combine(partes);
    Directory.CreateDirectory(Path.GetDirectoryName(caminho)!);
    File.WriteAllText(caminho, conteudo);
    return caminho;
}

Teste("tamanho em texto", _ =>
{
    Igual("0 B", FormatHelper.FormatarBytes(-1));
    Igual("1023 B", FormatHelper.FormatarBytes(1023));
    Igual("1.5 KB", FormatHelper.FormatarBytes(1536));
    Igual("2048 TB", FormatHelper.FormatarBytes(2L << 50));
});

Teste("a varredura acha tudo e não entra em atalhos", pasta =>
{
    Criar("abc", pasta, "alvo", "a.tmp");
    Criar("de", pasta, "alvo", "sub", "b.tmp");
    Criar("fora", pasta, "fora", "documento.txt");
    Directory.CreateSymbolicLink(Path.Combine(pasta, "alvo", "atalho"), Path.Combine(pasta, "fora"));
    Directory.CreateSymbolicLink(Path.Combine(pasta, "alvo", "laco"), Path.Combine(pasta, "alvo"));

    var alvo = Path.Combine(pasta, "alvo");
    var nomes = FileSystemHelper.EnumerarArquivosComSeguranca(alvo).Select(f => f.Name).Order();
    Igual("a.tmp b.tmp", string.Join(" ", nomes));
    Igual(5L, FileSystemHelper.CalcularTamanhoPasta(alvo));
});

Teste("pasta trocada por atalho depois da varredura é percebida", pasta =>
{
    var raiz = Path.Combine(pasta, "temp");
    var doItem = Path.GetDirectoryName(Criar("x", raiz, "app", "cache", "a.tmp"))!;
    Criar("importante", pasta, "sistema", "cache", "a.tmp");
    var real = FileSystemHelper.CaminhoReal(raiz);
    Igual(true, FileSystemHelper.ContinuaNoMesmoLugar(raiz, real, doItem));
    Igual(true, FileSystemHelper.ContinuaNoMesmoLugar(raiz + Path.DirectorySeparatorChar, real, raiz));

    Directory.Delete(Path.Combine(raiz, "app"), recursive: true);
    Directory.CreateSymbolicLink(Path.Combine(raiz, "app"), Path.Combine(pasta, "sistema"));
    Igual(false, FileSystemHelper.ContinuaNoMesmoLugar(raiz, real, doItem));
});

Teste("raiz trocada por atalho depois da varredura é percebida", pasta =>
{
    var raiz = Path.Combine(pasta, "perfil", "temp");
    Criar("x", raiz, "a.tmp");
    Criar("importante", pasta, "sistema", "temp", "a.tmp");
    var real = FileSystemHelper.CaminhoReal(raiz);

    Directory.Delete(raiz, recursive: true);
    Directory.CreateSymbolicLink(raiz, Path.Combine(pasta, "sistema", "temp"));
    Igual(false, FileSystemHelper.ContinuaNoMesmoLugar(raiz, real, raiz));
});

Teste("pasta acima da raiz trocada por atalho é percebida", pasta =>
{
    var raiz = Path.Combine(pasta, "perfil", "temp");
    Criar("x", raiz, "a.tmp");
    Criar("importante", pasta, "sistema", "temp", "a.tmp");
    var real = FileSystemHelper.CaminhoReal(raiz);

    Directory.Delete(Path.Combine(pasta, "perfil"), recursive: true);
    Directory.CreateSymbolicLink(Path.Combine(pasta, "perfil"), Path.Combine(pasta, "sistema"));
    Igual(false, FileSystemHelper.ContinuaNoMesmoLugar(raiz, real, raiz));
});

Teste("perfil que já morava em outro disco continua podendo ser limpo", pasta =>
{
    Criar("x", pasta, "outro-disco", "temp", "a.tmp");
    Directory.CreateSymbolicLink(Path.Combine(pasta, "perfil"), Path.Combine(pasta, "outro-disco"));
    var raiz = Path.Combine(pasta, "perfil", "temp");
    Igual(1, FileSystemHelper.EnumerarArquivosComSeguranca(raiz).Count());
    Igual(true, FileSystemHelper.ContinuaNoMesmoLugar(raiz, FileSystemHelper.CaminhoReal(raiz), raiz));
});

Teste("item fora da raiz é recusado", pasta =>
{
    var raiz = Path.Combine(pasta, "temp");
    var vizinha = Path.GetDirectoryName(Criar("x", pasta, "temporario", "a.tmp"))!;
    Directory.CreateDirectory(raiz);
    Igual(false, FileSystemHelper.ContinuaNoMesmoLugar(raiz, FileSystemHelper.CaminhoReal(raiz), vizinha));
});

Teste("excluir pasta não apaga o destino de um atalho dentro dela", pasta =>
{
    var documento = Criar("importante", pasta, "documentos", "contrato.txt");
    Criar("x", pasta, "residuo", "a.tmp");
    Directory.CreateSymbolicLink(Path.Combine(pasta, "residuo", "atalho"), Path.Combine(pasta, "documentos"));
    Igual(true, FileSystemHelper.TentarExcluirPasta(Path.Combine(pasta, "residuo")));
    Igual(true, File.Exists(documento));
});

Teste("excluir arquivo somente leitura", pasta =>
{
    var arquivo = Criar("x", pasta, "a.tmp");
    new FileInfo(arquivo).IsReadOnly = true;
    Igual(true, FileSystemHelper.TentarExcluirArquivo(arquivo));
    Igual(false, File.Exists(arquivo));
});

if (OperatingSystem.IsWindows())
{
    Teste("os programas do Windows são chamados pelo caminho completo", _ =>
    {
        foreach (var programa in new[] { ProgramasDoWindows.Powercfg, ProgramasDoWindows.Defrag, ProgramasDoWindows.Explorer })
            Igual(true, Path.IsPathFullyQualified(programa) && File.Exists(programa));
    });
}

Console.WriteLine(falhas == 0 ? "todos os testes passaram" : $"{falhas} teste(s) com erro");
return falhas == 0 ? 0 : 1;
