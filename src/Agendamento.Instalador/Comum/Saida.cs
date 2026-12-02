using System.Text;

namespace AgendamentoLocal.Instalacao;

/// <summary>Mensagens na tela e, ao mesmo tempo, no arquivo de log da instalação.</summary>
public sealed class Saida : IDisposable
{
    readonly StreamWriter? _log;

    public Saida(string? arquivoLog)
    {
        Console.OutputEncoding = Encoding.UTF8;

        if (arquivoLog is null)
            return;

        Directory.CreateDirectory(Path.GetDirectoryName(arquivoLog)!);
        _log = new StreamWriter(arquivoLog, append: true, Encoding.UTF8) { AutoFlush = true };
    }

    public void Titulo(string texto) => Escrever($"\n=== {texto} ===\n", ConsoleColor.Cyan);

    public void Etapa(int numero, int total, string texto) => Escrever($"[{numero}/{total}] {texto}", ConsoleColor.White);

    public void Info(string texto) => Escrever($"      {texto}", ConsoleColor.Gray);

    public void Sucesso(string texto) => Escrever(texto, ConsoleColor.Green);

    public void Aviso(string texto) => Escrever($"Atenção: {texto}", ConsoleColor.Yellow);

    public void Erro(string texto) => Escrever($"Erro: {texto}", ConsoleColor.Red);

    public void Registrar(string texto) => _log?.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {texto}");

    void Escrever(string texto, ConsoleColor cor)
    {
        Console.ForegroundColor = cor;
        Console.WriteLine(texto);
        Console.ResetColor();
        Registrar(texto.Trim());
    }

    public void Dispose() => _log?.Dispose();
}
