using AgendamentoLocal.Shared.Entidades.Base;

namespace AgendamentoLocal.Shared.Entidades;

public class Profissional : EntidadeSincronizavel
{
    public required string Nome { get; set; }
    public string? Telefone { get; set; }
    public string Cor { get; set; } = "#3B82F6";
    public decimal ComissaoPercentual { get; set; }
    public bool Ativo { get; set; } = true;
}
