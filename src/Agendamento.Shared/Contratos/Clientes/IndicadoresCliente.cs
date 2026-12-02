namespace AgendamentoLocal.Shared.Contratos.Clientes;

public sealed record IndicadoresCliente(
    decimal TotalGasto,
    decimal TicketMedio,
    int Visitas,
    DateTime? UltimaVisita,
    double? FrequenciaMediaDias,
    int Faltas,
    int Cancelamentos,
    List<string> ServicosPreferidos,
    List<string> ProfissionaisPreferidos);
