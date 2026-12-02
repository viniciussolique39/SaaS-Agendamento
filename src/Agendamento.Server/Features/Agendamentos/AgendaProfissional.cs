using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Disponibilidade;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Server.Features.Agendamentos;

/// <summary>Carrega expediente, bloqueios e agendamentos de um dia e aplica as regras do Shared.</summary>
public sealed class AgendaProfissional(AgendamentoDbContext db, FusoHorarioNegocio fusoNegocio)
{
    public async Task<List<Intervalo>> HorariosLivresAsync(Guid profissionalId, DateOnly data, TimeSpan duracao, DateTime agoraUtc)
    {
        var fuso = await fusoNegocio.ObterAsync();
        var dia = await CarregarAsync(profissionalId, data, fuso, ignorarAgendamentoId: null);

        return CalculadoraDisponibilidade.HorariosLivres(data, duracao, dia.Expediente, [.. dia.Bloqueios, .. dia.Agendamentos], fuso, agoraUtc);
    }

    /// <summary>Devolve o motivo da recusa, ou null se o horário pode ser usado.</summary>
    public async Task<Erro?> ValidarHorarioAsync(Guid profissionalId, Intervalo pedido, bool encaixe, Guid? ignorarAgendamentoId = null)
    {
        var fuso = await fusoNegocio.ObterAsync();
        var data = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(pedido.Inicio, fuso));
        var dia = await CarregarAsync(profissionalId, data, fuso, ignorarAgendamentoId);

        if (dia.Agendamentos.Any(pedido.Sobrepoe))
            return Erro.Conflito("O profissional já tem um agendamento nesse horário.");

        if (dia.Bloqueios.Any(pedido.Sobrepoe))
            return Erro.Validacao("O horário está bloqueado (folga, feriado ou bloqueio).");

        return encaixe || CalculadoraDisponibilidade.CabeNoExpediente(pedido, dia.Expediente, [], fuso)
            ? null
            : Erro.Validacao("O horário está fora do expediente do profissional. Use encaixe para agendar mesmo assim.");
    }

    async Task<DiaAgenda> CarregarAsync(Guid profissionalId, DateOnly data, TimeZoneInfo fuso, Guid? ignorarAgendamentoId)
    {
        // Um dia de folga extra nas pontas cobre agendamentos que atravessam a meia-noite em UTC.
        var inicio = TimeZoneInfo.ConvertTimeToUtc(data.ToDateTime(TimeOnly.MinValue), fuso).AddDays(-1);
        var fim = inicio.AddDays(3);

        var expediente = await db.HorariosTrabalho.AsNoTracking().Where(h => h.ProfissionalId == profissionalId).ToListAsync();

        var bloqueios = await db.Bloqueios.AsNoTracking()
            .Where(b => (b.ProfissionalId == null || b.ProfissionalId == profissionalId) && b.Inicio < fim && inicio < b.Fim)
            .Select(b => new Intervalo(b.Inicio, b.Fim))
            .ToListAsync();

        var agendamentos = await db.Agendamentos.AsNoTracking()
            .Where(a => a.ProfissionalId == profissionalId && a.Id != ignorarAgendamentoId && a.Inicio < fim && inicio < a.Fim)
            .Select(a => new { a.Inicio, a.Fim, a.Status })
            .ToListAsync();

        return new DiaAgenda(
            expediente,
            bloqueios,
            [.. agendamentos.Where(a => RegrasAgendamento.Ativo(a.Status)).Select(a => new Intervalo(a.Inicio, a.Fim))]);
    }

    sealed record DiaAgenda(List<HorarioTrabalho> Expediente, List<Intervalo> Bloqueios, List<Intervalo> Agendamentos);
}
