using AgendamentoLocal.Shared.Entidades.Base;

namespace AgendamentoLocal.Shared.Entidades;

public class Servico : EntidadeSincronizavel
{
    public required string Nome { get; set; }
    public string? Descricao { get; set; }
    public decimal Preco { get; set; }
    public int DuracaoMinutos { get; set; }
    public bool Ativo { get; set; } = true;
}
