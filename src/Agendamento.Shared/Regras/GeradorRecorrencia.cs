using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Regras;

public static class GeradorRecorrencia
{
    public const int LimiteOcorrencias = 104;

    /// <summary>Datas da série: até a DataFim ou até completar N ocorrências (o que vier primeiro), no máximo 104.</summary>
    public static List<DateOnly> Datas(DateOnly inicio, FrequenciaRecorrencia frequencia, DateOnly? fim, int? ocorrencias)
    {
        var quantidade = Math.Min(ocorrencias ?? LimiteOcorrencias, LimiteOcorrencias);
        var datas = new List<DateOnly>();

        for (var i = 0; datas.Count < quantidade; i++)
        {
            var data = Proxima(inicio, frequencia, i);

            if (fim is { } limite && data > limite)
                break;

            datas.Add(data);
        }

        return datas;
    }

    public static string? Validar(DateOnly inicio, DateOnly? fim, int? ocorrencias) => (fim, ocorrencias) switch
    {
        (null, null) => "Informe a data de fim ou o número de ocorrências.",
        ({ } f, _) when f < inicio => "A data de fim deve ser depois do início.",
        (_, { } n) when n is < 1 or > LimiteOcorrencias => $"O número de ocorrências deve ser entre 1 e {LimiteOcorrencias}.",
        _ => null
    };

    // Mensal mantém o dia do mês (31 vira o último dia em meses mais curtos).
    static DateOnly Proxima(DateOnly inicio, FrequenciaRecorrencia frequencia, int indice) => frequencia switch
    {
        FrequenciaRecorrencia.Semanal => inicio.AddDays(7 * indice),
        FrequenciaRecorrencia.Quinzenal => inicio.AddDays(14 * indice),
        _ => inicio.AddMonths(indice)
    };
}
