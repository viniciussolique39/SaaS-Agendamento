using AgendamentoLocal.Shared.Entidades.Base;

namespace AgendamentoLocal.Shared.Entidades;

public class Produto : EntidadeSincronizavel
{
    public required string Nome { get; set; }
    public decimal Preco { get; set; }
    public bool Ativo { get; set; } = true;
}
