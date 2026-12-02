using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Contratos.Recorrencias;

/// <summary>Cliente fixo: repete o mesmo serviço, profissional e horário. Informe DataFim ou Ocorrencias.</summary>
public sealed record NovaRecorrencia(
    Guid ClienteId, Guid ServicoId, Guid ProfissionalId, FrequenciaRecorrencia Frequencia, DateOnly DataInicio, TimeOnly Hora,
    DateOnly? DataFim, int? Ocorrencias, Guid? Id = null);
