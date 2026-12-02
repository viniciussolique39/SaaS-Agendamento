using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Relatorios;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Server.Features.Relatorios;

/// <summary>Uma comanda conta no faturamento na data do último pagamento (quando foi fechada).</summary>
public sealed class RelatorioService(AgendamentoDbContext db, FusoHorarioNegocio fusoNegocio, TimeProvider relogio)
{
    sealed record ComandaFechada(Comanda Comanda, DateTime FechadaEm, List<ComandaItem> Itens, List<Pagamento> Pagamentos);

    public async Task<RelatorioFaturamento> FaturamentoAsync(DateOnly de, DateOnly ate)
    {
        var periodo = await PeriodoAsync(de, ate);
        var comandas = await ComandasFechadasAsync(periodo);
        var total = comandas.Sum(c => c.Comanda.Total);

        return new RelatorioFaturamento(
            total, comandas.Count, comandas.Count == 0 ? 0 : Math.Round(total / comandas.Count, 2),
            comandas.Sum(c => c.Comanda.Desconto + c.Itens.Sum(i => i.Desconto)),
            Agrupar(comandas.Select(c => (periodo.DiaLocal(c.FechadaEm).ToString("yyyy-MM-dd"), c.Comanda.Total)), ordenarPorChave: true),
            Agrupar(Itens(comandas, TipoItemComanda.Servico)),
            Agrupar(Itens(comandas, TipoItemComanda.Produto)),
            Agrupar(comandas.SelectMany(PorForma)));
    }

    public async Task<List<LinhaProfissional>> ProfissionaisAsync(DateOnly de, DateOnly ate)
    {
        var periodo = await PeriodoAsync(de, ate);
        var servicos = (await ComandasFechadasAsync(periodo)).SelectMany(c => c.Itens.Where(i => i.Tipo == TipoItemComanda.Servico).Select(i => (c.Comanda.Id, Item: i))).ToList();
        var agendamentos = await db.Agendamentos.AsNoTracking().Where(a => a.Inicio >= periodo.InicioUtc && a.Inicio < periodo.FimUtc).ToListAsync();

        return [.. (await db.Profissionais.IgnoreQueryFilters().AsNoTracking().ToListAsync())
            .Select(p => Linha(p, [.. servicos.Where(s => s.Item.ProfissionalId == p.Id)], [.. agendamentos.Where(a => a.ProfissionalId == p.Id)]))
            .Where(l => l.Atendimentos > 0 || l.Faltas > 0 || l.Cancelamentos > 0)
            .OrderByDescending(l => l.Faturamento)];
    }

    public async Task<RelatorioClientes> ClientesAsync(DateOnly de, DateOnly ate, int diasSumido)
    {
        var periodo = await PeriodoAsync(de, ate);
        var agendamentos = await db.Agendamentos.AsNoTracking().Where(a => a.Inicio < periodo.FimUtc).ToListAsync();
        var doPeriodo = agendamentos.Where(a => periodo.Contem(a.Inicio)).ToList();
        var primeiraVisita = agendamentos.Where(a => a.Status == StatusAgendamento.Concluido).GroupBy(a => a.ClienteId).ToDictionary(g => g.Key, g => g.Min(a => a.Inicio));
        var atendidos = doPeriodo.Where(a => a.Status == StatusAgendamento.Concluido).Select(a => a.ClienteId).ToHashSet();
        var novos = atendidos.Count(id => periodo.Contem(primeiraVisita[id]));

        return new RelatorioClientes(doPeriodo.Count, Taxa(doPeriodo, StatusAgendamento.Faltou), Taxa(doPeriodo, StatusAgendamento.Cancelado),
            novos, atendidos.Count - novos, diasSumido, await SumidosAsync(diasSumido));
    }

