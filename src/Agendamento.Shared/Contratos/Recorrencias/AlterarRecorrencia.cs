namespace AgendamentoLocal.Shared.Contratos.Recorrencias;

/// <summary>Muda hora e/ou profissional de todas as ocorrências a partir de uma data.</summary>
public sealed record AlterarRecorrencia(DateOnly APartirDe, TimeOnly Hora, Guid? ProfissionalId);
