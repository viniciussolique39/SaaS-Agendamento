namespace AgendamentoLocal.Shared.Contratos.Recorrencias;

public sealed record ResultadoRecorrencia(Guid? RecorrenciaId, List<OcorrenciaVerificada> Ocorrencias)
{
    public int Agendadas => Ocorrencias.Count(o => o.AgendamentoId is not null);
    public int Ocupadas => Ocorrencias.Count(o => !o.Livre);
}
