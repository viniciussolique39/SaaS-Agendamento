using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Shared.Contratos.Clientes;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Server.Features.Clientes;

public sealed class HistoricoClienteService(AgendamentoDbContext db)
{
    public async Task<HistoricoCliente?> ObterAsync(Guid clienteId)
    {
        var cliente = await db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == clienteId);

        if (cliente is null)
            return null;

        var visitas = await VisitasAsync(clienteId);

        return new HistoricoCliente(
            ClienteService.ParaDto(cliente),
            CalculoIndicadores.Calcular(visitas),
            [.. visitas.Select(v => v.Visita)],
            await ObservacoesAsync(clienteId),
            await AlteracoesAsync(clienteId));
    }

    async Task<List<VisitaDetalhada>> VisitasAsync(Guid clienteId)
    {
        var agendamentos = await (
            from a in db.Agendamentos.AsNoTracking()
            join p in db.Profissionais.IgnoreQueryFilters() on a.ProfissionalId equals p.Id
            where a.ClienteId == clienteId
            orderby a.Inicio descending
            select new { a, Profissional = p.Nome }).ToListAsync();

        var ids = agendamentos.Select(x => x.a.Id).ToList();
        var servicos = await ServicosAsync(ids);
        var pagamentos = await PagamentosAsync(ids);

        return [.. agendamentos.Select(x => new VisitaDetalhada(
            new VisitaCliente(
                x.a.Id, x.a.Inicio,
                string.Join(", ", servicos[x.a.Id]),
                x.Profissional,
                x.a.ValorTotal,
                pagamentos[x.a.Id].Any() ? string.Join(", ", pagamentos[x.a.Id].Select(p => FormatoBrasil.Forma(p.Forma)).Distinct()) : null,
                x.a.Status),
            [.. servicos[x.a.Id]],
            pagamentos[x.a.Id].Sum(p => p.Valor)))];
    }

    async Task<ILookup<Guid, string>> ServicosAsync(List<Guid> agendamentoIds) =>
        (await (
            from item in db.AgendamentosServicos.AsNoTracking()
            join s in db.Servicos.IgnoreQueryFilters() on item.ServicoId equals s.Id
            where agendamentoIds.Contains(item.AgendamentoId)
            select new { item.AgendamentoId, s.Nome }).ToListAsync())
        .ToLookup(x => x.AgendamentoId, x => x.Nome);

    async Task<ILookup<Guid, Pagamento>> PagamentosAsync(List<Guid> agendamentoIds) =>
        (await (
            from pagamento in db.Pagamentos.AsNoTracking()
            join comanda in db.Comandas on pagamento.ComandaId equals comanda.Id
            where comanda.AgendamentoId != null && agendamentoIds.Contains(comanda.AgendamentoId.Value)
            select new { AgendamentoId = comanda.AgendamentoId!.Value, pagamento }).ToListAsync())
        .ToLookup(x => x.AgendamentoId, x => x.pagamento);

    async Task<List<ClienteObservacaoDto>> ObservacoesAsync(Guid clienteId) =>
        await (
            from o in db.ClientesObservacoes.AsNoTracking()
            join u in db.Usuarios.IgnoreQueryFilters() on o.AutorId equals u.Id into autores
            from autor in autores.DefaultIfEmpty()
            where o.ClienteId == clienteId
            orderby o.Data descending
            select new ClienteObservacaoDto(o.Id, o.Texto, autor == null ? null : autor.Nome, o.Data)).ToListAsync();

    async Task<List<AlteracaoCadastro>> AlteracoesAsync(Guid clienteId)
    {
        var registros = await db.AuditLogs.AsNoTracking()
            .Where(a => a.Entidade == nameof(Cliente) && a.RegistroId == clienteId.ToString() && a.Acao == AcaoAuditoria.Alterou)
            .OrderByDescending(a => a.DataHora)
            .ToListAsync();

        return [.. registros.SelectMany(AlteracoesAuditoria.Expandir)];
    }
}