    async Task<List<ClienteSumido>> SumidosAsync(int dias)
    {
        var agora = relogio.GetUtcNow().UtcDateTime;
        var ultimas = await db.Agendamentos.AsNoTracking().Where(a => a.Status == StatusAgendamento.Concluido)
            .GroupBy(a => a.ClienteId).Select(g => new { ClienteId = g.Key, Ultima = g.Max(a => a.Inicio) }).ToListAsync();
        var futuros = (await db.Agendamentos.AsNoTracking().Where(a => a.Inicio > agora).Select(a => new { a.ClienteId, a.Status }).ToListAsync())
            .Where(a => RegrasAgendamento.Ativo(a.Status)).Select(a => a.ClienteId).ToHashSet();
        var clientes = await db.Clientes.AsNoTracking().ToDictionaryAsync(c => c.Id);

        // Sumido: não vem há X dias e também não tem nada marcado para frente.
        return [.. ultimas
            .Where(u => (agora - u.Ultima).TotalDays >= dias && !futuros.Contains(u.ClienteId) && clientes.ContainsKey(u.ClienteId))
            .OrderBy(u => (agora - u.Ultima).TotalDays)
            .Take(200)
            .Select(u => new ClienteSumido(u.ClienteId, clientes[u.ClienteId].Nome, clientes[u.ClienteId].Telefone, u.Ultima, (int)(agora - u.Ultima).TotalDays))];
    }

    async Task<List<ComandaFechada>> ComandasFechadasAsync(PeriodoLocal periodo)
    {
        var pagamentos = (await db.Pagamentos.AsNoTracking().ToListAsync()).ToLookup(p => p.ComandaId);
        var fechadas = (await db.Comandas.AsNoTracking().Where(c => c.Status == StatusComanda.Fechada).ToListAsync())
            .Where(c => pagamentos[c.Id].Any() && periodo.Contem(pagamentos[c.Id].Max(p => p.Data)))
            .ToList();
        var ids = fechadas.Select(c => c.Id).ToList();
        var itens = (await db.ComandasItens.AsNoTracking().Where(i => ids.Contains(i.ComandaId)).ToListAsync()).ToLookup(i => i.ComandaId);

        return [.. fechadas.Select(c => new ComandaFechada(c, pagamentos[c.Id].Max(p => p.Data), [.. itens[c.Id]], [.. pagamentos[c.Id]]))];
    }

    // O troco sai do dinheiro recebido: o que conta é o que ficou no caixa.
    static IEnumerable<(string, decimal)> PorForma(ComandaFechada c)
    {
        var troco = Math.Max(0, c.Pagamentos.Sum(p => p.Valor) - c.Comanda.Total);

        return c.Pagamentos.GroupBy(p => p.Forma).Select(g =>
            (FormatoBrasil.Forma(g.Key), g.Sum(p => p.Valor) - (g.Key == FormaPagamento.Dinheiro ? troco : 0)));
    }

    static IEnumerable<(string, decimal)> Itens(List<ComandaFechada> comandas, TipoItemComanda tipo) =>
        comandas.SelectMany(c => c.Itens.Where(i => i.Tipo == tipo).Select(i => (i.Descricao, CalculoComanda.TotalItem(i))));

    static List<ValorPorChave> Agrupar(IEnumerable<(string Chave, decimal Valor)> valores, bool ordenarPorChave = false)
    {
        var grupos = valores.GroupBy(v => v.Chave).Select(g => new ValorPorChave(g.Key, g.Sum(v => v.Valor), g.Count()));

        return [.. ordenarPorChave ? grupos.OrderBy(g => g.Chave) : grupos.OrderByDescending(g => g.Valor)];
    }

    static LinhaProfissional Linha(Profissional p, List<(Guid ComandaId, ComandaItem Item)> servicos, List<Agendamento> agendamentos)
    {
        var faturamento = servicos.Sum(s => CalculoComanda.TotalItem(s.Item));

        return new LinhaProfissional(p.Id, p.Nome, servicos.Select(s => s.ComandaId).Distinct().Count(), faturamento, p.ComissaoPercentual,
            Math.Round(faturamento * p.ComissaoPercentual / 100, 2),
            agendamentos.Count(a => a.Status == StatusAgendamento.Faltou), agendamentos.Count(a => a.Status == StatusAgendamento.Cancelado));
    }

    static decimal Taxa(List<Agendamento> agendamentos, StatusAgendamento status) =>
        agendamentos.Count == 0 ? 0 : Math.Round(100m * agendamentos.Count(a => a.Status == status) / agendamentos.Count, 1);

    async Task<PeriodoLocal> PeriodoAsync(DateOnly de, DateOnly ate) => new(de, ate, await fusoNegocio.ObterAsync());
}
