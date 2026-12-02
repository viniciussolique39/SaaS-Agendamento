using AgendamentoLocal.Shared.Contratos.Clientes;
using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Regras;

public static class CalculoIndicadores
{
    const int TopPreferidos = 3;

    public static IndicadoresCliente Calcular(List<VisitaDetalhada> visitas)
    {
        var concluidas = visitas.Where(v => v.Visita.Status == StatusAgendamento.Concluido).ToList();
        var totalGasto = concluidas.Sum(v => v.Pago > 0 ? v.Pago : v.Visita.Valor);

        return new(
            totalGasto,
            concluidas.Count == 0 ? 0 : Math.Round(totalGasto / concluidas.Count, 2),
            concluidas.Count,
            concluidas.Count == 0 ? null : concluidas.Max(v => v.Visita.Inicio),
            FrequenciaMediaDias(concluidas),
            visitas.Count(v => v.Visita.Status == StatusAgendamento.Faltou),
            visitas.Count(v => v.Visita.Status == StatusAgendamento.Cancelado),
            MaisFrequentes(concluidas.SelectMany(v => v.Servicos)),
            MaisFrequentes(concluidas.Select(v => v.Visita.Profissional)));
    }

    static double? FrequenciaMediaDias(List<VisitaDetalhada> concluidas)
    {
        var datas = concluidas.Select(v => v.Visita.Inicio).Order().ToList();

        return datas.Count < 2 ? null : Math.Round(datas.Zip(datas.Skip(1), (a, b) => (b - a).TotalDays).Average(), 1);
    }

    static List<string> MaisFrequentes(IEnumerable<string> nomes) =>
        [.. nomes.CountBy(n => n).OrderByDescending(g => g.Value).Take(TopPreferidos).Select(g => g.Key)];
}
