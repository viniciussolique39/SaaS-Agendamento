namespace AgendamentoLocal.Shared.Contratos.Clientes;

public sealed record HistoricoCliente(
    ClienteDto Cliente,
    IndicadoresCliente Indicadores,
    List<VisitaCliente> Visitas,
    List<ClienteObservacaoDto> Observacoes,
    List<AlteracaoCadastro> Alteracoes);
