using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Server.Features.Sync;

/// <summary>
/// Dois agendamentos criados offline no mesmo horário são aceitos e marcados como conflito. A marcação é
/// recalculada sempre que um agendamento muda, então some sozinha quando um deles é remarcado ou cancelado.
/// </summary>
public static class ConflitoHorario
{
    public static async Task<bool> RecalcularAsync(AgendamentoDbContext db, Guid profissionalId, DateTime referenciaUtc, Guid? alvo = null)
    {
        var (de, ate) = (referenciaUtc.AddDays(-1), referenciaUtc.AddDays(1));
        var proximos = await db.Agendamentos.Where(a => a.ProfissionalId == profissionalId && a.Inicio < ate && de < a.Fim).ToListAsync();
        var ativos = proximos.Where(a => RegrasAgendamento.Ativo(a.Status)).ToList();

        foreach (var agendamento in proximos)
        {
            var conflita = RegrasAgendamento.Ativo(agendamento.Status) && ativos.Any(o => o.Id != agendamento.Id && o.Inicio < agendamento.Fim && agendamento.Inicio < o.Fim);

            if (agendamento.EmConflito != conflita)
                agendamento.EmConflito = conflita;
        }

        await db.SaveChangesAsync();
        return proximos.Any(a => a.Id == alvo && a.EmConflito);
    }
}
