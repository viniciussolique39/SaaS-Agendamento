using AgendamentoLocal.Shared.Entidades.Base;

namespace AgendamentoLocal.Shared.Entidades;

public class Bloqueio : EntidadeSincronizavel
{
    // Nulo bloqueia o negócio inteiro (ex.: feriado).
    public Guid? ProfissionalId { get; set; }
    public DateTime Inicio { get; set; }
    public DateTime Fim { get; set; }
    public required string Motivo { get; set; }
}
