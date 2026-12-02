using AgendamentoLocal.Mobile.ViewModels.Infra;
using AgendamentoLocal.Shared.Contratos.Agendamentos;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Mobile.ViewModels.Agenda;

public sealed record ItemAgenda(Guid Id, string Horario, string Cliente, string Detalhe, string Status, string CorFundo, string CorProfissional, bool Conflito)
{
    public static ItemAgenda De(AgendamentoDto a, TimeZoneInfo fuso) => new(
        a.Id,
        $"{Local(a.Inicio, fuso):HH:mm} – {Local(a.Fim, fuso):HH:mm}",
        a.ClienteNome,
        $"{string.Join(", ", a.Servicos.Select(s => s.Nome))} · {a.ProfissionalNome}{(a.Encaixe ? " · encaixe" : "")}",
        RegrasAgendamento.Descrever(a.Status),
        CoresStatus.Fundo(a.Status),
        a.ProfissionalCor,
        a.EmConflito);

    static DateTime Local(DateTime utc, TimeZoneInfo fuso) => TimeZoneInfo.ConvertTimeFromUtc(utc, fuso);
}
