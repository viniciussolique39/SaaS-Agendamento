namespace AgendamentoLocal.Server.Configuracao;

public sealed record Caminhos(string Banco, string Logs, string Backups)
{
    public string ConexaoBanco => $"Data Source={Banco}";

    public void CriarPastas()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Banco)!);
        Directory.CreateDirectory(Logs);
        Directory.CreateDirectory(Backups);
    }
}
