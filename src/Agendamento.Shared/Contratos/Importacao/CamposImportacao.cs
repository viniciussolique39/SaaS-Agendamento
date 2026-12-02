namespace AgendamentoLocal.Shared.Contratos.Importacao;

public static class CamposImportacao
{
    public const string Nome = "Nome";
    public const string Telefone = "Telefone";
    public const string Email = "Email";
    public const string Nascimento = "Nascimento";
    public const string Observacoes = "Observacoes";

    public static readonly IReadOnlyList<string> Todos = [Nome, Telefone, Email, Nascimento, Observacoes];
}
