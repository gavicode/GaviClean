using System.IO;

namespace OtimizaPC.Helpers;

/// <summary>
/// Caminho completo dos programas do Windows que o OtimizaPC chama. Só com o nome, o Windows procura
/// primeiro na pasta do próprio OtimizaPC (ex.: Downloads), e um "powercfg.exe" falso deixado ali
/// rodaria no lugar do verdadeiro, com as mesmas permissões.
/// </summary>
public static class ProgramasDoWindows
{
    public static string Powercfg => Path.Combine(Environment.SystemDirectory, "powercfg.exe");

    public static string Defrag => Path.Combine(Environment.SystemDirectory, "defrag.exe");

    public static string Explorer =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
}
