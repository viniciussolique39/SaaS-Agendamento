using AgendamentoLocal.Shared.Entidades.Base;

namespace AgendamentoLocal.Shared.Entidades;

public class AgendamentoServico : EntidadeSincronizavel
{
    public Guid AgendamentoId { get; set; }
    public Guid ServicoId { get; set; }

    // Preço e duração copiados no momento do agendamento, para o histórico não mudar se o serviço for reajustado.
    public decimal Preco { get; set; }
    public int DuracaoMinutos { get; set; }
}
