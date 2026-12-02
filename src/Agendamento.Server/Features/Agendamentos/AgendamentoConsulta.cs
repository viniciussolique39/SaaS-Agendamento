using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Shared.Contratos.Agendamentos;

namespace AgendamentoLocal.Server.Features.Agendamentos;

/// <summary>Monta os DTOs com nomes de cliente, profissional e serviços (inclusive de cadastros já excluídos).</summary>
public sealed class AgendamentoConsulta(AgendamentoDbContext db)
{
    public async Task<List<AgendamentoDto>> MontarAsync(IQueryable<Agendamento> filtro)
    {
        var linhas = await (
            from a in filtro.AsNoTracking()
            join c in db.Clientes.IgnoreQueryFilters() on a.ClienteId equals c.Id
            join p in db.Profissionais.IgnoreQueryFilters() on a.ProfissionalId equals p.Id
            orderby a.Inicio
            select new { a, Cliente = c.Nome, Profissional = p.Nome, p.Cor }).ToListAsync();

        var servicos = await ServicosAsync([.. linhas.Select(l => l.a.Id)]);

        return [.. linhas.Select(l => new AgendamentoDto(
            l.a.Id, l.a.ClienteId, l.Cliente, l.a.ProfissionalId, l.Profissional, l.Cor,
            l.a.Inicio, l.a.Fim, l.a.Status, l.a.ValorTotal, l.a.MotivoCancelamento, l.a.EmConflito, l.a.Encaixe,
            [.. servicos[l.a.Id]], l.a.RecorrenciaId))];
    }

    public async Task<AgendamentoDto?> ObterAsync(Guid id) =>
        (await MontarAsync(db.Agendamentos.Where(a => a.Id == id))).FirstOrDefault();

    async Task<ILookup<Guid, AgendamentoServicoDto>> ServicosAsync(List<Guid> agendamentoIds) =>
        (await (
            from item in db.AgendamentosServicos.AsNoTracking()
            join s in db.Servicos.IgnoreQueryFilters() on item.ServicoId equals s.Id
            where agendamentoIds.Contains(item.AgendamentoId)
            select new { item.AgendamentoId, Dto = new AgendamentoServicoDto(s.Id, s.Nome, item.Preco, item.DuracaoMinutos) })
            .ToListAsync())
        .ToLookup(x => x.AgendamentoId, x => x.Dto);
}
