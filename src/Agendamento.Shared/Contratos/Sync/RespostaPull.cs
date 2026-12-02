using AgendamentoLocal.Shared.Contratos.Negocio;

namespace AgendamentoLocal.Shared.Contratos.Sync;

/// <summary>Uma página do que mudou depois de "desde". VersaoAtual é o próximo "desde" a pedir.</summary>
public sealed record RespostaPull(long VersaoAtual, bool TemMais, NegocioDto Negocio, List<RegistroSync> Registros);
