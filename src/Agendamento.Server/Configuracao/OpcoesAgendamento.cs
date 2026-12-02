namespace AgendamentoLocal.Server.Configuracao;

public sealed class OpcoesAgendamento
{
    public const string Secao = "Agendamento";

    public int Porta { get; set; } = 3030;

    // Vazio usa a pasta padrão do sistema (C:\ProgramData\Agendamento no Windows).
    // Caminho relativo é resolvido a partir da pasta do servidor.
    public string? PastaDados { get; set; }

    public string CaminhoBanco(string raizConteudo) =>
        Path.Combine(ResolverPastaDados(raizConteudo), "data", "agendamento.db");

    string ResolverPastaDados(string raizConteudo) =>
        string.IsNullOrWhiteSpace(PastaDados)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Agendamento")
            : Path.GetFullPath(PastaDados, raizConteudo);
}
