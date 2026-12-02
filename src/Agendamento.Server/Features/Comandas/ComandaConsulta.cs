using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Shared.Contratos.Comandas;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Server.Features.Comandas;

public sealed class ComandaConsulta(AgendamentoDbContext db)
{
    public async Task<List<ComandaDto>> MontarAsync(IQueryable<Comanda> filtro)
    {
        var linhas = await (
            from c in filtro.AsNoTracking()
            join cliente in db.Clientes.IgnoreQueryFilters() on c.ClienteId equals cliente.Id
            join p in db.Profissionais.IgnoreQueryFilters() on c.ProfissionalId equals p.Id
            orderby c.CreatedAt descending
            select new { c, Cliente = cliente.Nome, Profissional = p.Nome }).ToListAsync();

        var ids = linhas.Select(l => l.c.Id).ToList();
        var itens = (await db.ComandasItens.AsNoTracking().Where(i => ids.Contains(i.ComandaId)).ToListAsync()).ToLookup(i => i.ComandaId);
        var pagamentos = (await db.Pagamentos.AsNoTracking().Where(p => ids.Contains(p.ComandaId)).ToListAsync()).ToLookup(p => p.ComandaId);
        var recibos = await db.Recibos.AsNoTracking().Where(r => ids.Contains(r.ComandaId)).ToDictionaryAsync(r => r.ComandaId, r => r.Numero);

        return [.. linhas.Select(l => new ComandaDto(
            l.c.Id, l.c.AgendamentoId, l.c.ClienteId, l.Cliente, l.c.ProfissionalId, l.Profissional, l.c.Status,
            CalculoComanda.Subtotal(itens[l.c.Id]), l.c.Desconto, l.c.Total, pagamentos[l.c.Id].Sum(p => p.Valor),
            recibos.TryGetValue(l.c.Id, out var numero) ? numero : null, l.c.CreatedAt,
            [.. itens[l.c.Id].Select(i => new ComandaItemDto(i.Id, i.Tipo, i.ItemId, i.Descricao, i.Quantidade, i.PrecoUnitario, i.Desconto, CalculoComanda.TotalItem(i)))],
            [.. pagamentos[l.c.Id].OrderBy(p => p.Data).Select(p => new PagamentoDto(p.Id, p.Valor, p.Forma, p.Data))]))];
    }

    public async Task<ComandaDto?> ObterAsync(Guid id) => (await MontarAsync(db.Comandas.Where(c => c.Id == id))).FirstOrDefault();
}
