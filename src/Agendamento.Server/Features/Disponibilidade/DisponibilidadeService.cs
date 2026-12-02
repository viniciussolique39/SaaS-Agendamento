using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Agendamentos;
using AgendamentoLocal.Shared.Contratos.Disponibilidade;

namespace AgendamentoLocal.Server.Features.Disponibilidade;

public sealed class DisponibilidadeService(AgendamentoDbContext db, AgendaProfissional agenda, TimeProvider relogio)
{
    public async Task<Resultado<List<HorarioLivreDto>>> HorariosLivresAsync(Guid profissionalId, Guid[] servicoIds, DateOnly data)
    {
        if (servicoIds.Length == 0)
            return Erro.Validacao("Escolha pelo menos um serviço.");

        var duracoes = await db.Servicos.Where(s => servicoIds.Contains(s.Id)).Select(s => s.DuracaoMinutos).ToListAsync();

        if (duracoes.Count != servicoIds.Distinct().Count())
            return Erro.Validacao("Um ou mais serviços não existem.");

        var livres = await agenda.HorariosLivresAsync(profissionalId, data, TimeSpan.FromMinutes(duracoes.Sum()), relogio.GetUtcNow().UtcDateTime);

        return livres.Select(h => new HorarioLivreDto(h.Inicio, h.Fim)).ToList();
    }
}
