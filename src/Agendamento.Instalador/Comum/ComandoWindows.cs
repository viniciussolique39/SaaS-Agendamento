using System.Diagnostics;

namespace AgendamentoLocal.Instalacao;

/// <summary>Executa ferramentas do próprio Windows (sc.exe, netsh) e registra a saída no log.</summary>
public sealed class ComandoWindows(Saida saida)
{
    public int Executar(string programa, params string[] argumentos)
    {
        var inicio = new ProcessStartInfo(programa)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var argumento in argumentos)
            inicio.ArgumentList.Add(argumento);

        using var processo = Process.Start(inicio)!;
        var texto = processo.StandardOutput.ReadToEnd() + processo.StandardError.ReadToEnd();
        processo.WaitForExit();

        saida.Registrar($"> {programa} {string.Join(' ', argumentos)} => {processo.ExitCode} {texto.Trim()}");
        return processo.ExitCode;
    }

    public void ExecutarOuFalhar(string programa, params string[] argumentos)
    {
        if (Executar(programa, argumentos) != 0)
            throw new InvalidOperationException($"Falha ao executar {programa} {argumentos.FirstOrDefault()}. Veja o log da instalação.");
    }
}
