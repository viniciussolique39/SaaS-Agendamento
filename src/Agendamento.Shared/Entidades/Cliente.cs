using AgendamentoLocal.Shared.Entidades.Base;

namespace AgendamentoLocal.Shared.Entidades;

public class Cliente : EntidadeSincronizavel
{
    public required string Nome { get; set; }
    public string? Telefone { get; set; }
    public string? Email { get; set; }
    public DateOnly? Nascimento { get; set; }
    public string? Observacoes { get; set; }
}
