using AgendamentoLocal.Shared.Entidades;
using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Regras;

public static class RegrasListaEspera
{
    /// <summary>
    /// Quem da lista de espera cabe num horário que ficou livre: mesmo dia, faixa de horário compatível,
    /// profissional igual (ou "qualquer um") e o serviço cabe no tempo liberado.
    /// </summary>
    public static bool Combina(ListaEspera espera, Guid profissionalId, DateOnly data, TimeOnly inicio, TimeOnly fim, int duracaoServicoMinutos) =>
        espera.Status == StatusListaEspera.Aguardando
        && espera.Data == data
        && (espera.ProfissionalId is null || espera.ProfissionalId == profissionalId)
        && espera.FaixaInicio <= inicio.AddMinutes(duracaoServicoMinutos) && inicio < espera.FaixaFim
        && (fim - inicio).TotalMinutes >= duracaoServicoMinutos;
}
