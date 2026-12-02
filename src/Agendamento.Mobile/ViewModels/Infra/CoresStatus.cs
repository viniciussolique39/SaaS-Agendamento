namespace AgendamentoLocal.Mobile.ViewModels.Infra;

/// <summary>As mesmas cores do portal, para a recepção reconhecer o status de relance.</summary>
public static class CoresStatus
{
    public static string Fundo(StatusAgendamento status) => status switch
    {
        StatusAgendamento.Agendado => "#DBEAFE",
        StatusAgendamento.Confirmado => "#CCFBF1",
        StatusAgendamento.EmAtendimento => "#FEF3C7",
        StatusAgendamento.Concluido => "#DCFCE7",
        StatusAgendamento.Faltou => "#FEE2E2",
        _ => "#F1F5F9"
    };
}
