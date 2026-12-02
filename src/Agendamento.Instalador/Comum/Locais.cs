namespace AgendamentoLocal.Instalacao;

/// <summary>Onde o sistema fica instalado e onde ficam os dados (que sobrevivem a atualizações).</summary>
public static class Locais
{
    public const string NomeServico = "AgendamentoService";
    public const string NomeExibicao = "Agendamento - Servidor";
    public const string Descricao = "Servidor local do sistema de agendamento: API, portal web (porta 3030) e sincronização com o app.";
    public const string Executavel = "Agendamento.Server.exe";

    public static string Programa => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Agendamento");
    public static string Servidor => Path.Combine(Programa, "servidor");
    public static string Config => Path.Combine(Programa, "config");
    public static string ArquivoConfig => Path.Combine(Config, "appsettings.json");

    public static string Dados => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Agendamento");
    public static string Logs => Path.Combine(Dados, "logs");

    public static string[] PastasDeDados => [Path.Combine(Dados, "data"), Logs, Path.Combine(Dados, "backups")];
}
