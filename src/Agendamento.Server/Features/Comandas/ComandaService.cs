using AgendamentoLocal.Server.Dados;
using AgendamentoLocal.Server.Features.Agendamentos;
using AgendamentoLocal.Server.Features.Comum;
using AgendamentoLocal.Shared.Contratos.Agendamentos;
using AgendamentoLocal.Shared.Contratos.Comandas;
using AgendamentoLocal.Shared.Regras;

namespace AgendamentoLocal.Server.Features.Comandas;

/// <summary>Comanda: junta serviços e produtos do atendimento e fecha com um ou mais pagamentos.</summary>
public sealed class ComandaService(
    AgendamentoDbContext db, ComandaConsulta consulta, AgendamentoService agendamentos, ReciboService recibos, TimeProvider relogio)
{
    public Task<List<ComandaDto>> ListarAsync(StatusComanda? status, DateTime? de, DateTime? ate) =>
        consulta.MontarAsync(db.Comandas.Where(c =>
            (status == null || c.Status == status) && (de == null || c.CreatedAt >= de) && (ate == null || c.CreatedAt < ate)));

    public Task<ComandaDto?> ObterAsync(Guid id) => consulta.ObterAsync(id);

    public async Task<Resultado<ComandaDto>> AbrirAsync(NovaComanda dados)
    {
        if (dados.AgendamentoId is { } agendamentoId)
            return await AbrirParaAgendamentoAsync(agendamentoId);

        if (!await db.Clientes.AnyAsync(c => c.Id == dados.ClienteId) || !await db.Profissionais.AnyAsync(p => p.Id == dados.ProfissionalId))
            return Erro.Validacao("Cliente ou profissional não encontrado.");

        var comanda = db.Comandas.Add(new Comanda { Id = dados.Id ?? Guid.CreateVersion7(), ClienteId = dados.ClienteId, ProfissionalId = dados.ProfissionalId, Status = StatusComanda.Aberta }).Entity;
        await db.SaveChangesAsync();

        return await RecarregarAsync(comanda.Id);
    }

    async Task<Resultado<ComandaDto>> AbrirParaAgendamentoAsync(Guid agendamentoId)
    {
        if (!(await agendamentos.ObterAsync(agendamentoId)).Sucesso)
            return Erro.NaoEncontrado("Agendamento não encontrado.");

        return await RecarregarAsync((await ObterOuAbrirAsync(agendamentoId)).Id);
    }

    public async Task<Resultado<ComandaDto>> AdicionarItemAsync(Guid comandaId, NovoItemComanda dados)
    {
        var comanda = await db.Comandas.FindAsync(comandaId);

        if (comanda is not { Status: StatusComanda.Aberta })
            return Erro.Validacao("Só é possível alterar uma comanda aberta.");

        if (await DescreverItemAsync(dados) is not { } item)
            return Erro.Validacao("Serviço ou produto não encontrado.");

        db.ComandasItens.Add(new ComandaItem
        {
            ComandaId = comandaId,
            Tipo = dados.Tipo,
            ItemId = dados.ItemId,
            Descricao = item.Nome,
            Quantidade = dados.Quantidade,
            PrecoUnitario = item.Preco,
            Desconto = dados.Desconto,
            ProfissionalId = dados.Tipo == TipoItemComanda.Servico ? comanda.ProfissionalId : null
        });

        return await RecalcularAsync(comanda);
    }

    public async Task<Resultado<ComandaDto>> RemoverItemAsync(Guid comandaId, Guid itemId)
    {
        var comanda = await db.Comandas.FindAsync(comandaId);
        var item = await db.ComandasItens.FirstOrDefaultAsync(i => i.Id == itemId && i.ComandaId == comandaId);

        if (comanda is not { Status: StatusComanda.Aberta } || item is null)
            return Erro.Validacao("Item não encontrado numa comanda aberta.");

        db.ComandasItens.Remove(item);
        return await RecalcularAsync(comanda);
    }

    public async Task<Resultado<ComandaDto>> FecharAsync(Guid comandaId, FecharComanda dados)
    {
        var comanda = await db.Comandas.FindAsync(comandaId);

        if (comanda is not { Status: StatusComanda.Aberta })
            return Erro.Validacao("A comanda não está aberta.");

        var itens = await db.ComandasItens.Where(i => i.ComandaId == comandaId).ToListAsync();
        var total = CalculoComanda.Total(itens, dados.Desconto);

        if (CalculoComanda.ValidarFechamento(total, [.. dados.Pagamentos.Select(p => (p.Valor, p.Forma))]) is { } mensagem)
            return Erro.Validacao(mensagem);

        (comanda.Desconto, comanda.Total) = (dados.Desconto, total);
        db.Pagamentos.AddRange(dados.Pagamentos.Select(p => new Pagamento { ComandaId = comandaId, Valor = p.Valor, Forma = p.Forma, Data = relogio.GetUtcNow().UtcDateTime }));
        await FecharEConcluirAsync(comanda);

        return await RecarregarAsync(comandaId);
    }

    public async Task<Resultado<ComandaDto>> CancelarAsync(Guid comandaId)
    {
        var comanda = await db.Comandas.FindAsync(comandaId);

        if (comanda is not { Status: StatusComanda.Aberta })
            return Erro.Validacao("Só uma comanda aberta pode ser cancelada.");

        if (await db.Pagamentos.AnyAsync(p => p.ComandaId == comandaId))
            return Erro.Validacao("A comanda já tem pagamento registrado.");

        comanda.Status = StatusComanda.Cancelada;
        await db.SaveChangesAsync();

        return await RecarregarAsync(comandaId);
    }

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
        var pago = (await db.Pagamentos.Where(p => p.ComandaId == comanda.Id).Select(p => p.Valor).ToListAsync()).Sum() + dados.Valor;

        if (pago >= comanda.Total)
            await FecharEConcluirAsync(comanda);
        else
            await db.SaveChangesAsync();

        return (await agendamentos.ObterAsync(agendamentoId)).Valor!;
    }

    public async Task<Comanda> ObterOuAbrirAsync(Guid agendamentoId)
    {
        var existente = await db.Comandas.FirstOrDefaultAsync(c => c.AgendamentoId == agendamentoId && c.Status != StatusComanda.Cancelada);

        return existente ?? await AbrirDoAgendamentoAsync(agendamentoId);
    }

    async Task<Comanda> AbrirDoAgendamentoAsync(Guid agendamentoId)
    {
        var agendamento = await db.Agendamentos.SingleAsync(a => a.Id == agendamentoId);
        var itens = await (
            from item in db.AgendamentosServicos
            join s in db.Servicos.IgnoreQueryFilters() on item.ServicoId equals s.Id
            where item.AgendamentoId == agendamentoId
            select new { item, s.Nome }).ToListAsync();

        var comanda = db.Comandas.Add(new Comanda
        {
            AgendamentoId = agendamentoId,
            ClienteId = agendamento.ClienteId,
            ProfissionalId = agendamento.ProfissionalId,
            Status = StatusComanda.Aberta,
            Total = itens.Sum(i => i.item.Preco)
        }).Entity;

        db.ComandasItens.AddRange(itens.Select(i => new ComandaItem
        {
            ComandaId = comanda.Id,
            Tipo = TipoItemComanda.Servico,
            ItemId = i.item.ServicoId,
            Descricao = i.Nome,
            PrecoUnitario = i.item.Preco,
            ProfissionalId = agendamento.ProfissionalId
        }));
        await db.SaveChangesAsync();

        return comanda;
    }

    // Fechou a comanda: o atendimento é dado como concluído e o recibo ganha número.
    async Task FecharEConcluirAsync(Comanda comanda)
    {
        comanda.Status = StatusComanda.Fechada;

        if (comanda.AgendamentoId is { } id && await db.Agendamentos.FindAsync(id) is { Status: not StatusAgendamento.Concluido } agendamento)
            agendamento.Status = StatusAgendamento.Concluido;

        await db.SaveChangesAsync();
        await recibos.EmitirSeFaltarAsync(comanda.Id);
    }

    async Task<Resultado<ComandaDto>> RecalcularAsync(Comanda comanda)
    {
        await db.SaveChangesAsync();
        comanda.Total = CalculoComanda.Total(await db.ComandasItens.Where(i => i.ComandaId == comanda.Id).ToListAsync(), comanda.Desconto);
        await db.SaveChangesAsync();

        return await RecarregarAsync(comanda.Id);
    }

    async Task<(string Nome, decimal Preco)?> DescreverItemAsync(NovoItemComanda dados)
    {
        var item = dados.Tipo == TipoItemComanda.Servico
            ? await db.Servicos.Where(s => s.Id == dados.ItemId && s.Ativo).Select(s => new { s.Nome, s.Preco }).FirstOrDefaultAsync()
            : await db.Produtos.Where(p => p.Id == dados.ItemId && p.Ativo).Select(p => new { p.Nome, p.Preco }).FirstOrDefaultAsync();

        return item is null ? null : (item.Nome, item.Preco);
    }

    async Task<Resultado<ComandaDto>> RecarregarAsync(Guid id) => (await consulta.ObterAsync(id))!;
}
