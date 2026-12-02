namespace AgendamentoLocal.Shared.Contratos.Clientes;

/// <summary>Uma mudança de campo: quem mudou, quando, de quê para quê.</summary>
public sealed record AlteracaoCadastro(DateTime DataHora, string? Usuario, string Campo, string? Antes, string? Depois);
