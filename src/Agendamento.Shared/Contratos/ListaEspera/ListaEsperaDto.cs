using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Contratos.ListaEspera;

public sealed record ListaEsperaDto(
    Guid Id, Guid ClienteId, string ClienteNome, string? ClienteTelefone, Guid ServicoId, string ServicoNome, int DuracaoMinutos,
    Guid? ProfissionalId, string? ProfissionalNome, DateOnly Data, TimeOnly FaixaInicio, TimeOnly FaixaFim, StatusListaEspera Status, string? Observacao);
