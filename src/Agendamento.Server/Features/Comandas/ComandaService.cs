using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Agendamentos;
using AgendamentoLocal.Shared.Contratos.Agendamentos;

namespace AgendamentoLocal.Server.Features.Comandas;

/// <summary>Todo pagamento entra por uma comanda; a do agendamento é aberta na hora com os serviços agendados.</summary>
public sealed class ComandaService(AgendamentoDbContext db, AgendamentoService agendamentos, TimeProvider relogio)
{
    public async Task<Resultado<AgendamentoDto>> RegistrarPagamentoDoAgendamentoAsync(Guid agendamentoId, RegistrarPagamento dados)
    {
        var acesso = await agendamentos.ObterAsync(agendamentoId);

        if (!acesso.Sucesso)
            return acesso.Erro;

        if (acesso.Valor.Status is StatusAgendamento.Cancelado or StatusAgendamento.Faltou)
            return Erro.Validacao("Não é possível registrar pagamento de um agendamento cancelado ou com falta.");

        var comanda = await ObterOuAbrirAsync(agendamentoId);

        if (comanda.Status != StatusComanda.Aberta)
            return Erro.Validacao("A comanda deste agendamento já está fechada.");

        db.Pagamentos.Add(new Pagamento { ComandaId = comanda.Id, Valor = dados.Valor, Forma = dados.Forma, Data = relogio.GetUtcNow().UtcDateTime });
        await FecharSeQuitadaAsync(comanda, dados.Valor);
        await db.SaveChangesAsync();

        return (await agendamentos.ObterAsync(agendamentoId)).Valor!;
    }

    public async Task<Comanda> ObterOuAbrirAsync(Guid agendamentoId)
    {
        var existente = await db.Comandas.FirstOrDefaultAsync(c => c.AgendamentoId == agendamentoId && c.Status != StatusComanda.Cancelada);

        return existente ?? await AbrirAsync(agendamentoId);
    }

    async Task<Comanda> AbrirAsync(Guid agendamentoId)
    {
        var agendamento = await db.Agendamentos.SingleAsync(a => a.Id == agendamentoId);
        var itens = await (
            from item in db.AgendamentosServicos
            join s in db.Servicos.IgnoreQueryFilters() on item.ServicoId equals s.Id
            where item.AgendamentoId == agendamentoId
            select new { item, s.Nome }).ToListAsync();

        var comanda = new Comanda
        {
            AgendamentoId = agendamentoId,
            ClienteId = agendamento.ClienteId,
            ProfissionalId = agendamento.ProfissionalId,
            Status = StatusComanda.Aberta,
            Total = itens.Sum(i => i.item.Preco)
        };

        db.Comandas.Add(comanda);
        db.ComandasItens.AddRange(itens.Select(i => new ComandaItem
        {
            ComandaId = comanda.Id,
            Tipo = TipoItemComanda.Servico,
            ItemId = i.item.ServicoId,
            Descricao = i.Nome,
            PrecoUnitario = i.item.Preco,
            ProfissionalId = agendamento.ProfissionalId
        }));

        return comanda;
    }

    async Task FecharSeQuitadaAsync(Comanda comanda, decimal novoPagamento)
    {
        var jaPago = await db.Pagamentos.Where(p => p.ComandaId == comanda.Id).Select(p => p.Valor).ToListAsync();

        if (jaPago.Sum() + novoPagamento < comanda.Total)
            return;

        comanda.Status = StatusComanda.Fechada;

        if (await db.Agendamentos.FindAsync(comanda.AgendamentoId) is { Status: not StatusAgendamento.Concluido } agendamento)
            agendamento.Status = StatusAgendamento.Concluido;
    }
}
