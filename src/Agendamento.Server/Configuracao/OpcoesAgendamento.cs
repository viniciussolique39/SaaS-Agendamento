namespace AgendamentoLocal.Server.Configuracao;

public sealed class OpcoesAgendamento
{
    public const string Secao = "Agendamento";
    public const string NomeServico = "AgendamentoService";

    public int Porta { get; set; } = 3030;

    // Porta UDP em que o servidor responde à procura do app na rede Wi-Fi.
    public int PortaDescoberta { get; set; } = 3031;

    // Vazio usa a pasta padrão do sistema (C:\ProgramData\Agendamento no Windows).
    // Caminho relativo é resolvido a partir da pasta do servidor.
    public string? PastaDados { get; set; }

    // Hora local a partir da qual o backup automático do dia é feito.
    public int HoraBackup { get; set; } = 3;

    public int BackupsMantidos { get; set; } = 30;

    public Caminhos ResolverCaminhos(string raizConteudo)
    {
        var raiz = string.IsNullOrWhiteSpace(PastaDados)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Agendamento")
            : Path.GetFullPath(PastaDados, raizConteudo);

        return new Caminhos(
            Path.Combine(raiz, "data", "agendamento.db"),
            Path.Combine(raiz, "logs"),
            Path.Combine(raiz, "backups"));
    }
}
