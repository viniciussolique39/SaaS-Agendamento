namespace AgendamentoLocal.Mobile.ViewModels.Agenda;

public sealed record AcaoStatus(StatusAgendamento Status, string Texto)
{
    public static string Descrever(StatusAgendamento status) => status switch
    {
        StatusAgendamento.Agendado => "Desfazer confirmação",
        StatusAgendamento.Confirmado => "Confirmar",
        StatusAgendamento.EmAtendimento => "Iniciar atendimento",
        StatusAgendamento.Concluido => "Concluir",
        StatusAgendamento.Faltou => "Marcar falta",
        _ => "Cancelar"
    };
}
