using AgendamentoLocal.Shared.Enums;

namespace AgendamentoLocal.Shared.Regras;

public static class RegrasAgendamento
{
    static readonly Dictionary<StatusAgendamento, StatusAgendamento[]> _transicoes = new()
    {
        [StatusAgendamento.Agendado] =
            [StatusAgendamento.Confirmado, StatusAgendamento.EmAtendimento, StatusAgendamento.Concluido, StatusAgendamento.Cancelado, StatusAgendamento.Faltou],
        [StatusAgendamento.Confirmado] =
            [StatusAgendamento.Agendado, StatusAgendamento.EmAtendimento, StatusAgendamento.Concluido, StatusAgendamento.Cancelado, StatusAgendamento.Faltou],
        [StatusAgendamento.EmAtendimento] = [StatusAgendamento.Concluido, StatusAgendamento.Cancelado],
        [StatusAgendamento.Concluido] = [],
        [StatusAgendamento.Cancelado] = [],
        [StatusAgendamento.Faltou] = []
    };

    public static IReadOnlyList<StatusAgendamento> ProximosStatus(StatusAgendamento atual) => _transicoes[atual];

    public static bool Ativo(StatusAgendamento status) =>
        status is not (StatusAgendamento.Cancelado or StatusAgendamento.Faltou);

    public static bool PodeRemarcar(StatusAgendamento status) =>
        status is StatusAgendamento.Agendado or StatusAgendamento.Confirmado;

    public static string? ValidarMudancaStatus(StatusAgendamento atual, StatusAgendamento novo, string? motivo)
    {
        if (atual == novo)
            return $"O agendamento já está como {Descrever(novo)}.";

        if (!_transicoes[atual].Contains(novo))
            return $"Não é possível passar de {Descrever(atual)} para {Descrever(novo)}.";

        if (novo == StatusAgendamento.Cancelado && string.IsNullOrWhiteSpace(motivo))
            return "Informe o motivo do cancelamento.";

        return null;
    }

    public static string Descrever(StatusAgendamento status) => status switch
    {
        StatusAgendamento.Agendado => "Agendado",
        StatusAgendamento.Confirmado => "Confirmado",
        StatusAgendamento.EmAtendimento => "Em atendimento",
        StatusAgendamento.Concluido => "Concluído",
        StatusAgendamento.Cancelado => "Cancelado",
        StatusAgendamento.Faltou => "Faltou",
        _ => status.ToString()
    };
}
