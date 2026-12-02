using AgendamentoLocal.Mobile.Dados;
using AgendamentoLocal.Shared.Disponibilidade;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Mobile.Servicos;

/// <summary>Expediente, bloqueios e agendamentos ativos de um profissional num dia (com folga de um dia nas pontas).</summary>
public sealed record DiaAgenda(List<HorarioTrabalho> Expediente, List<Intervalo> Bloqueios, List<Intervalo> Agendamentos)
{
    public static async Task<DiaAgenda> CarregarAsync(BancoLocal banco, Guid profissionalId, DateOnly data, TimeZoneInfo fuso, Guid? ignorar)
    {
        var inicio = TimeZoneInfo.ConvertTimeToUtc(data.ToDateTime(TimeOnly.MinValue), fuso).AddDays(-1);
        var fim = inicio.AddDays(3);

        var expediente = await banco.HorariosTrabalho.AsNoTracking().Where(h => h.ProfissionalId == profissionalId).ToListAsync();
        var bloqueios = await banco.Bloqueios.AsNoTracking()
            .Where(b => (b.ProfissionalId == null || b.ProfissionalId == profissionalId) && b.Inicio < fim && inicio < b.Fim)
            .Select(b => new Intervalo(b.Inicio, b.Fim)).ToListAsync();
        var agendamentos = await banco.Agendamentos.AsNoTracking()
            .Where(a => a.ProfissionalId == profissionalId && a.Id != ignorar && a.Inicio < fim && inicio < a.Fim)
            .ToListAsync();

        return new(expediente, bloqueios, [.. agendamentos.Where(a => RegrasAgendamento.Ativo(a.Status)).Select(a => new Intervalo(a.Inicio, a.Fim))]);
    }
}
